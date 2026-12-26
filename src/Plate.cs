using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Game2048
{
    public partial class Window
    {
        const float CX=312,CY=316,Pitch=124;
        static float X(int i){return CX+(i%4-1.5f)*Pitch;}
        static float Y(int i){return CY+(i/4-1.5f)*Pitch;}
        static readonly int[] TileColors={0,0xF9EBDC,0xFFDA92,0xFF972F,0xFF6221,0xFB4024,0xDF1F0F,
            0xF9B817,0xF6990C,0xE47D0B,0xC65910,0xAA3A0A,0x964526,0x965261,0x825977,0x655788,0x466985,0x37766B};
        static readonly Color Frame=Art.C(0xB9A693),Ivory=Art.C(0xFAF6EE);
        const float CellSide=114,TileRadius=19;
        static GraphicsPath Round(float x,float y,float w,float h,float radius)
        {
            float d=radius*2;
            var p=new GraphicsPath();
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);
            p.CloseFigure();return p;
        }
        void DrawPlate()
        {
            for(int n=1;n<=16;n++)
            {
                using(var ring=Round(49-n,53-n*.5f,526+2*n,526+2*n,25+n))
                using(var pen=new Pen(Alpha(13-n*3/4,Art.C(0x947458)),2)) g.DrawPath(pen,ring);
            }
            using(var frame=Round(49,53,526,526,25))
            using(var center=Round(66,70,492,492,9))
            using(var paint=new SolidBrush(Frame))
            {
                frame.AddPath(center,false);
                g.FillPath(paint,frame);
            }
        }
        void Grid()
        {
            for(int i=0;i<16;i++)
            {
                float x=X(i)-CellSide/2,y=Y(i)-CellSide/2;
                using(var path=Round(x,y,CellSide,CellSide,15))
                using(var fill=new LinearGradientBrush(new RectangleF(x,y-1,CellSide,CellSide+2),Color.White,Color.White,90f))
                {
                    fill.InterpolationColors=new ColorBlend{
                        Positions=new[]{0f,.018f,.055f,.25f,1f},
                        Colors=new[]{Alpha(50,Art.C(0x896A50)),Alpha(65,Ivory),Alpha(87,Ivory),Alpha(91,Ivory),Alpha(85,Ivory)}};
                    g.FillPath(fill,path);
                }
            }
        }
        Bitmap lastFrame;
        void GridSurface()
        {
            g.DrawImage(glassView,new RectangleF(64,68,496,496));
            Rect(Alpha(144,Art.C(0x87684F)),64,68,496,496);
            g.DrawImage(grid,new RectangleF(64,68,496,496));
        }
        void BoardSurface(long now,long age)
        {
            bool ending=!game.Active && !review;
            bool win=game.State==Result.Won;
            float reveal=ending?Smooth((age-400)/(win?675f:430f)):0;
            if(reveal<=0)
            {
                GridSurface();
                BirdGlass(new Rectangle(66,70,492,492),true);
                DrawBoard(now-moved,age);
            }
            else if(reveal<1)
            {
                // Fade a single native-resolution snapshot. The revealed garden
                // already exists behind it and does not need another copy.
                if(lastFrame==null)
                {
                    int n=grid.Width;
                    lastFrame=Layer(n,n,n/496f,delegate{
                        g.TranslateTransform(-64,-68);
                        GridSurface();
                        DrawBoard(670,670);
                    });
                }
                using(var a=new ImageAttributes())
                {
                    var matrix=new ColorMatrix();matrix.Matrix33=1-reveal;
                    a.SetColorMatrix(matrix);
                    g.DrawImage(lastFrame,new Rectangle(64,68,496,496),0,0,lastFrame.Width,lastFrame.Height,GraphicsUnit.Pixel,a);
                }
            }
            if(ending) DrawEndFrame(age,win);
            else g.DrawImage(desk,new RectangleF(0,0,W,H));
        }

        // The face has a single flat tint. Only the shadow outside it varies.
        void MakeTile(int rank,int side,bool mono=false)
        {
            Color c=rank==OneFace?Color.White:rank==0?Art.C(0x79BDEB):Art.C(TileColors[rank]);
            if(mono) c=Neutral(c);
            int opacity=rank==OneFace?64:rank==0?200:rank<3?101:rank<7?123:138;
            int[] pixels=new int[side*side];
            for(int j=0;j<side;j++)
            for(int i=0;i<side;i++)
            {
                double x=(i+.5)*130/side-65,y=(j+.5)*130/side-65;
                double dx=Math.Max(0,Math.Abs(x)-38.5),dy=Math.Max(0,Math.Abs(y)-38.5);
                double depth=TileRadius-Math.Sqrt(dx*dx+dy*dy);
                double coverage=Unit((float)(depth*side/130+.5));
                // A diffuse contact shadow, displaced towards the bottom.
                double edge=(depth+1.6)/4.4;
                int shadow=(int)((1-coverage)*Math.Max(0,11+44*y/64)*Math.Exp(-edge*edge));
                int alpha=(int)(opacity*coverage);
                if(mono)
                {
                    int tone=(c.R*alpha+66*shadow)/255;
                    pixels[j*side+i]=((alpha+shadow)<<24)|(tone*0x010101);
                    continue;
                }
                pixels[j*side+i]=(alpha+shadow)<<24 | ((c.R*alpha+shadow*92)/255)<<16 |
                    ((c.G*alpha+shadow*59)/255)<<8 | (c.B*alpha+shadow*36)/255;
            }
            Bitmap bmp=Sheet(side,side);
            (mono?echoTiles:tiles)[rank]=bmp;
            CopyPixels(bmp,pixels,ImageLockMode.WriteOnly);
            using(var canvas=Graphics.FromImage(bmp))
            {
                Quality(canvas); canvas.ScaleTransform(side/130f,side/130f);
                if(rank==0)
                {
                    using(var font=new Font("Arial",57,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var fmt=StringFormat.GenericTypographic)
                    {
                        fmt.Alignment=fmt.LineAlignment=StringAlignment.Center;
                        canvas.DrawString("?",font,Brushes.White,65,65,fmt);
                    }
                    return;
                }
                string n=rank==OneFace?"1":(1<<rank).ToString();
                Color ink=rank<=2 || rank==OneFace?Art.C(0x756450):Color.White;
                Numerals.Draw(canvas,n,65,65,90,n.Length<3?42:36,mono?Neutral(ink):ink);
            }
        }
        void Tile(int rank,float x,float y,float scale,float opacity)
        {
            if(scale<=.01f)return;
            if(rank==Game.MugenRank)
            {
                using(var pen=new Pen(Color.Black,6*scale){StartCap=LineCap.Round,EndCap=LineCap.Round})
                {
                    float w=42*scale,h=48*scale;
                    g.DrawBezier(pen,x,y,x-w,y-h,x-w,y+h,x,y);
                    g.DrawBezier(pen,x,y,x+w,y-h,x+w,y+h,x,y);
                }
                return;
            }
            if(rank==-2) rank=0; // Hidden spawn uses its own face, independent of the real value.
            if(rank==Game.OneRank) rank=OneFace;
            bool mono=game.Echoing && replay==null;
            var faces=mono?echoTiles:tiles;
            if(faces[rank]==null) MakeTile(rank,tiles[1].Width,mono);
            float s=ScaleFactor;
            float side=130*scale;
            if(scale==1)
            {
                side=faces[rank].Width/s;
                x=(float)Math.Round((x-65)*s)/s+side/2;
                y=(float)Math.Round((y-65)*s)/s+side/2;
            }
            // The tint overlays a stationary, unblurred view of the plants.
            if(scale>.2f)
            {
                float inset=.45f/s, half=57.5f*side/130-inset;
                using(var path=Round(x-half,y-half,2*half,2*half,TileRadius*side/130-inset))
                {
                    Color backing=rank==OneFace?Alpha(136,Color.White):mono?Color.FromArgb(246,246,246):Ivory;
                    using(var baseFill=new SolidBrush(backing)) g.FillPath(baseFill,path);
                    if(!mono && replay==null && (patchCount>0 || (clearPlants!=null && y+half>plantTop)))
                    {
                        var save=g.Save();
                        g.SetClip(path,CombineMode.Intersect);
                        int left=(int)(x-half),top=(int)(y-half),length=(int)(half*2)+2;
                        if(y+half>plantTop) g.DrawImage(clearPlants,new Rectangle(left,top,length,length),left*gardenScale,top*gardenScale,
                            length*gardenScale,length*gardenScale,GraphicsUnit.Pixel);
                        BirdGlass(new Rectangle(left,top,length,length),true);
                        g.Restore(save);
                    }
                }
            }
            g.DrawImage(faces[rank],new RectangleF(x-side/2,y-side/2,side,side));
        }
    }
}
