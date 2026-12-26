using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Game2048
{
    // Each plant has its own repeatable silhouette, independent of the game RNG.
    sealed class Plant : IDisposable
    {
        // Whole plant height, including the head, in percent of the play area.
        static readonly int[] minimum={0,5,8,13,17,22,27,34,40,47,55,64};
        static readonly int[] maximum={0,10,17,22,27,33,40,47,54,61,69,75};
        public static int HeightFor(int rank,Random rng)
        {
            return rng.Next((632*minimum[rank]+99)/100,632*maximum[rank]/100+1);
        }
        static readonly int[] radii={0,9,12,11,15,20,22,25,21,31,36,56};
        static readonly int[] hues={0xE87262,0xF9AA43,0xDF627B,0x9373CC,0x5A91CD,0xE69DBE,0xFDD173,0xA765AB,0xF58C63};
        public readonly int Rank,Index,X,Height;
        public readonly long Born;
        public readonly float ColorAt;
        readonly int bend,width;
        readonly float radius,angle;
        readonly Color petal,leaf;
        Bitmap flower,head;
        float cachedScale;
        public int TipX {get { return X+bend; }}
        public Plant(int seed,int rank,int index,int x,int height,long born)
        {
            Rank=rank;Index=index;Born=born;
            var r=new Random(seed);
            Height=height;
            radius=radii[rank]*(rank==11?1:.82f+.18f*(float)r.NextDouble());
            bend=(int)((r.NextDouble()-.5)*Math.Min(110,Height*.45));
            // A tall flower is placed by its visible head so it clears the rim.
            X=rank>=6?x-bend:x;
            angle=(float)(r.NextDouble()*36-18);
            width=(int)(Math.Abs(bend)+radius*1.85+8)*2;
            petal=Art.C(hues[r.Next(hues.Length)]);
            leaf=Art.C(r.Next(2)==0?0x94BE83:0xA1C890);
            ColorAt=rank==11?2140:r.Next(865,1930);
        }
        public void Dispose()
        {
            if(flower!=null) flower.Dispose();
            if(head!=null) head.Dispose();
        }
        public void DrawFlower(Graphics g,float scale)
        {
            if(flower==null || cachedScale!=scale)
            {
                if(flower!=null) flower.Dispose();
                int w=(int)Math.Ceiling(width*scale),h=(int)Math.Ceiling((Height+6)*scale);
                flower=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using(var canvas=Graphics.FromImage(flower))
                {
                    canvas.SmoothingMode=SmoothingMode.AntiAlias;
                    canvas.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    canvas.TranslateTransform(w/2f,h);
                    canvas.ScaleTransform(scale,scale);
                    Paint(canvas,1,1);
                }
                cachedScale=scale;
            }
            float left=(float)Math.Round(X*scale-flower.Width/2f)/scale;
            g.DrawImage(flower,new RectangleF(left,632-flower.Height/scale,flower.Width/scale,flower.Height/scale));
        }
        public void Grow(Graphics canvas,float t,float bloom)
        {
            GrowAt(canvas,t,bloom,1);
        }
        public void GrowBehindGlass(Graphics canvas,float t)
        {
            GrowAt(canvas,t,0,.21f);
        }
        void GrowAt(Graphics canvas,float t,float bloom,float strength)
        {
            var state=canvas.Save();
            canvas.TranslateTransform(X,632);
            Paint(canvas,t,bloom,strength);
            canvas.Restore(state);
        }
        static Color Blend(Color a,Color b,float t)
        {
            return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        }
        static void Seed(Graphics g,Color c,float x,float y,float r)
        {
            using(var b=new SolidBrush(c)) g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        public static void Leaf(Graphics g,Color c,float x,float y,float dx,float dy,float w)
        {
            using(var p=new GraphicsPath())
            {
                p.AddBezier(x,y,x+dx*.48f-w,y+dy*.38f,x+dx*.46f-w,y+dy*.86f,x+dx,y+dy);
                p.AddBezier(x+dx,y+dy,x+dx*.86f+w,y+dy*.59f,x+dx*.52f+w,y+dy*.12f,x,y);
                using(var b=new SolidBrush(c)) g.FillPath(b,p);
                if(Math.Abs(w)>4)
                    using(var pen=new Pen(Color.FromArgb(80,Color.White),.8f))
                        g.DrawBezier(pen,x,y,x+dx*.48f,y+dy*.31f,x+dx*.61f,y+dy*.73f,x+dx,y+dy);
            }
        }
        static void Petal(Graphics g,float length,float width,Color baseColor,Color tip,int type)
        {
            using(var path=new GraphicsPath())
            {
                float w=width,h=length;
                if(type==1) // lanceolate
                {
                    path.AddBezier(0,0,-w,-h*.4f,-w*.65f,-h*.69f,0,-h);
                    path.AddBezier(0,-h,w*.65f,-h*.69f,w,-h*.4f,0,0);
                }
                else if(type==2) // split top
                {
                    path.AddBezier(0,0,-w*.33f,-h*.5f,-w*1.35f,-h*1.23f,0,-h*.87f);
                    path.AddBezier(0,-h*.87f,w*1.35f,-h*1.23f,w*.33f,-h*.5f,0,0);
                }
                else
                {
                    path.AddBezier(0,0,-w*.36f,-h*.24f,-w,-h,0,-h);
                    path.AddBezier(0,-h,w,-h,w*.36f,-h*.24f,0,0);
                }
                using(var b=new LinearGradientBrush(new PointF(0,1),new PointF(0,-h-1),baseColor,tip)) g.FillPath(b,path);
                using(var pen=new Pen(Color.FromArgb(70,baseColor),.65f)) g.DrawPath(pen,path);
                if(h>14) using(var pen=new Pen(Color.FromArgb(84,Color.White),.65f))
                    g.DrawBezier(pen,0,-h*.24f,w*.08f,-h*.38f,w*.10f,-h*.51f,0,-h*.88f);
            }
        }
        void Ring(Graphics g,int count,float r,float width,Color c,Color tip,int shape,float rotation)
        {
            var save=g.Save();g.RotateTransform(rotation);
            for(int i=0;i<count;i++)
            {
                float jitter=1-.06f*(float)Math.Abs(Math.Sin(Index*37+i*2.4));
                Petal(g,r*jitter,width,c,tip,shape);
                g.RotateTransform(360f/count);
            }
            g.Restore(save);
        }
        // Paint the detailed petals once. Branches and leaves still grow separately.
        void Head(Graphics g,float x,float y,float r,Color c,float rotate)
        {
            if(r<.5f) return;
            float half=radius+3;
            if(head==null)
            {
                int side=(int)Math.Ceiling(half*4);
                head=new Bitmap(side,side,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using(var h=Graphics.FromImage(head))
                {
                    h.SmoothingMode=SmoothingMode.AntiAlias;
                    h.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    h.TranslateTransform(side*.5f,side*.5f);
                    h.ScaleTransform(side/(2*half),side/(2*half));
                    Petals(h,radius,c);
                }
            }
            float d=half*r/radius;
            var state=g.Save();
            g.TranslateTransform(x,y);g.RotateTransform(rotate);
            g.DrawImage(head,new RectangleF(-d,-d,d*2,d*2));
            g.Restore(state);
        }
        void Petals(Graphics g,float r,Color c)
        {
            var s=g.Save();
            Color dark=Blend(c,Art.C(0x58283A),.52f);
            Color tip=Blend(c,Color.White,.39f);
            Color pollen=Art.C(0xF3BC4C);
            switch(Rank)
            {
                case 1: Ring(g,5,r,r*.6f,dark,tip,2,0);break;
                case 2: Ring(g,15,r,r*.29f,c,tip,0,0);break;
                case 3:
                    using(var b=new SolidBrush(tip))
                    using(var p=new GraphicsPath())
                    {
                        p.AddBezier(0,-r*.65f,-r*.8f,-r*.65f,-r*.44f,r*.2f,-r*.75f,r*.62f);
                        p.AddLine(-r*.75f,r*.62f,0,r*.4f);p.AddLine(0,r*.4f,r*.75f,r*.62f);
                        p.AddBezier(r*.75f,r*.62f,r*.44f,r*.2f,r*.8f,-r*.65f,0,-r*.65f);
                        g.FillPath(b,p);using(var pen=new Pen(c,.8f))g.DrawPath(pen,p);
                    }
                    g.Restore(s);return;
                case 4: Ring(g,5,r,r*.8f,c,tip,2,10);break;
                case 5: Ring(g,8,r,r*.78f,c,tip,0,0);break;
                case 6: Ring(g,8,r,r*.51f,dark,tip,2,0);break;
                case 7: Ring(g,5,r,r*1.05f,dark,tip,1,0);break;
                case 8: Ring(g,5,r,r*.85f,c,tip,0,0);break;
                case 9:
                    Ring(g,3,r,r*.85f,dark,c,0,60);
                    Ring(g,3,r*.92f,r*.58f,c,tip,1,0);break;
                case 10:
                    Ring(g,6,r,r*.63f,dark,tip,1,4);
                    for(int i=0;i<6;i++)
                    {
                        using(var pen=new Pen(pollen,.8f)) g.DrawLine(pen,0,0,r*.14f,-r*.5f);
                        Seed(g,dark,r*.14f,-r*.5f,1.8f);g.RotateTransform(60);
                    }
                    break;
                case 11:
                    for(int i=0;i<7;i++)
                    {
                        float size=r*(1-i*.122f);
                        Ring(g,23-i*2,size,r*.22f,dark,Blend(tip,c,i*.13f),1,i*19);
                    }
                    break;
            }
            float core=r*(Rank==2 || Rank==5?.28f:.18f);
            Seed(g,dark,0,0,core);
            for(int i=0;i<10;i++)
            {
                Seed(g,Rank==5?c:pollen,core*.73f,0,Math.Max(.48f,core*.23f));g.RotateTransform(36);
            }
            Seed(g,Rank==5?Art.C(0x353333):pollen,0,0,core*.58f);
            g.Restore(s);
        }
        void Paint(Graphics canvas,float t,float bloom,float strength=1)
        {
            float u=1-(1-t)*(1-t);
            float stem=(Height-radius)*u;
            // GDI+ can report OutOfMemory for a Bezier whose control points
            // collapse to one raster position. Wait until the forks span a pixel.
            if(stem<1) return;
            float lean=bend*u+(float)Math.Sin(t*Math.PI*2)*(1-t)*radius*.35f;
            Color green=Color.FromArgb((int)(175*strength+80*bloom),leaf);
            float thick=1.1f+Rank*.16f;
            using(var pen=new Pen(green,thick){StartCap=LineCap.Round,EndCap=LineCap.Round})
                canvas.DrawBezier(pen,0,1,lean*.18f,-stem*.44f,lean*1.08f,-stem*.58f,lean,-stem);
            // Before a win the silhouette consists only of a stem and a few fine forks.
            float reach=Math.Min(18,stem*.21f);
            int forks=reach<1?0:Rank<5?1:Rank<9?2:3;
            using(var fine=new Pen(Color.FromArgb((int)(145*strength),leaf),thick*.63f){EndCap=LineCap.Round})
                for(int i=0;i<forks;i++)
                {
                    float f=.6f-i*.19f,v=1-f;
                    float x=lean*(.54f*v*v*f+3.24f*v*f*f+f*f*f);
                    float y=-stem*(1.32f*v*v*f+1.74f*v*f*f+f*f*f);
                    float extent=(i+Index)%2==0?reach:-reach;
                    canvas.DrawBezier(fine,x,y,x+extent*.14f,y-reach*.6f,x+extent*.88f,y-reach*.44f,x+extent,y-1.32f*reach);
                }
            // The side branches are stroked before Head checks its radius.
            // Skip the entire subpixel bloom, including leaves and branches.
            float r=radius*bloom;
            if(r<1) return;
            float flourish=(float)Math.Sin(Math.PI*bloom);
            for(int i=0;i<2+Rank/2;i++)
            {
                float f=.12f+i*.68f/(2+Rank/2);
                float w=radius*(.35f+.08f*(i%3))*u*bloom;
                int d=(i+Index)%2==0?1:-1;
                float left=1-f;
                float stemX=lean*(.54f*left*left*f+3.24f*left*f*f+f*f*f);
                float stemY=-stem*(1.32f*left*left*f+1.74f*left*f*f+f*f*f);
                Leaf(canvas,Blend(green,Color.White,(i%3)*.11f),stemX,stemY,d*w*2.7f,-w*2.2f,d*w*.6f);
            }
            if(Rank==3 || Rank==8 || Rank==7 || Rank==10)
            {
                int n=Rank==3?4:Rank==8?7:2;
                for(int i=0;i<n;i++)
                {
                    float d=i%2==0?1:-1;
                    float f=1-(i+1)*radius*(Rank==8?.64f:1.10f)/(Height-radius),left=1-f;
                    float y=-stem*(1.32f*left*left*f+1.74f*left*f*f+f*f*f);
                    float x=lean*(.54f*left*left*f+3.24f*left*f*f+f*f*f);
                    using(var p=new Pen(green,thick*.65f))
                        canvas.DrawBezier(p,x,y,x+d*r*.52f,y-r*.4f,x+d*r*.84f,y-r*.34f,x+d*r*.96f,y-r*.2f);
                    Head(canvas,x+d*r*.96f,y-r*.16f,r*(Rank==8?.49f:.59f),petal,d*(20+15*flourish));
                }
            }
            Head(canvas,lean,-stem,Rank==8?r*.62f:r,petal,angle+13*flourish);
        }
    }
}
