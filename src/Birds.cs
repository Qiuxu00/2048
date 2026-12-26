using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Game2048
{
    public partial class Window
    {
        readonly Random sky=new Random(Guid.NewGuid().GetHashCode());
        readonly List<Bird> birds=new List<Bird>(3);
        long nextBird;
        sealed class Bird
        {
            public readonly long Start;
            public readonly int Hops;
            public readonly float Down,Up,Ground,Beat,Land,Exit,From,To,Arc,Size;
            public readonly bool Giant;
            readonly float climbArc,groundY,topY,facing;
            public Bird(Random rng,long start) : this(rng,start,rng.Next(1000)==0) {}
            public Bird(Random rng,long start,bool giant)
            {
                Start=start;
                Giant=giant;
                Hops=rng.Next(2,6);
                Ground=giant?rng.Next(6000,10001)/1000f:.46f+Hops*rng.Next(520,920)/1000f;
                Beat=(Ground-.46f)/Hops;
                Down=rng.Next(2100,3600)/1000f;
                Up=rng.Next(1800,2900)/1000f;
                Size=giant?20f:rng.Next(82,116)/100f;
                // Match the height of the extended legs to the bottom edge.
                groundY=giant?H-6-11*Size:614;
                topY=-21*Size;
                facing=rng.Next(2)==0?1:-1;
                From=rng.Next(24,W-24);
                To=rng.Next(24,W-24);
                float travel=rng.Next(16,39)*Hops;
                // Leave space for the tail and beak through every hop.
                Land=giant?W/2-facing*(travel/2+rng.Next(-20,21)):rng.Next(30,W-30);
                if(!giant && (Land+travel*facing<25 || Land+travel*facing>W-25)) facing=-facing;
                Exit=Land+travel*facing;
                Arc=rng.Next(24,W-24);
                climbArc=rng.Next(24,W-24);
            }
            public float X,Y;
            public bool Draw(Graphics g,long now)
            {
                float t=(now-Start)/1000f;
                if(t>=Down+Ground+Up) return false;
                float x,y,angle=0,wing=0,feet=1,face;
                if(t<Down || t>=Down+Ground)
                {
                    bool rise=t>=Down;
                    float time=rise?t-Down-Ground:t;
                    float u=time/(rise?Up:Down);
                    float a=rise?Exit:From,b=rise?To:Land;
                    float distance=rise?u*u:u*(2-u);
                    float control=rise?climbArc:Arc;
                    float v=1-distance;
                    x=v*v*a+2*v*distance*control+distance*distance*b;
                    face=Giant?facing:(v*(control-a)+distance*(b-control)>=0?1:-1);
                    y=rise?groundY+(topY-groundY)*distance:topY+(groundY-topY)*distance;
                    // Integrate a linear frequency ramp so wing phase never jumps.
                    float cycles=rise?time*(5+3*u):time*(1.6f+1.9f*u);
                    wing=(float)Math.Sin(2*Math.PI*cycles*(Giant?.22:1))*(rise?1:.35f+.65f*u);
                    feet=rise?1-Smooth(u*6):Smooth((u-.78f)*5);
                    angle=(Giant?(rise?-8:5):(rise?-27:13))*(1-feet);
                }
                else
                {
                    float step=Math.Min(Hops,Math.Max(0,(t-Down-.23f)/Beat));
                    float n=(float)Math.Floor(step),p=Unit((step-n)/.72f);
                    float lift=4*p*(1-p);
                    face=Exit>Land?1:-1;
                    x=Land+(Exit-Land)*(n+p)/Hops;
                    y=groundY-lift*(Giant?70:14+3*(n%3));
                    feet=1-.62f*lift-.5f*(float)Math.Sin(Math.PI*Unit((step-n-.72f)/.28f));
                    wing=-.15f+.35f*lift;
                    angle=(Giant?-3:-7)*lift;
                }
                X=x;Y=y;
                if(g==null) return true;
                var state=g.Save();
                g.TranslateTransform(x,y);
                g.ScaleTransform(face*Size,Size);
                g.RotateTransform(angle);
                float footY=7+4*feet;
                for(int i=-3;i<=3;i+=6)
                {
                    g.DrawLine(Pens.Peru,i,5,i-1,footY);
                    g.DrawLine(Pens.Peru,i-1,footY,i+2,footY);
                }
                g.FillEllipse(Brushes.Goldenrod,-17,-3-wing*2,12,5);
                g.FillEllipse(Brushes.Khaki,-11,-7,22,15);
                g.FillEllipse(Brushes.LemonChiffon,-7,-2,16,9);
                g.FillEllipse(Brushes.Khaki,0,-12,14,14);
                g.FillEllipse(Brushes.SaddleBrown,8,-8,2.6f,2.6f);
                g.FillEllipse(Brushes.Goldenrod,13,-5,5,2.6f);
                g.RotateTransform(18+47*wing);
                g.FillEllipse(Brushes.Gold,-13,-4,15,8);
                g.FillEllipse(Brushes.PaleGoldenrod,-13,-4,14,5);
                g.Restore(state);
                return true;
            }
        }
        // Composite a complete silhouette at once, so overlapping feathers
        // have the same transmission as the rest of the bird under glass.
        Bitmap birdLayer;
        ImageAttributes transmission;
        readonly Rectangle[] patches=new Rectangle[3];
        int patchCount;
        void ReleaseBirdLayer()
        {
            if(birdLayer!=null) birdLayer.Dispose();
            if(transmission!=null) transmission.Dispose();
            birdLayer=null;transmission=null;patchCount=0;
        }
        void PrepareBirds(long now)
        {
            patchCount=0;
            if(!game.Active || !game.Reached) return;
            for(int i=birds.Count-1;i>=0;i--)
                if(!birds[i].Draw(null,now)) birds.RemoveAt(i);
            if(birds.Count<3 && now>=nextBird)
            {
                var bird=new Bird(sky,now);
                bird.Draw(null,now);
                birds.Add(bird);
                nextBird=now+sky.Next(1550,4500);
            }
            if(birds.Count==0) return;
            if(birdLayer==null)
            {
                birdLayer=Sheet(garden.Width,garden.Height);
                transmission=new ImageAttributes();
                var matrix=new ColorMatrix();matrix.Matrix33=.43f;
                transmission.SetColorMatrix(matrix);
            }
            using(var canvas=Graphics.FromImage(birdLayer))
            {
                canvas.Clear(Color.Transparent);
                Quality(canvas);
                canvas.ScaleTransform(gardenScale,gardenScale);
                foreach(var bird in birds)
                {
                    float r=22*bird.Size;
                    var area=Rectangle.Intersect(new Rectangle(0,0,W,H),
                        Rectangle.Ceiling(new RectangleF(bird.X-r,bird.Y-r,2*r,2*r)));
                    if(area.Width<=0 || area.Height<=0) continue;
                    bird.Draw(canvas,now);
                    for(int i=patchCount-1;i>=0;i--)
                    {
                        if(!patches[i].IntersectsWith(area)) continue;
                        area=Rectangle.Union(patches[i],area);
                        patches[i]=patches[--patchCount];
                        i=patchCount;
                    }
                    patches[patchCount++]=area;
                }
            }
        }
        void BirdGlass(Rectangle bounds,bool dim)
        {
            for(int i=0;i<patchCount;i++)
            {
                var area=Rectangle.Intersect(patches[i],bounds);
                if(area.Width<=0 || area.Height<=0) continue;
                g.DrawImage(birdLayer,area,area.X*gardenScale,area.Y*gardenScale,
                    area.Width*gardenScale,area.Height*gardenScale,GraphicsUnit.Pixel,dim?transmission:null);
            }
        }
        void BirdBackground(bool flat)
        {
            if(patchCount==0) return;
            var screen=new Rectangle(0,0,W,H);
            var controls=new Rectangle(616,35,336,553);
            var saved=g.Save();
            if(flat)
                using(var rim=Round(49,53,526,526,25)) g.SetClip(rim,CombineMode.Exclude);
            g.ExcludeClip(controls);
            BirdGlass(screen,false);
            g.Restore(saved);
            BirdGlass(controls,true);
            if(flat) BirdGlass(new Rectangle(66,70,492,492),true);
        }
    }
}
