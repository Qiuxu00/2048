using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Game2048
{
    public partial class Window
    {
        PointF originTilt,targetTilt;
        long tiltStart=-1000;
        Bitmap plane,projected;
        PointF projectedTilt;
        long projectedGarden=-1;
        ulong projectedBoard;
        bool reusableTilt;
        int[] sourcePixels,viewPixels;
        const int TiltDuration=180;
        const float Perspective=.000213f;
        PointF TiltAt(long now)
        {
            float t=Smooth((now-tiltStart)/(float)TiltDuration);
            return new PointF(originTilt.X+(targetTilt.X-originTilt.X)*t,
                              originTilt.Y+(targetTilt.Y-originTilt.Y)*t);
        }
        void SetTilt(int direction)
        {
            long now=watch.ElapsedMilliseconds;
            PointF next=new PointF(direction==0?-1:direction==2?1:0,direction==1?-1:direction==3?1:0);
            if(next==targetTilt) return;
            originTilt=TiltAt(now);targetTilt=next;tiltStart=now;
            Invalidate();
        }
        void DisposeTilt()
        {
            if(plane!=null) plane.Dispose();
            if(projected!=null) projected.Dispose();
            plane=projected=null;sourcePixels=viewPixels=null;reusableTilt=false;
        }
        // The plane is pivoted about its center. Project and unproject use the
        // same camera, so dragging works on the expanded side as well.
        public static PointF BoardPoint(PointF p,PointF tilt,bool inverse)
        {
            float kx=1-.014f*tilt.X*tilt.X,ky=1-.014f*tilt.Y*tilt.Y;
            float x=p.X-CX,y=p.Y-CY;
            if(inverse){x/=kx;y/=ky;}
            float depth=1+(inverse?-1:1)*Perspective*(x*tilt.X+y*tilt.Y);
            return new PointF(CX+x*(inverse?1:kx)/depth,CY+y*(inverse?1:ky)/depth);
        }
        static int Sample(int a,int b,int t)
        {
            const uint mask=0xff00ff;
            uint u=(uint)a,v=(uint)b,w=(uint)t;
            uint lo=((u&mask)*(256-w)+(v&mask)*w)>>8;
            uint hi=(((u>>8)&mask)*(256-w)+((v>>8)&mask)*w);
            return (int)((lo&mask)|(hi&0xff00ff00));
        }
        void PerspectiveBoard(long now,long age)
        {
            PointF tilt=TiltAt(now);
            if(Math.Abs(tilt.X)+Math.Abs(tilt.Y)<.001f){BoardSurface(now,age);return;}
            int n=Math.Max(480,(int)(600*Math.Min(ScaleFactor,1.5f)));
            if(plane==null || plane.Width!=n)
            {
                DisposeTilt();
                plane=Sheet(n,n);projected=Sheet(n,n);
                sourcePixels=new int[n*n];viewPixels=new int[n*n];
            }
            bool settled=patchCount==0 && game.Active && now-moved>=SlideMs+SettleMs;
            var boundsOnScreen=new RectangleF(CX-300,CY-300,600,600);
            if(settled && reusableTilt && projectedTilt==tilt && projectedGarden==gardenFrame && projectedBoard==game.Tiles)
            {
                g.DrawImage(projected,boundsOnScreen);
                return;
            }
            reusableTilt=settled;
            projectedTilt=tilt;projectedGarden=gardenFrame;projectedBoard=game.Tiles;
            var main=g;
            using(var surface=Graphics.FromImage(plane))
            {
                g=surface;Quality(g);g.Clear(Color.Transparent);
                g.ScaleTransform(n/600f,n/600f);g.TranslateTransform(300-CX,300-CY);
                BoardSurface(now,age);
            }
            g=main;
            CopyPixels(plane,sourcePixels,ImageLockMode.ReadOnly);
            float mid=(n-1)*.5f,dx=1/(1-.014f*tilt.X*tilt.X),dy=1/(1-.014f*tilt.Y*tilt.Y);
            float px=Perspective*600/n*tilt.X,py=Perspective*600/n*tilt.Y;
            for(int y=0,index=0;y<n;y++)
            {
                float v=(y-mid)*dy;
                for(int x=0;x<n;x++,index++)
                {
                    float u=(x-mid)*dx,inv=1/(1-u*px-v*py);
                    float bx=mid+u*inv,by=mid+v*inv;
                    if(bx<0 || by<0 || bx>=n-1 || by>=n-1){viewPixels[index]=0;continue;}
                    int ix=(int)bx,iy=(int)by,z=iy*n+ix;
                    int tx=(int)((bx-ix)*256),ty=(int)((by-iy)*256);
                    viewPixels[index]=Sample(Sample(sourcePixels[z],sourcePixels[z+1],tx),
                        Sample(sourcePixels[z+n],sourcePixels[z+n+1],tx),ty);
                }
            }
            CopyPixels(projected,viewPixels,ImageLockMode.WriteOnly);
            g.DrawImage(projected,boundsOnScreen);
        }
    }
}
