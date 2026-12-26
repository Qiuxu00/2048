using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Game2048
{
    public partial class Window
    {
        const float ChartX=486, ChartY=209, ChartWidth=414, ChartHeight=128;
        static readonly string[] Directions={"LEFT","UP","RIGHT","DOWN"};
        PointF ChartPoint(int index)
        {
            return new PointF(ChartX+index*ChartWidth/replay.Moves,ChartY+(100-odds[index])*ChartHeight/100f);
        }
        void PickChart(PointF point)
        {
            if(odds==null) return;
            int pick=(int)Math.Round((point.X-ChartX)*replay.Moves/ChartWidth)-1;
            float nearest=100;
            foreach(int i in drops)
            {
                PointF p=ChartPoint(i+1);
                float x=point.X-p.X,y=point.Y-p.Y,dist=x*x+y*y;
                if(dist<nearest){nearest=dist;pick=i;}
            }
            SelectTurn(pick);
        }
        void DrawChart()
        {
            PointF[] curve=new PointF[odds.Length];
            for(int i=0;i<curve.Length;i++) curve[i]=ChartPoint(i);
            for(int k=0;k<=2;k++)
            {
                float y=ChartY+ChartHeight*k/2;
                TextAt((100-50*k)+"%",ChartX-10,y,11,Sub,false,1);
                Rule(Line,ChartX,y,ChartWidth);
            }
            using(var area=new GraphicsPath())
            using(var mist=new LinearGradientBrush(new RectangleF(ChartX,ChartY,ChartWidth,ChartHeight),Alpha(48,Moss),Alpha(2,Moss),90f))
            {
                area.AddLines(curve);
                area.AddLine(ChartX+ChartWidth,ChartY+ChartHeight,ChartX,ChartY+ChartHeight);
                area.CloseFigure();
                g.FillPath(mist,area);
            }
            using(var line=new Pen(Moss,1.5f){LineJoin=LineJoin.Round})
                g.DrawLines(line,curve);
            Color marker=Delta(selected)<=-DropThreshold?Rust:Ink;
            PointF focus=curve[selected+1];
            Rect(Alpha(150,marker),focus.X-0.5f,ChartY,1,ChartHeight);
            using(var brush=new SolidBrush(Rust))
                foreach(int i in drops)
                {
                    PointF pt=curve[i+1];
                    g.FillEllipse(brush,pt.X-3.5f,pt.Y-3.5f,7,7);
                }
            using(var ring=new Pen(marker,2))
                g.DrawEllipse(ring,focus.X-6,focus.Y-6,12,12);
            float last=-100;
            foreach(int step in drops)
            {
                float x=curve[step+1].X;
                if(x-last<40 || Math.Abs(x-focus.X)<40) continue;
                TextAt("#"+(step+1),x,194,11,Rust,true,0);
                last=x;
            }
            TextAt("#"+(selected+1),focus.X,194,11,marker,true,0);
            TextAt("0",ChartX,354,11,Sub);
            TextAt(replay.Moves.ToString(),ChartX+ChartWidth,354,11,Sub,false,1);
            hits["plot"]=new RectangleF(ChartX-8,ChartY-9,ChartWidth+16,ChartHeight+18);
        }
        void DrawReplay()
        {
            Rect(Alpha(23,Ink),36,33,920,580);
            Rect(Paper,32,26,920,580);
            TextAt("REVIEW",63,70,32,Ink,true);
            TextAt(replay.Won?"WON":"LOST",226,76,13,replay.Won?Moss:Rust,true);
            Button("leave","BACK",824,48,80,40);
            Rule(Ink,64,102,840,2);
            if(odds==null)
            {
                TextAt("ANALYZING",492,278,21,Ink,true,0);
                TextAt(processed+" / "+replay.Moves,492,323,16,Sub,true,0);
                Rect(Line,292,357,400,4);
                Rect(Moss,292,357,400f*processed/replay.Moves,4);
                return;
            }
            Turn turn=replay.Turns[selected];
            TextAt("BEFORE MOVE",65,132,13,Sub,true);
            TextAt((selected+1)+"  /  "+replay.Moves,393,132,16,Ink,true,1,"Bahnschrift");
            var state=g.Save();
            g.TranslateTransform(64,153);g.ScaleTransform(330/526f,330/526f);g.TranslateTransform(-49,-53);
            Rect(Frame,64,68,496,496);
            g.DrawImage(grid,new RectangleF(64,68,496,496));
            g.DrawImage(desk,new RectangleF(0,0,W,H));
            for(int i=0;i<16;i++)
            {
                int rank=Board.At(turn.Board,i);
                if(rank>0) Tile(rank,X(i),Y(i),1,0);
            }
            g.Restore(state);
            TextAt("YOU",65,511,12,Sub,true);
            TextAt(Directions[(int)turn.Played],111,511,17,Ink,true);
            TextAt("AI",256,511,12,Sub,true);
            TextAt(Directions[turn.Estimate.Value.Ai],288,511,17,Moss,true);
            if(selected>0) Button("prior","PREV",65,537,150,42);
            if(selected+1<replay.Moves) Button("later","NEXT",243,537,150,42,true);

            TextAt("AI MATCH",439,130,12,Sub,true);
            TextAt((100.0*matches/replay.Moves).ToString("0.0")+"%",438,164,29,Moss,true,-1,"Bahnschrift");
            TextAt(matches+" / "+replay.Moves,549,166,13,Sub);
            TextAt("AI WIN EST.",701,130,12,Sub,true);
            TextAt(odds[selected]+"%  to  "+odds[selected+1]+"%",701,164,23,Delta(selected)<=-DropThreshold?Rust:Ink,true,-1,"Bahnschrift");
            DrawChart();

            TextAt("DROPS",439,388,14,Ink,true);
            TextAt("15+ PP",507,388,12,Sub,true);
            if(dropStart>0) Button("older","PREV",774,370,58,30);
            if(dropStart+DropPage<drops.Count) Button("more","MORE",845,370,58,30);
            Rule(Line,439,407,465);
            if(drops.Count==0) TextAt("NO MAJOR DROPS",671,484,13,Sub,true,0);
            for(int row=0;row<DropPage && row+dropStart<drops.Count;row++)
            {
                int i=drops[dropStart+row],y=429+row*42;
                string id="jump"+i;
                hits[id]=new RectangleF(439,y-20,465,41);
                if(i==selected || hover==id) Rect(Alpha(i==selected?24:12,Rust),439,y-20,465,41);
                TextAt("MOVE  "+(i+1),449,y,13,Ink,true);
                TextAt(odds[i]+"%   to   "+odds[i+1]+"%",621,y,14,Sub);
                TextAt(Delta(i)+" PP",893,y,14,Rust,true,1);
                Rule(Line,439,y+21,465);
            }
        }
    }
}
