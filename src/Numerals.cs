using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Game2048
{
    // Original outlines in a 52-unit cap height. Holes use even-odd fill.
    static class Numerals
    {
        static void Oval(GraphicsPath p,float x,float y,float w,float h,float k)
        {
            float a=w/2,b=h/2;
            p.StartFigure();
            p.AddBezier(x,y+b,x,y+b-b*k,x+a-a*k,y,x+a,y);
            p.AddBezier(x+a,y,x+a+a*k,y,x+w,y+b-b*k,x+w,y+b);
            p.AddBezier(x+w,y+b,x+w,y+b+b*k,x+a+a*k,y+h,x+a,y+h);
            p.AddBezier(x+a,y+h,x+a-a*k,y+h,x,y+b+b*k,x,y+b);
            p.CloseFigure();
        }
        static void Poly(GraphicsPath p,params float[] points)
        {
            var a=new PointF[points.Length/2];
            for(int i=0;i<a.Length;i++) a[i]=new PointF(points[2*i],points[2*i+1]);
            p.AddPolygon(a);
        }
        static GraphicsPath Digit(char c)
        {
            var p=new GraphicsPath();
            switch(c)
            {
                case '0':
                    Oval(p,0,0,42,52,.65f); Oval(p,13.5f,10.7f,15,30.6f,.72f);break;
                case '1':
                    Poly(p,0,10,16,1,27,1,27,51,14,51,14,15,0,22);break;
                case '2':
                    p.AddBezier(0,18,0,6,8,0,20,0);
                    p.AddBezier(20,0,32,0,39,6,39,15);
                    p.AddBezier(39,15,39,24,31,30,22,37);
                    p.AddLine(22,37,18.5f,40.5f);p.AddLine(18.5f,40.5f,40,40.5f);
                    p.AddLine(40,40.5f,40,51);p.AddLine(40,51,0,51);p.AddLine(0,51,0,43);
                    p.AddLine(0,43,19,26);p.AddBezier(19,26,29,17,27,10,20,10);
                    p.AddBezier(20,10,15,10,13,13,12.5f,18);p.CloseFigure();break;
                case '3':
                    p.AddBezier(0,16,1,-5,39,-6,39,14);
                    p.AddBezier(39,14,39,20,35,23,30,25);
                    p.AddBezier(30,25,38,26,41,31,41,37);
                    p.AddBezier(41,37,41,57,0,58,0,36);
                    p.AddLine(0,36,13,36);p.AddBezier(13,36,14,44,28,44,28,36);
                    p.AddBezier(28,36,28,31,23,30,15,30);p.AddLine(15,30,15,21);
                    p.AddBezier(15,21,22,21,26,20,26,15);
                    p.AddBezier(26,15,26,8,14,8,13,16);p.CloseFigure();break;
                case '4':
                    Poly(p,0,32,24,1,39,1,39,31,46,31,46,41,39,41,39,51,26,51,26,41,0,41);
                    Poly(p,13,31,26,14,26,31);break;
                case '5':
                    p.AddLines(new[]{new Point(3,1),new Point(38,1),new Point(38,11),new Point(14,11),new Point(13,21)});
                    p.AddBezier(13,21,22,12,41,17,41,34);
                    p.AddBezier(41,34,41,57,1,58,0,36);
                    p.AddLine(0,36,13,36);p.AddBezier(13,36,15,45,28,44,28,34);
                    p.AddBezier(28,34,28,26,18,24,14,30);p.AddLine(14,30,1,30);p.CloseFigure();break;
                case '6': case '9':
                    p.AddBezier(13,23,19,14,41,15,41,34);
                    p.AddBezier(41,34,41,45,33,52,21,52);p.AddBezier(21,52,7,52,0,43,0,27);
                    p.AddBezier(0,27,0,9,8,0,22,0);p.AddBezier(22,0,33,0,40,6,40,15);
                    p.AddLine(40,15,27,15);p.AddBezier(27,15,25,6,13,8,13,23);p.CloseFigure();
                    Oval(p,13.7f,27,14.4f,15,.58f);
                    if(c=='9') using(var m=new Matrix(-1,0,0,-1,41,52)) p.Transform(m);
                    break;
                case '7': Poly(p,0,1,40,1,40,10,20,51,5,51,25,12,0,12);break;
                case '8':
                    p.AddBezier(9,24,4,22,2,18,2,14);
                    p.AddBezier(2,14,2,-5,40,-5,40,14);p.AddBezier(40,14,40,18,38,22,33,24);
                    p.AddBezier(33,24,39,26,42,30,42,36);
                    p.AddBezier(42,36,42,57,0,57,0,36);p.AddBezier(0,36,0,30,3,26,9,24);p.CloseFigure();
                    Oval(p,14.3f,9,13.4f,11.6f,.56f);Oval(p,13,29,16,13,.56f);break;
            }
            return p;
        }
        public static void Draw(Graphics g,string text,float cx,float cy,float maxWidth,float maxHeight,Color ink)
        {
            using(var run=new GraphicsPath())
            {
                float left=0;
                foreach(char c in text)
                using(var p=Digit(c))
                {
                    p.Flatten(null,.08f);
                    RectangleF box=p.GetBounds();
                    using(var shift=new Matrix(1,0,0,1,left-box.Left,0)) p.Transform(shift);
                    run.AddPath(p,false);
                    left+=box.Width+4.3f;
                }
                // Center ink, not a font's advance width or its line box.
                RectangleF r=run.GetBounds();
                float scale=Math.Min(maxWidth/r.Width,maxHeight/r.Height);
                using(var m=new Matrix(scale,0,0,scale,cx-(r.Left+r.Width/2)*scale,cy-(r.Top+r.Height/2)*scale))
                    run.Transform(m);
                using(var brush=new SolidBrush(ink)) g.FillPath(brush,run);
            }
        }
    }
}
