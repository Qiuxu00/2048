using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Game2048
{
    public partial class Window
    {
        readonly List<Plant> plants=new List<Plant>();
        readonly List<Shoot> shoots=new List<Shoot>();
        struct Shoot {public int X,Height; public long Start;}
        struct Speck {public float X,Y,Drift,Fall,Delay,Scale;public int Shade;}
        Game planted;
        long bloomAt=-1;
        Bitmap rootlets,garden,frost,smallBackdrop,clearPlants;
        float gardenScale;
        Bitmap glassView,playfield;
        long panelFrame=-1000;
        bool cachedField;
        int[] low,high;
        void UpdateGlass(bool board)
        {
            int n=grid.Width;
            if(glassView==null || glassView.Width!=n)
            {
                if(glassView!=null) glassView.Dispose();
                glassView=Sheet(n,n);
                low=new int[frost.Width*frost.Height];high=new int[n*n];
            }
            int w=frost.Width;
            CopyPixels(frost,low,ImageLockMode.ReadOnly);
            if(board) Expand(low,w,high,glassView,64/4,68/4,496/4,496/4);
        }
        // Reuse the horizontally interpolated rows across the whole scanline.
        int[] rowA,rowB;
        void Expand(int[] source,int stride,int[] result,Bitmap output,int left,int top,int width,int height)
        {
            int w=output.Width,h=output.Height;
            if(rowA==null || rowA.Length<w){rowA=new int[w];rowB=new int[w];}
            int stepX=(width<<16)/w,stepY=(height<<16)/h;
            int previous=-2;
            for(int y=0,k=0;y<h;y++)
            {
                int sy=Math.Min((height-1)*256-1,Math.Max(0,((y*stepY+stepY/2)>>8)-128));
                int row=sy>>8;
                if(row!=previous)
                {
                    bool reuse=row==previous+1;
                    var tmp=rowA;rowA=rowB;rowB=tmp;
                    int offset=(top+row)*stride+left;
                    for(int x=0;x<w;x++)
                    {
                        int sx=Math.Min((width-1)*256-1,Math.Max(0,((x*stepX+stepX/2)>>8)-128));
                        int i=offset+(sx>>8);
                        if(!reuse) rowA[x]=Sample(source[i],source[i+1],sx&255);
                        rowB[x]=Sample(source[i+stride],source[i+stride+1],sx&255);
                    }
                    previous=row;
                }
                for(int x=0;x<w;x++) result[k++]=Sample(rowA[x],rowB[x],sy&255);
            }
            CopyPixels(output,result,ImageLockMode.WriteOnly);
        }
        List<Speck> powder;
        long growUntil=-1,plantsUntil=-1;
        int plantTop=H;
        bool gardenDirty=true;
        long gardenFrame=-1;
        static float Unit(float t){return Math.Max(0,Math.Min(1,t));}
        static float Smooth(float t){t=Unit(t);return t*t*(3-2*t);}
        static Bitmap Sheet(int w,int h){return new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
        void ClearGarden()
        {
            foreach(var p in plants) p.Dispose();
            plants.Clear();shoots.Clear();powder=null;planted=null;growUntil=plantsUntil=-1;
            bloomAt=-1;birds.Clear();brokenGame=null;fragments.Clear();
            if(lastFrame!=null){lastFrame.Dispose();lastFrame=null;}
            gardenDirty=true;
            ReleaseGardenLayers();
        }
        void ReleaseGardenLayers()
        {
            ReleaseBirdLayer();
            if(playfield!=null) playfield.Dispose();
            playfield=null;cachedField=false;
            if(rootlets!=null) rootlets.Dispose();
            if(garden!=null) garden.Dispose();
            if(frost!=null) frost.Dispose();
            if(clearPlants!=null) clearPlants.Dispose();
            clearPlants=null;
            if(panel!=null) panel.Dispose();
            if(smallBackdrop!=null) smallBackdrop.Dispose();
            smallBackdrop=null;
            panel=null;
            if(glassView!=null) glassView.Dispose();
            glassView=null;
            high=low=rowA=rowB=panelOutput=null;
            rootlets=garden=frost=null;
        }
        void PlantRoots()
        {
            gardenScale=ScaleFactor;
            int w=(int)Math.Round(W*gardenScale);
            rootlets=Sheet(w,(int)Math.Ceiling(48*gardenScale));
            garden=Sheet(w,(int)Math.Round(H*gardenScale));frost=Sheet(W/4,H/4);
            int boardSide=(int)Math.Ceiling(570*gardenScale);
            clearPlants=Sheet(boardSide,boardSide);
            panel=Sheet((int)Math.Round((W-PanelLeft)*gardenScale),garden.Height);
            panelOutput=new int[panel.Width*panel.Height];
            var rng=new Random(game.GardenSeed);
            using(var c=Graphics.FromImage(rootlets))
            using(var pen=new Pen(Art.C(0xB6D4A6),1.6f){EndCap=LineCap.Round})
            {
                Quality(c);
                c.ScaleTransform(gardenScale,gardenScale);
                for(int i=0;i<14;i++)
                {
                    float x=(i+.5f)*W/14+rng.Next(-18,19),h=rng.Next(13,34),dx=rng.Next(3,12)*(i%2==0?1:-1);
                    c.DrawBezier(pen,x,48,x,48-h*.52f,x+dx,48-h*.67f,x+dx,48-h);
                    if(i%3!=0)
                        c.DrawBezier(pen,x+dx*.26f,48-h*.44f,x,48-h*.64f,x-dx*.75f,48-h*.59f,x-dx,48-h*.83f);
                }
            }
        }
        int ChooseRoot(int rank,int height,Random rng)
        {
            // Sample across the whole field. Random weighting avoids repeatedly
            // snapping to the same widest gap, especially in a full garden.
            int pad=rank<5?12:50;
            int best=0;
            double bestScore=-1;
            for(int k=0;k<16;k++)
            {
                int x=rank==11?rng.Next(136,489):rng.Next(pad,W-pad);
                if(rank>=6 && (x<108 || (x>514 && x<624))) continue;
                float space=rank==11?94:rank>=6?78:36;
                foreach(var other in plants)
                {
                    int dx=Math.Abs(other.TipX-x),dy=Math.Abs(other.Height-height);
                    if(rank==11 && other.Rank>=9) dy=Math.Max(0,dy-36);
                    space=Math.Min(space,dx+.65f*dy);
                }
                double score=space*(.55+rng.NextDouble());
                if(score>bestScore){bestScore=score;best=x;}
            }
            return bestScore<0?rng.Next(136,489):best;
        }
        void SyncGarden(bool move)
        {
            bool reset=game!=planted;
            if(reset)
            {
                ClearGarden();planted=game;PlantRoots();
            }
            long now=watch.ElapsedMilliseconds;
            if(!game.Active || !game.Reached){birds.Clear();patchCount=0;}
            if(game.Reached && bloomAt>=0) return;
            if(game.Reached){bloomAt=now;nextBird=now+1200;}
            else bloomAt=-1;
            var counts=new int[12];
            int previousCount=plants.Count;
            for(int j=plants.Count-1;j>=0;j--)
            {
                Plant p=plants[j];
                if(p.Index>=game.Flowers(p.Rank)) {plants.RemoveAt(j);p.Dispose();}
                else counts[p.Rank]++;
            }
            for(int r=11;r>0;r--)
                for(int i=counts[r];i<game.Flowers(r);i++)
                {
                    var sequence=new Random(unchecked(game.GardenSeed+151381*r+73859*i));
                    int seed=sequence.Next()^sequence.Next();
                    var rng=new Random(seed);
                    int height=Plant.HeightFor(r,rng);
                    int root=ChooseRoot(r,height,rng);
                    plants.Add(new Plant(seed,r,i,root,height,reset || !move ? now-1200:now));
                }
            plants.Sort((a,b)=>a.Rank!=b.Rank?b.Rank-a.Rank:a.Index-b.Index);
            bool changed=plants.Count!=previousCount;
            plantTop=H-48;
            foreach(var plant in plants) plantTop=Math.Min(plantTop,H-plant.Height-6);
            if(move)
            {
                if(changed) plantsUntil=now+850;
                var rng=new Random(unchecked(game.GardenSeed+game.Moves*22111));
                shoots.Add(new Shoot{Start=now,X=rng.Next(25,W-25),Height=rng.Next(32,65)});
                growUntil=now+940;
            }
            else {shoots.Clear();plantsUntil=growUntil=-1;}
            gardenDirty|=reset || !move;
        }
        void PaintPlants(Graphics c,long now,long age,bool win)
        {
            c.DrawImage(rootlets,new RectangleF(0,H-rootlets.Height/gardenScale,W,rootlets.Height/gardenScale));
            foreach(Plant p in plants)
            {
                float life=plantsUntil<0?1:Unit((now-p.Born)/850f);
                if(game.Active && !win && life<1) continue;
                float amount=win?Smooth((age-p.ColorAt)/620f):0;
                if(life<1 || amount<1) p.Grow(c,life,amount);
                else p.DrawFlower(c,gardenScale);
            }
        }
        void PaintShoots(Graphics c,long now)
        {
            for(int i=shoots.Count-1;i>=0;i--)
            {
                var shoot=shoots[i];float t=Unit((now-shoot.Start)/680f);
                if(t>=1){shoots.RemoveAt(i);continue;}
                float h=shoot.Height*Smooth(t*2.2f);
                if(h<1) continue;
                Color ink=Alpha((int)(235*(1-Smooth((t-.56f)/.44f))),Art.C(0x96C281));
                using(var pen=new Pen(ink,1.7f))
                    c.DrawBezier(pen,shoot.X,H,shoot.X-6,H-h*.4f,shoot.X+4,H-h*.7f,shoot.X,H-h);
                float spread=Smooth(t*2)*11;
                using(var pen=new Pen(ink,1.15f){EndCap=LineCap.Round})
                    c.DrawBezier(pen,shoot.X,H-h*.62f,shoot.X-3,H-h*.78f,shoot.X-spread,H-h*.77f,shoot.X-spread,H-h);
            }
        }
        // Sample actual silhouettes once, then animate the fragments independently.
        void CollectPowder()
        {
            powder=new List<Speck>();
            var rng=new Random(game.GardenSeed);
            int w=garden.Width,h=garden.Height;
            var pixels=new int[w*h];
            CopyPixels(garden,pixels,ImageLockMode.ReadOnly);
            for(int y=150;y<H;y+=3)
                for(int x=0;x<W;x+=3)
                {
                    int sy=Math.Min(h-1,(int)((y+rng.Next(3))*gardenScale));
                    int sx=Math.Min(w-1,(int)((x+rng.Next(3))*gardenScale));
                    int i=sy*w+sx;
                    int a=(int)((uint)pixels[i]>>24);
                    if(a<55 || rng.Next(4)==0) continue;
                    int v=((pixels[i]>>8)&255)*255/a;
                    powder.Add(new Speck{X=x,Y=y,Shade=Math.Max(0,Math.Min(5,(v-150)/12)),
                        Drift=rng.Next(-110,165),Fall=rng.Next(-60,125),Scale=rng.Next(8,31)*.1f,
                        Delay=rng.Next(0,460)+(y-150)*1.34f});
                }
        }
        void Disperse(Graphics canvas,long age)
        {
            if(age>=3490){canvas.Clear(Color.Transparent);return;}
            if(powder==null) CollectPowder();
            canvas.Clear(Color.Transparent);
            var pens=new SolidBrush[36];
            for(int j=0;j<pens.Length;j++)
            {
                int green=136+j%6*12;
                pens[j]=new SolidBrush(Color.FromArgb(234-39*(j/6),green-39,green,green-56));
            }
            canvas.SmoothingMode=SmoothingMode.None;
            foreach(var p in powder)
            {
                float t=Unit((age-530-p.Delay)/1780f);
                if(t>=1) continue;
                float x=p.X+t*(p.Drift+26*(float)Math.Sin(t*8+p.Y*.075f))+t*t*60;
                float y=p.Y+(p.Fall-107)*t+180*t*t;
                float d=(1-t*.82f)*(p.Scale+1.3f*(1-t));
                canvas.FillRectangle(pens[p.Shade+Math.Min(5,(int)(6*t))*6],x,y,Math.Max(1,d),Math.Max(1,d));
            }
            foreach(var p in pens) p.Dispose();
        }
        void RefreshGlass(long now,bool board)
        {
            var area=new Rectangle(0,0,frost.Width,frost.Height);
            if(smallBackdrop==null)
            {
                smallBackdrop=Sheet(frost.Width,frost.Height);
                using(var bg=Graphics.FromImage(smallBackdrop))
                {
                    bg.Clear(Ivory);
                    bg.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    bg.DrawImage(backdrop,area);
                }
            }
            using(var f=Graphics.FromImage(frost))
            {
                f.DrawImageUnscaled(smallBackdrop,0,0);
                f.InterpolationMode=board?InterpolationMode.HighQualityBilinear:InterpolationMode.Bilinear;
                if(board) f.DrawImage(garden,area);
                else f.DrawImage(garden,new Rectangle(PanelLeft/4,0,PanelWidth,PanelHeight),
                    PanelLeft*gardenScale,0,garden.Width-PanelLeft*gardenScale,garden.Height,GraphicsUnit.Pixel);
            }
            if(board)
            {
                using(var c=Graphics.FromImage(clearPlants))
                using(var a=new ImageAttributes())
                {
                    var matrix=new ColorMatrix();matrix.Matrix33=.42f;
                    a.SetColorMatrix(matrix);
                    c.CompositingMode=CompositingMode.SourceCopy;
                    var region=new Rectangle(0,0,clearPlants.Width,clearPlants.Height);
                    c.DrawImage(garden,region,0,0,region.Width,region.Height,GraphicsUnit.Pixel,a);
                }
            }
            UpdateGlass(board);
            BlurPanel();
            panelFrame=now;
        }
        void Background()
        {
            var saved=g.Save();
            g.ResetTransform();
            g.DrawImageUnscaled(backdrop,0,0);
            g.DrawImageUnscaled(garden,0,0);
            g.DrawImageUnscaled(panel,garden.Width-panel.Width,0);
            g.Restore(saved);
        }
        void FlatBoard(long now,long age)
        {
            if(!cachedField)
            {
                if(playfield==null) playfield=Sheet(ClientSize.Width,ClientSize.Height);
                var screen=g;
                using(var c=Graphics.FromImage(playfield))
                {
                    g=c;Quality(g);g.ScaleTransform(ScaleFactor,ScaleFactor);
                    Background();
                    GridSurface();
                    g.DrawImage(desk,new RectangleF(0,0,W,H));
                }
                g=screen;cachedField=true;
            }
            var saved=g.Save();
            g.ResetTransform();
            g.DrawImageUnscaled(playfield,0,0);
            g.Restore(saved);
            BirdBackground(true);
            if(!game.Reached && gardenFrame<plantsUntil) PaintGrowing(now);
            PaintShoots(g,now);
            if(game.Echoing) DrawEchoGrid();
            saved=g.Save();
            g.SetClip(new Rectangle(66,70,492,492),CombineMode.Intersect);
            DrawBoard(now-moved,age);
            g.Restore(saved);
        }
        void PaintGrowing(long now)
        {
            // New roots alone move over the cached scene. Keep the rim opaque.
            var state=g.Save();
            using(var outer=Round(49,53,526,526,25)) g.SetClip(outer,CombineMode.Exclude);
            foreach(var p in plants)
                if(p.Born+850>gardenFrame) p.Grow(g,Unit((now-p.Born)/850f),0);
            g.Restore(state);
            if(plantTop>562) return;
            state=g.Save();
            g.SetClip(new Rectangle(66,70,492,492),CombineMode.Intersect);
            foreach(var p in plants)
                if(p.Born+850>gardenFrame) p.GrowBehindGlass(g,Unit((now-p.Born)/850f));
            g.Restore(state);
        }
        void PaintGarden(long now,long age)
        {
            if(game!=planted) SyncGarden(false);
            if(gardenScale!=ScaleFactor)
            {
                ReleaseGardenLayers();PlantRoots();gardenDirty=true;
            }
            bool win=game.State==Result.Won,loss=game.State==Result.Lost;
            bool flat=game.Active && TiltAt(now)==PointF.Empty;
            // Keep the playfield for the final slide. Start the reveal only
            // once the merge has settled, without rebuilding the entire pane.
            if(!game.Active && !review && age<360 && cachedField && !gardenDirty && TiltAt(now)==PointF.Empty)
            {
                FlatBoard(now,age);
                return;
            }
            bool finishedGrowth=gardenFrame<plantsUntil && now>=plantsUntil;
            long flowerStart=game.Reached?bloomAt:ended;
            bool flowering=game.Reached || win;
            bool ending=(flowering && gardenFrame-flowerStart<2760 &&
                (!game.Active || now-gardenFrame>=48 || now-flowerStart>=2760)) || (loss && gardenFrame-ended<3490);
            if(gardenDirty || glassView==null || finishedGrowth || ending)
            {
                bool board=game.Active || review || glassView==null || (gardenDirty && age<1075 && lastFrame==null);
                using(var canvas=Graphics.FromImage(garden))
                {
                    Quality(canvas);
                    canvas.ScaleTransform(gardenScale,gardenScale);
                    if(!loss || age<530 || powder==null)
                    {
                        canvas.Clear(Color.Transparent);
                        PaintPlants(canvas,now,now-flowerStart,flowering);
                        if(!game.Active) PaintShoots(canvas,now);
                    }
                    if(loss && age>=530) Disperse(canvas,age);
                }
                // The score panel is heavily blurred. Refresh its low-frequency
                // detail less often, always including the very last frame.
                if(board || gardenDirty || (age>=850 && now-panelFrame>=48) || (win && age>=2760) || (loss && age>=3490))
                    RefreshGlass(now,board);
                gardenFrame=now;gardenDirty=false;cachedField=false;
            }
            PrepareBirds(now);
            if(flat) FlatBoard(now,age);
            else
            {
                Background();
                BirdBackground(false);
                if(game.Active)
                {
                    PaintShoots(g,now);
                    if(!game.Reached && gardenFrame<plantsUntil) PaintGrowing(now);
                }
                PerspectiveBoard(now,age);
            }
        }
    }
}
