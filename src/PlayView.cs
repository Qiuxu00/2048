using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Game2048
{
    public partial class Window
    {
        const int LeftEdge=637,RightEdge=925,Span=RightEdge-LeftEdge;
        void DrawGame()
        {
            long now=watch.ElapsedMilliseconds;
            long age=now-ended;
            if(game.Lab){DrawLab(now,age);return;}
            PaintGarden(now,age);
            if(game.Active) hits["board"]=new RectangleF(48,52,528,528);

            Numerals.Draw(g,"2048",724,84,174,50,Ink);
            string mode=game.Infinity?"INFINITY":"CLASSIC";
            if(!game.Started)
            {
                Button("mode",mode,820,42,105,30,true);
                Button("lab","INSANE LAB",820,76,105,29);
            }
            else TextAt(mode,RightEdge,66,13,Ink,true,1);
            TextAt(game.Practice?"PRACTICE":"RANKED",RightEdge,game.Started?101:118,12,game.Practice?Rust:Moss,true,1);
            Rule(Ink,LeftEdge,132,Span,2);

            TextAt("TIME",LeftEdge,166,12,Sub,true);
            long ms=game.Elapsed;
            string main=String.Format("{0:00}:{1:00}",ms/60000,ms/1000%60);
            float size=main.Length<7?51:42;
            TextAt(main,LeftEdge-2,211,size,Ink,false,-1,"Bahnschrift");
            string fraction=game.Active?"."+(ms/100)%10:"."+(ms%1000).ToString("000");
            TextAt(fraction,LeftEdge-3+size*(.562f*main.Length-.30f),218,29,Sub,false,-1,"Bahnschrift");

            TextAt("MOVES",LeftEdge,266,12,Sub,true);
            TextAt(game.Practice || game.Infinity?"BEST TILE":"SCORE",LeftEdge+149,266,12,Sub,true);
            TextAt(game.Moves.ToString(),LeftEdge-1,302,35,Ink,false,-1,"Bahnschrift");
            TextAt((game.Practice || game.Infinity?game.MaxTile:game.Points).ToString(),LeftEdge+148,302,35,Ink,false,-1,"Bahnschrift");
            Rule(Line,LeftEdge,348,Span);

            if(game.Active)
            {
                Switch(false,382);
                Switch(true,449);
                if(bot!=2) Button("assistant","AI ASSISTANT",LeftEdge,485,140,32,bot==1);
                else TextAt("AI ASSISTANT",LeftEdge+70,501,13,Sub,true,0);
                if(bot!=1) Button("killer","AI KILLER",LeftEdge+150,485,138,32,bot==2);
                else TextAt("AI KILLER",LeftEdge+219,501,13,Sub,true,0);
            }
            else
            {
                TextAt(game.Practice?"PRACTICE":game.Infinity?"BEST TILE":"FINAL SCORE",LeftEdge,381,14,Sub,true);
                TextAt(game.Practice?(game.State==Result.Won?"WON":"LOST"):(game.Infinity?game.MaxTile:game.Score).ToString(),RightEdge,381,22,game.State==Result.Won?Moss:Rust,true,1);
                bool canReview=!game.Infinity && !game.Practice && !saveFailed && game.Replay.Count==game.Moves;
                Button("review",review?"RESULT":"VIEW BOARD",LeftEdge,422,canReview?136:Span,48);
                if(canReview) Button("analyze","REVIEW",LeftEdge+150,422,138,48,true);
                if(!review && age>430) DrawResult(age);
            }
            Button("history","HISTORY",LeftEdge,527,106,51);
            Button("reset","NEW GAME",LeftEdge+126,527,162,51,true);
            if(saveFailed || storageError) TextAt(saveFailed?"SAVE FAILED":"HISTORY UNAVAILABLE",LeftEdge,601,12,Rust,true);
            if(confirm) Confirm();
        }

        void Switch(bool teach,int y)
        {
            string id=teach?"teach":"undo";
            bool on=teach?game.Teaching:game.UndoEnabled;
            bool locked=bot!=0 || !teach && game.Started && (!on || game.Moves==0);
            bool action=!teach && game.Started && on;
            if(action && !locked)
            {
                Rect(hover==id?Moss:Ink,LeftEdge,y-20,Span,40);
                TextAt("UNDO",LeftEdge+Span/2,y,13,Paper,true,0);
                hits[id]=new RectangleF(LeftEdge,y-20,Span,40);
                Rule(Line,LeftEdge,y+33,Span);
                return;
            }
            if(!locked) hits[id]=new RectangleF(LeftEdge,y-30,Span,60);
            if(!locked && hover==id) Rect(Alpha(100,Color.White),LeftEdge-7,y-25,Span+14,50);
            Color fg=locked?Art.C(0x99968D):Ink;
            TextAt(teach?"HINTS":"UNDO",LeftEdge,y,14,fg,true);
            if(!action)
            {
                Rect(on?Moss:Art.C(0xC9C5BA),RightEdge-45,y-11,45,22);
                Rect(Paper,RightEdge-(on?19:42),y-8,16,16);
            }
            Rule(Line,LeftEdge,y+33,Span);
        }
        void DrawResult(long age)
        {
            bool won=game.State==Result.Won;
            float t=Smooth((age-430)/540f);
            float y=won?118:CY;
            float center=y+12*(1-t);
            if(won)
            {
                TextAt("YOU WIN",CX,center,42,Alpha((int)(255*t),Ink),true,0);
            }
            else
            {
                Rect(Alpha((int)(165*t),Ink),CX-172,center-43,344,86);
                TextAt("GAME OVER",CX,center,42,Alpha((int)(255*t),Paper),true,0);
            }
        }
        void Confirm()
        {
            hits.Clear();
            Rect(Alpha(104,Ink),0,0,W,H);
            Rect(Paper,W/2-200,H/2-99,400,198);
            Rule(Ink,W/2-200,H/2-99,400,3);
            TextAt("RESTART?",W/2-166,H/2-39,34,Ink,true);
            Button("cancel","CANCEL",W/2-166,H/2+16,150,47);
            Button("new","RESTART",W/2+16,H/2+16,150,47,true);
        }
    }
}
