using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Game2048
{
    public partial class Window
    {
        int SlideMs=148,SettleMs=118;
        struct Path
        {
            public int To,Rank,Arrival;
            public bool Crosses,Horizontal;
            public PointF Origin;
        }
        readonly Path[] tracks=new Path[16];
        readonly bool[] joins=new bool[16];
        int trackCount;
        int[] priorWide;
        bool fastFrames,legacyTimer;
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        void Fast(bool active)
        {
            if(active==fastFrames) return;
            fastFrames=active;
            if(frameClock!=null && frameClock.Available) frameClock.Run(active);
            else if(active) legacyTimer=timeBeginPeriod(1)==0;
            if(!active && legacyTimer) {timeEndPeriod(1);legacyTimer=false;}
        }
        static int Index(int line,int pos,Dir dir)
        {
            if(dir==Dir.Right || dir==Dir.Down) pos=3-pos;
            return (dir==Dir.Up || dir==Dir.Down)?pos*4+line:line*4+pos;
        }
        float Ease(long age)
        {
            float t=Math.Min(1,Math.Max(0,age/(float)SlideMs));
            return t*(1.1f+t*(.8f-.9f*t));
        }
        static PointF Position(Path p,float progress)
        {
            return new PointF(p.Origin.X+(X(p.To)-p.Origin.X)*progress,p.Origin.Y+(Y(p.To)-p.Origin.Y)*progress);
        }
        void AnimateMove(ulong before,Dir d,int[] priorDelays)
        {
            long now=watch.ElapsedMilliseconds;
            PointF[] origins=new PointF[16];
            for(int i=0;i<16;i++) origins[i]=new PointF(X(i),Y(i));
            // An interrupted slide continues from its current pixel positions.
            // A pair already logically merged has one center of mass.
            if(now-moved<SlideMs)
            {
                bool[] used=new bool[16];
                for(int i=0;i<trackCount;i++)
                {
                    Path p=tracks[i];
                    PointF pos=Position(p,Ease(now-moved));
                    if(used[p.To]) pos=new PointF((origins[p.To].X+pos.X)/2,(origins[p.To].Y+pos.Y)/2);
                    origins[p.To]=pos;used[p.To]=true;
                }
            }
            // Keep each automatic slide and spawn visible before the next input.
            SlideMs=driving?65:148;
            SettleMs=driving?30:118;
            trackCount=0;Array.Clear(joins,0,16);
            for(int line=0;line<4;line++)
            {
                int count=0,prev=0;
                for(int j=0;j<4;j++)
                {
                    int from=Index(line,j,d), rank=priorWide==null?Board.At(before,from):priorWide[from];
                    if(rank==0) continue;
                    bool merge;
                    int arrival=rank;
                    int dest=Endless.Place(game.Options.Rift,line,j,ref arrival,ref count,ref prev,out merge);
                    int to=Index(line,dest,d);
                    if(merge) joins[to]=true;
                    // Keep II masked until contact, including the move that unlocks it.
                    int face=priorDelays!=null && priorDelays[from]>0 ? -2 : rank;
                    tracks[trackCount++]=new Path{To=to,Rank=face,Origin=origins[from],
                        Arrival=face==-2 ? -2 : arrival,Horizontal=d==Dir.Left || d==Dir.Right,
                        Crosses=game.Options.Rift && (line==1 || line==2) && j>=2 && dest<2 && rank!=Game.MugenRank};
                }
            }
            moved=now;wasAnimating=true;Fast(true);refresh.Interval=frameClock.Available?30:16;
        }
        void DrawBoard(long elapsed,long age)
        {
            if(game.Options.Rift) DrawRift();
            if(elapsed<SlideMs && trackCount>0)
            {
                float t=Ease(elapsed);
                for(int i=0;i<trackCount;i++)
                {
                    Path p=tracks[i];
                    PointF pos=Position(p,t);
                    if(!p.Crosses){Tile(p.Rank,pos.X,pos.Y,1,0);continue;}
                    float offset=p.Horizontal?pos.X-CX:pos.Y-CY;
                    float end=p.Horizontal?X(p.To)-CX:Y(p.To)-CY;
                    Tile(offset*end>=0?p.Arrival:p.Rank,pos.X,pos.Y,1,0);
                    float pulse=1-Math.Abs(offset)/56;
                    if(pulse>0 && !game.Echoing)
                    {
                        using(var outline=Round(pos.X-56,pos.Y-56,112,112,18))
                        using(var pen=new Pen(Alpha((int)(116*pulse),Signal),2.4f)) g.DrawPath(pen,outline);
                    }
                }
                return;
            }
            for(int i=0;i<16;i++)
            {
                int rank=game.Rank(i);
                int delay=game.Delay(i);
                if(rank==0 || delay==3) continue;
                if(delay>0) rank=-2;
                float scale=1,fade=0,drop=0;
                if(elapsed<SlideMs+SettleMs)
                {
                    float t=Math.Max(0,(elapsed-SlideMs)/(float)SettleMs);
                    if(joins[i]) scale+=.064f*(float)Math.Sin(Math.PI*t);
                    if(i==game.Spawned) scale=1-(float)Math.Pow(1-t,3);
                }
                if(!review && game.State==Result.Lost)
                {
                    fade=Math.Min(1,Math.Max(0,(age-145-i*9)/350f));
                    drop=fade*(3+(i*7)%6);
                }
                if(game.State==Result.Won && rank==11 && age<650 && !review)
                    scale+=.085f*(float)Math.Sin(Math.PI*Math.Min(1,age/600f));
                Tile(rank,X(i),Y(i)+drop,scale,fade);
            }
        }
        void DragTo(PointF p)
        {
            if(pressed!="board") return;
            float x=p.X-down.X,y=p.Y-down.Y;
            if(Math.Max(Math.Abs(x),Math.Abs(y))<12) return;
            pressed="";
            MoveBoard(Math.Abs(x)>Math.Abs(y)?(x<0?Dir.Left:Dir.Right):(y<0?Dir.Up:Dir.Down));
        }
        // Posted frame callbacks keep lab deadlines moving even when painting
        // delays low-priority WM_TIMER messages. The timer remains a fallback.
        internal void OnFrameDeadline()
        {
            if(intro || game.Echoing) TickLab(watch.ElapsedMilliseconds);
            Invalidate();
        }
        void TickScreen()
        {
            long now=watch.ElapsedMilliseconds;
            if(game.Lab) TickLab(now);
            else UpdateBot();
            if(now>=nextCheck){ReadHistory(false);Invalidate();}
            bool visible=WindowState!=FormWindowState.Minimized && !showingHistory && replay==null;
            bool sliding=visible && (now-moved<SlideMs+SettleMs || now-tiltStart<=TiltDuration);
            bool anim=visible && (intro || (game.Echoing && !confirm) || (game.Active && game.Reached && !confirm) || sliding || now-ended<3650 || now<growUntil);
            Fast(anim);
            int ticks=(int)(game.Elapsed/100);
            if(anim)
            {
                if(!frameClock.Available || !wasAnimating) Invalidate();
            }
            else if(wasAnimating) Invalidate();
            else if(visible && ticks!=tenth && !confirm)
                Invalidate(Rectangle.Ceiling(new RectangleF(610*ScaleFactor,130*ScaleFactor,350*ScaleFactor,126*ScaleFactor)));
            wasAnimating=anim;tenth=ticks;
            int interval=anim?(frameClock.Available?30:16):50;
            if(refresh.Interval!=interval) refresh.Interval=interval;
        }
    }
}
