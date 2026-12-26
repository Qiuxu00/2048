using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

namespace Game2048
{
    public partial class Window
    {
        // A break is shared by adjacent pieces, from the outer edge to the inner edge.
        struct Break
        {
            public PointF Outside,Notch,Inside;
        }
        sealed class Fragment
        {
            public PointF Center;
            public PointF[] Corners,Screen;
            public float Start,Vx,Vy,Spin,Roll,Shade;
        }
        readonly List<Fragment> fragments=new List<Fragment>();
        Game brokenGame;
        static PointF EdgePoint(int side,float along,float depth)
        {
            // Follow both concentric rounded squares through their quarter turns.
            float a=263-depth,r=25-depth*16/17;
            float straight=a-r,x,y;
            if(along<1)
            {
                x=straight*(along*2-1);y=-a;
            }
            else
            {
                double t=(along-1)*Math.PI*.5;
                x=straight+r*(float)Math.Sin(t);
                y=-straight-r*(float)Math.Cos(t);
            }
            for(int i=0;i<side;i++){float save=x;x=-y;y=save;}
            return new PointF(CX+x,CY+y);
        }
        void SplitFrame()
        {
            brokenGame=game;
            fragments.Clear();
            var rng=new Random(game.GardenSeed^0x456cf);
            var cuts=new List<Break>();
            for(int side=0;side<4;side++)
            {
                float distance=0;
                while(distance<456)
                {
                    float u=distance/476;
                    float lean=distance==0?0:rng.Next(-14,15)/476f;
                    cuts.Add(new Break{
                        Outside=EdgePoint(side,u,0),
                        Notch=EdgePoint(side,u+lean*.45f+rng.Next(-6,7)/476f,rng.Next(5,13)),
                        Inside=EdgePoint(side,u+lean,17)});
                    distance+=rng.Next(22,55);
                }
                for(int i=0;i<4;i++)
                {
                    float a=1+i*.25f;
                    cuts.Add(new Break{Outside=EdgePoint(side,a,0),
                        Notch=EdgePoint(side,a+.045f,9),Inside=EdgePoint(side,a,17)});
                }
            }
            for(int i=0;i<cuts.Count;i++)
            {
                var a=cuts[i];var b=cuts[(i+1)%cuts.Count];
                var points=new[]{a.Outside,b.Outside,b.Notch,b.Inside,a.Inside,a.Notch};
                var center=new PointF((a.Notch.X+b.Notch.X)*.5f,(a.Notch.Y+b.Notch.Y)*.5f);
                for(int j=0;j<points.Length;j++) points[j]=new PointF(points[j].X-center.X,points[j].Y-center.Y);
                fragments.Add(new Fragment{Center=center,Corners=points,Screen=new PointF[points.Length],
                    Start=580+rng.Next(0,305)+.21f*Math.Abs(center.X-CX),
                    Vx=rng.Next(-98,99)+.11f*(center.X-CX),Vy=rng.Next(-139,9),
                    Spin=rng.Next(2,8)*(rng.Next(2)==0?1:-1),Roll=rng.Next(3,10),
                    Shade=rng.Next(-16,12)});
            }
        }
        void FallingFrame(long age)
        {
            if(age>=2050) return;
            if(brokenGame!=game) SplitFrame();
            using(var fill=new SolidBrush(Frame))
            using(var pen=new Pen(Color.White,.9f))
            {
                foreach(var f in fragments)
                {
                    float t=Math.Max(0,(age-f.Start)*.001f);
                    float crack=Smooth((age-f.Start+210)/200f);
                    float y=f.Center.Y+f.Vy*t+860*t*t;
                    if(y>H+60) continue;
                    float x=f.Center.X+f.Vx*t;
                    float cos=(float)Math.Cos(f.Spin*t),sin=(float)Math.Sin(f.Spin*t);
                    float flip=(float)Math.Cos(f.Roll*t);
                    float scale=1-.035f*crack;
                    for(int j=0;j<f.Screen.Length;j++)
                    {
                        float u=f.Corners[j].X*scale,v=f.Corners[j].Y*scale*flip;
                        f.Screen[j]=new PointF(x+u*cos-v*sin,y+u*sin+v*cos);
                    }
                    float light=(f.Shade*crack+(flip-1)*16);
                    int alpha=(int)(255*(1-Smooth((t-.73f)/.35f)));
                    fill.Color=Color.FromArgb(alpha,Frame.R+(int)light,Frame.G+(int)light,Frame.B+(int)light);
                    g.FillPolygon(fill,f.Screen);
                    pen.Color=Color.FromArgb((int)(alpha*crack*.76f),Ivory);
                    g.DrawLine(pen,f.Screen[1],f.Screen[2]);
                    g.DrawLine(pen,f.Screen[2],f.Screen[3]);
                    if(t>0) g.DrawLine(pen,f.Screen[0],f.Screen[1]);
                }
            }
        }
        static Color WinRim(long age)
        {
            float t=Smooth((age-360)/1170f);
            return Alpha((int)(255-131*t),Mix(Frame,Art.C(0xE8D6B8),t));
        }
        void DrawEndFrame(long age,bool win)
        {
            if(!win && age>=420){FallingFrame(age);return;}
            if(!win || age<360){g.DrawImage(desk,new RectangleF(0,0,W,H));return;}
            using(var rim=Round(49,53,526,526,25))
            using(var inside=Round(66,70,492,492,9))
            using(var paint=new SolidBrush(WinRim(age)))
            using(var glint=new Pen(Alpha((int)(146*Smooth((age-360)/1170f)),Color.White),1.25f))
            {
                rim.AddPath(inside,false);
                g.FillPath(paint,rim);
                g.DrawPath(glint,rim);
            }
        }
    }
}
