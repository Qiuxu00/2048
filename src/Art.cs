using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Game2048
{
    public static class Art
    {
        public static Color C(int hex) { return Color.FromArgb((hex>>16)&255,(hex>>8)&255,hex&255); }

        // File icon only. The game itself uses text controls.
        public static void Logo(Graphics g,float x,float y,float size)
        {
            g.Clear(C(0x222421));
            using(var f=new Font("Arial",size*.42f,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var format=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            {
                g.DrawString("20",f,Brushes.White,x+size/2,y+size*.28f,format);
                g.DrawString("48",f,Brushes.White,x+size/2,y+size*.73f,format);
            }
        }
    }

    public partial class Window
    {
        Graphics g;
        static readonly Color Ink=Art.C(0x191B18), Sub=Art.C(0x6F6D63), Moss=Art.C(0x585F47),
            Line=Color.FromArgb(68,81,75,65), Paper=Art.C(0xF3F0EB), Rust=Art.C(0xAC4D1B);
        static Color Alpha(int alpha,Color color) {return Color.FromArgb(alpha,color);}
        void Rect(Color color,float x,float y,float w,float h)
        {
            using(var b=new SolidBrush(color)) g.FillRectangle(b,x,y,w,h);
        }
        void Rule(Color color,float x,float y,float w,float thickness=1)
        {
            Rect(color,x,y,w,thickness);
        }
        // align -1, 0, 1: left, center, right
        void TextAt(string text,float x,float y,float size,Color color,bool bold=false,int align=-1,string face="Arial")
        {
            using(var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(color))
            using(var fmt=StringFormat.GenericTypographic)
            {
                fmt.Alignment=(StringAlignment)(align+1);
                fmt.LineAlignment=StringAlignment.Center;
                fmt.FormatFlags|=StringFormatFlags.NoWrap;
                g.DrawString(text,f,b,new PointF(x,y),fmt);
            }
        }
        void Button(string id,string label,float x,float y,float w,float h,bool solid=false)
        {
            hits[id]=new RectangleF(x,y,w,h);
            bool hot=hover==id;
            if(solid) Rect(pressed==id?Rust:hot?Moss:Ink,x,y,w,h);
            else
            {
                if(hot) Rect(Alpha(97,Color.White),x,y,w,h);
                Rule(hot?Ink:Line,x,y+h-1,w,hot?2:1);
            }
            TextAt(label,x+w/2,y+h/2+(pressed==id?1:0),13,solid?Paper:Ink,true,0);
        }
        static string TimeText(long ms,bool precise)
        {
            return String.Format("{0:00}:{1:00}",ms/60000,(ms/1000)%60)+
                (precise?"."+(ms%1000).ToString("000"):"."+(ms%1000)/100);
        }

        Bitmap backdrop,desk,grid;
        const int OneFace=18;
        readonly Bitmap[] tiles=new Bitmap[OneFace+1];
        void DropArt()
        {
            ReleaseEcho();
            if(backdrop!=null) backdrop.Dispose();
            if(desk!=null) desk.Dispose();
            if(grid!=null)grid.Dispose();
            if(lastFrame!=null) lastFrame.Dispose();
            lastFrame=null;
            grid=null;
            DisposeTilt();
            backdrop=desk=null;
            for(int i=0;i<tiles.Length;i++)
            {
                if(tiles[i]!=null) tiles[i].Dispose();
                tiles[i]=null;
            }
        }
        static void Quality(Graphics canvas)
        {
            canvas.SmoothingMode=SmoothingMode.AntiAlias;
            canvas.TextRenderingHint=TextRenderingHint.AntiAlias;
            canvas.PixelOffsetMode=PixelOffsetMode.HighQuality;
        }
        // All internal surfaces are packed 32-bit premultiplied bitmaps.
        static void CopyPixels(Bitmap image,int[] pixels,ImageLockMode mode)
        {
            int width=image.Width,height=image.Height;
            if(pixels.Length!=width*height) throw new ArgumentException("Pixel buffer size mismatch");
            var data=image.LockBits(new Rectangle(0,0,width,height),mode,PixelFormat.Format32bppPArgb);
            try
            {
                if(mode==ImageLockMode.ReadOnly) Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                else Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
            }
            finally {image.UnlockBits(data);}
        }
        Bitmap Layer(int w,int h,float scale,Action paint)
        {
            var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            var previous=g;
            try
            {
                using(var canvas=Graphics.FromImage(bmp))
                {
                    g=canvas;Quality(g);g.ScaleTransform(scale,scale);paint();
                }
                return bmp;
            }
            catch {bmp.Dispose();throw;}
            finally {g=previous;}
        }
        void Prepare()
        {
            if(backdrop!=null && backdrop.Size==ClientSize) return;
            DropArt();
            backdrop=Layer(ClientSize.Width,ClientSize.Height,ScaleFactor,delegate {
                using(var bg=new LinearGradientBrush(new Rectangle(-2,-2,W+4,H+4),Art.C(0xFFFCF5),Art.C(0xF6F1E7),62))
                    g.FillRectangle(bg,-2,-2,W+4,H+4);
                for(int j=0;j<6;j++)
                {
                    var state=g.Save();
                    g.TranslateTransform(-120+j*167,-25);g.RotateTransform(34);
                    using(var light=new LinearGradientBrush(new Rectangle(0,-800,165,2000),Alpha(34,Color.White),Color.Transparent,0f))
                        g.FillRectangle(light,0,-800,164,2000);
                    g.Restore(state);
                }
                for(int y=0;y<H;y+=3) Rule(Alpha(5,Ink),0,y,W,0.65f);
            });
            desk=Layer(ClientSize.Width,ClientSize.Height,ScaleFactor,DrawPlate);
            int side=(int)Math.Round(130*ScaleFactor);
            int n=(int)Math.Ceiling(496*ScaleFactor);
            grid=Layer(n,n,n/496f,delegate {g.TranslateTransform(-64,-68);Grid();});
            for(int i=1;i<=11;i++)
                MakeTile(i,side);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if(ClientSize.Width<2 || ClientSize.Height<2) return;
            g=e.Graphics;Prepare();hits.Clear();
            if(replay!=null || showingHistory) g.DrawImageUnscaled(backdrop,0,0);
            Quality(g);
            g.ScaleTransform(ScaleFactor,ScaleFactor);
            if(intro) DrawIntro(); else if(game.Lab && showingHistory) DrawLabHistory(); else if(replay!=null) DrawReplay(); else if(showingHistory) DrawHistory(); else DrawGame();
        }
    }
}
