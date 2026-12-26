using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Game2048
{
    public partial class Window
    {
        bool seenIntro,intro;
        long introStart,echoDue,echoPausedAt=-1;
        readonly string[] introLines={"AI IS DUMB","NO UNDO","NO HINTS","NO REVIEW"};
        static readonly Color Signal=Art.C(0xEF2424);
        List<Entry> labRecords=new List<Entry>();
        const int IntroHold=3190,IntroFade=850;
        readonly Bitmap[] echoTiles=new Bitmap[OneFace+1];
        Bitmap echoGrid;
        Dir echoDirection;

        void ChangeLab(string action)
        {
            if(game.Started || showingHistory || confirm) return;
            var options=game.Options;
            if(action=="mugen") options.Mugen=!options.Mugen;
            if(action=="echo") options.Echo=!options.Echo;
            if(action=="rift") options.Rift=!options.Rift;
            if(action=="invisible") options.Invisible=(options.Invisible+1)%3;
            game.ConfigureLab(options);
            if(action=="mugen"){ClearGarden();SyncGarden(false);}
            Invalidate();
        }
        void PauseEcho(long now)
        {
            if(!game.Echoing){echoPausedAt=-1;return;}
            if(Blocked){if(echoPausedAt<0) echoPausedAt=now;}
            else if(echoPausedAt>=0){echoDue+=now-echoPausedAt;echoPausedAt=-1;}
        }
        void TickLab(long now)
        {
            if(intro)
            {
                if(now-introStart>=IntroHold+IntroFade){intro=false;hits.Clear();}
                Invalidate();
                return;
            }
            if(!game.Echoing) return;
            PauseEcho(now);
            if(Blocked || now<echoDue) return;
            if(game.EchoIndex==3) game.FinishEcho();
            else
            {
                echoDirection=game.NextEcho;
                ExecuteMove(echoDirection,true);
                echoDue+=game.EchoIndex==3?250:500;
                if(echoDue<=now) echoDue=now+(game.EchoIndex==3?250:500);
            }
            Invalidate();
        }
        void DrawIntro()
        {
            long elapsed=watch.ElapsedMilliseconds-introStart;
            float t=Unit((elapsed-IntroHold)/(float)IntroFade);
            if(t>0)
            {
                DrawLab(watch.ElapsedMilliseconds,0);
                hits.Clear();
                Rect(Alpha((int)(255*(1-Smooth(t))),Color.Black),0,0,W,H);
            }
            else g.Clear(Color.Black);
            long time=elapsed;
            for(int i=0;i<introLines.Length;i++)
            {
                string line=introLines[i];
                int count=Math.Min(line.Length,(int)(time/65));
                bool cursor=time<line.Length*65+190 || i==3;
                float fly=Unit((t-i*.045f)/.865f);
                float size=1+.85f*Smooth(fly);
                var state=g.Save();
                g.TranslateTransform(W/2,201+76*i-320*fly*fly);
                g.ScaleTransform(size,size);
                var ink=Color.FromArgb((int)(255*(1-Smooth(fly))),255,22,28);
                TextAt(line.Substring(0,count)+(cursor && t==0 && time%400<290?"_":""),-168,0,50,ink,true,-1,"Consolas");
                g.Restore(state);
                if(cursor) break;
                time-=line.Length*65+190;
            }
        }
        static Color Neutral(Color c)
        {
            int v=(299*c.R+587*c.G+114*c.B+500)/1000;
            return Color.FromArgb(v,v,v);
        }
        void ReleaseEcho()
        {
            if(echoGrid!=null) echoGrid.Dispose();
            echoGrid=null;
            for(int i=0;i<echoTiles.Length;i++)
            {
                if(echoTiles[i]!=null) echoTiles[i].Dispose();
                echoTiles[i]=null;
            }
        }
        // The cached neutral grid replaces the costly full-window colour pass.
        // Sprites still use the ordinary motion tracks and clipping.
        void DrawEchoGrid()
        {
            float s=ScaleFactor;
            if(echoGrid==null)
            {
                int side=(int)Math.Ceiling(530*s);
                echoGrid=Layer(side,side,s,delegate {
                    using(var outline=Round(2,2,526,526,25))
                    using(var fill=new SolidBrush(Neutral(Frame))) g.FillPath(fill,outline);
                    using(var fill=new SolidBrush(Color.FromArgb(198,198,198)))
                    for(int i=0;i<16;i++)
                    using(var cell=Round(X(i)-47-57,Y(i)-51-57,114,114,15)) g.FillPath(fill,cell);
                });
            }
            var state=g.Save();
            g.ResetTransform();
            g.DrawImageUnscaled(echoGrid,(int)Math.Round(47*s),(int)Math.Round(51*s));
            g.Restore(state);
        }
        void DrawRift()
        {
            var color=game.Echoing?Color.FromArgb(80,80,80):Art.C(0xFA4246);
            using(var pen=new Pen(color,7.5f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                g.DrawLine(pen,CX-Pitch,CY,CX+Pitch,CY);
                g.DrawLine(pen,CX,CY-Pitch,CX,CY+Pitch);
            }
        }
        void LabSwitch(string id,string name,string level,int y,double points)
        {
            bool selected=points>0;
            if(!game.Started)
            {
                hits[id]=new RectangleF(LeftEdge,y-26,Span,52);
                if(hover==id) Rect(Alpha(120,Color.White),LeftEdge-6,y-25,Span+12,50);
            }
            TextAt(name,LeftEdge,y,16,Ink,true);
            if(selected) TextAt("+"+points.ToString("0.#",CultureInfo.InvariantCulture),RightEdge-86,y,14,Rust,true,1);
            Rect(selected?Ink:Alpha(28,Ink),RightEdge-68,y-15,68,30);
            TextAt(level,RightEdge-34,y,13,selected?Paper:Sub,true,0);
            Rule(Line,LeftEdge,y+26,Span);
        }
        void DrawLab(long now,long age)
        {
            PaintGarden(now,age);
            if(game.Active && !game.Echoing) hits["board"]=new RectangleF(48,52,528,528);
            var option=game.Options;
            if(option.Echo)
            {
                string label=game.Echoing?(game.EchoIndex==0?"ECHO":game.EchoIndex+"  "+echoDirection.ToString().ToUpperInvariant()):"MOVES LEFT";
                TextAt(label,50,26,12,game.Echoing?Rust:Sub,true);
                TextAt(game.Remaining.ToString("00"),574,26,18,Ink,true,1,"Bahnschrift");
                for(int i=0;i<20;i++) Rule(i<game.Remaining?Ink:Line,150+i*19,25,15,3);
            }
            Rule(Signal,LeftEdge,53,35,5);
            TextAt("INSANE LAB",LeftEdge,91,30,Ink,true);
            if(!game.Started) Button("classic","EXIT",RightEdge-59,71,59,36);
            Rule(Ink,LeftEdge,132,Span,2);
            TextAt("DIFFICULTY",LeftEdge,168,12,Sub,true);
            TextAt(option.Difficulty.ToString("0.#",CultureInfo.InvariantCulture),LeftEdge,215,51,Ink,false,-1,"Bahnschrift");
            if(!game.Active)
            {
                TextAt("RANK SCORE",RightEdge,168,12,Sub,true,1);
                TextAt((game.MaxTile*(1+option.Difficulty)).ToString(),RightEdge,215,33,Ink,true,1,"Bahnschrift");
                if(age>430) DrawResult(age);
            }
            Rule(Line,LeftEdge,267,Span);
            LabSwitch("mugen","MUGEN",option.Mugen?"ON":"OFF",293,option.Mugen?2:0);
            LabSwitch("invisible","INVISIBLE",option.Invisible==0?"OFF":option.Invisible==1?"I":"II",345,option.InvisiblePoints);
            LabSwitch("echo","ECHO",option.Echo?"ON":"OFF",397,option.Echo?3:0);
            LabSwitch("rift","RIFT",option.Rift?"ON":"OFF",449,option.Rift?3.5:0);
            Button("history","HISTORY",LeftEdge,527,106,51);
            Button("reset","NEW GAME",LeftEdge+126,527,162,51,true);
            if(saveFailed || storageError) TextAt(saveFailed?"SAVE FAILED":"HISTORY UNAVAILABLE",LeftEdge,601,12,Rust,true);
            if(confirm) Confirm();
        }
        void DrawLabHistory()
        {
            Rect(Paper,56,30,872,572);
            TextAt("INSANE LAB",101,79,30,Ink,true);
            TextAt("TOP 15",315,84,13,Rust,true);
            Button("back","BACK",798,58,84,42);
            Rule(Ink,102,119,780,2);
            TextAt("RANK",104,144,12,Sub,true);
            TextAt("BEST TILE",413,144,12,Sub,true,1);
            TextAt("DIFFICULTY",642,144,12,Sub,true,1);
            TextAt("RANK SCORE",880,144,12,Sub,true,1);
            if(labRecords.Count==0 || storageError)
                TextAt(storageError?"HISTORY UNAVAILABLE":"NO RECORDS",492,350,17,Sub,true,0);
            else
            {
                int rank=1;
                for(int i=0;i<labRecords.Count;i++)
                {
                    var row=labRecords[i];
                    if(i>0 && row.LabScore!=labRecords[i-1].LabScore) rank=i+1;
                    int y=175+i*28;
                    Rule(Line,102,y-14,780);
                    TextAt(rank.ToString("00"),104,y,14,rank==1?Rust:Sub,true);
                    TextAt(row.MaxTile.ToString(),413,y,15,Ink,false,1,"Bahnschrift");
                    TextAt("+"+row.Difficulty.ToString("0.#",CultureInfo.InvariantCulture),642,y,15,Ink,false,1,"Bahnschrift");
                    TextAt(row.LabScore.ToString(),880,y,16,Ink,true,1,"Bahnschrift");
                }
            }
        }
    }
}
