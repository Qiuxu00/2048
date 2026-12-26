using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
using System.Linq;
using Heguang;

class GardenViews:Window
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    readonly Stopwatch time;
    readonly Game sample;
    public GardenViews():base(new History(System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".csv"),()=>DateTime.UtcNow))
    {
        ClientSize=new Size(984,632);
        time=(Stopwatch)typeof(Window).GetField("watch",Flags).GetValue(this);
        sample=Core.Make(Core.B(2,4,8,16,32,64,128,256,512,1024,0,2,0,4,0,0));
        typeof(Game).GetField("GardenSeed").SetValue(sample,74123);
        Set("game",sample);
        var counts=new[]{0,900,512,256,128,64,32,16,8,4,2,0};
        Array.Copy(counts,sample.Generated,12);
    }
    void Set(string name,object value){typeof(Window).GetField(name,Flags).SetValue(this,value);}
    void InvokePrivate(string name,object param){typeof(Window).GetMethod(name,Flags).Invoke(this,new[]{param});}
    void Render(string name,int count)
    {
        using(var b=new Bitmap(ClientSize.Width,ClientSize.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        using(var c=Graphics.FromImage(b))
        {
            var sw=Stopwatch.StartNew();
            for(int i=0;i<count;i++)
            {
                c.ResetTransform();
                Set("gardenDirty",name!="still");
                OnPaint(new PaintEventArgs(c,ClientRectangle));
            }
            Console.WriteLine(name+"  "+(sw.Elapsed.TotalMilliseconds/count).ToString("0.0")+" ms");
            b.Save("build/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    void End(Result result,long age)
    {
        typeof(Game).GetProperty("State").SetValue(sample,result,null);
        Set("ended",time.ElapsedMilliseconds-age);
    }
    void CheckPlants(string stage)
    {
        var layer=(Bitmap)typeof(Window).GetField("garden",Flags).GetValue(this);
        int visible=0,colors=0;
        for(int y=0;y<layer.Height;y+=3)
        for(int x=0;x<layer.Width;x+=3)
        {
            Color c=layer.GetPixel(x,y);
            if(c.A<50) continue;
            visible++;
            if(c.R>c.G+3 || c.B>c.G+3) colors++;
        }
        if(stage=="lost" ? visible!=0 : stage=="flowers" ? colors<500 :
           visible==0 || colors>0 || visible>layer.Width*layer.Height/90)
            throw new Exception(stage+" garden: "+visible+" visible samples, "+colors+" non-green");
        Console.WriteLine("PASS "+stage+" garden: "+visible+" visible samples, "+colors+" non-green");
    }
    void Palette()
    {
        ulong saved=sample.Tiles;
        var counts=(int[])sample.Generated.Clone();
        typeof(Game).GetProperty("Tiles").SetValue(sample,Core.B(0,0,0,2,0,0,2,4,0,0,0,8,2,4,16,2),null);
        Array.Copy(new[]{0,16,8,3,1,0,0,0,0,0,0,0},sample.Generated,12);
        typeof(Game).GetProperty("Moves").SetValue(sample,16,null);
        typeof(Game).GetProperty("Points").SetValue(sample,64,null);
        typeof(Game).GetProperty("Started").SetValue(sample,true,null);
        typeof(Game).GetField("start",Flags).SetValue(sample,-12700L);
        Render("palette",1);
        CheckPlants("palette");
        var images=(Bitmap[])typeof(Window).GetField("tiles",Flags).GetValue(this);
        for(int n=1;n<=11;n++)
        {
            var tile=images[n];
            Color c=tile.GetPixel(tile.Width/2,tile.Height/5);
            if(c.A<90 || c.A>=(n<3?129:n<7?153:166) || c.R<c.G || c.G<c.B ||
               tile.GetPixel(10,10).A>0 || tile.GetPixel(32,16)!=c || tile.GetPixel(78,112)!=c)
                throw new Exception("unexpected flat tint or opacity at "+(1<<n));
        }
        Console.WriteLine("PASS 11 flat translucent tiles without highlights");
        typeof(Game).GetProperty("Tiles").SetValue(sample,saved,null);
        Array.Copy(counts,sample.Generated,12);
        InvokePrivate("SyncGarden",false);
    }
    void CheckLayers()
    {
        var layer=(Bitmap)typeof(Window).GetField("garden",Flags).GetValue(this);
        if(layer.Size!=ClientSize || typeof(Window).GetField("powder",Flags).GetValue(this)!=null)
            throw new Exception("expected native plant layer with no particles");
        Console.WriteLine("PASS native plant layer at 150% without particles");
        var panel=(Bitmap)typeof(Window).GetField("panel",Flags).GetValue(this);
        if(panel.GetPixel(panel.Width/2,panel.Height/2).A!=214 || panel.GetPixel(0,0).A!=0)
            throw new Exception("score panel opacity");
        var pixels=new int[64];
        var blurred=new int[64];
        for(int i=0;i<64;i++) pixels[i]=i%2==0?0x279577:0x752B11;
        typeof(Window).GetMethod("BlurPass",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{pixels,blurred,1,64,64,1});
        if(blurred[32]==pixels[32] || blurred[32]+blurred[33]!=pixels[32]+pixels[33])
            throw new Exception("blur added a tint or failed to mix the scene");
        Console.WriteLine("PASS untinted score blur with 214/255 opacity");
    }
    int[] Tips()
    {
        var plants=(System.Collections.IEnumerable)typeof(Window).GetField("plants",Flags).GetValue(this);
        return plants.Cast<object>().Select(p=>(int)p.GetType().GetProperty("TipX").GetValue(p,null)).ToArray();
    }
    void Layouts()
    {
        ClientSize=new Size(984,632);
        var layouts=new System.Collections.Generic.HashSet<string>();
        int min=984,max=0;
        for(int i=0;i<32;i++)
        {
            var fresh=Core.Make(Core.NearWin);
            fresh.ToggleUndo();
            Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,0},fresh.Generated,12);
            Set("game",fresh);
            InvokePrivate("SyncGarden",false);
            var prior=Tips();
            InvokePrivate("MoveBoard",Dir.Left);
            var tips=Tips();
            if(tips.Length!=92 || !prior.SequenceEqual(tips.Skip(1)) || !layouts.Add(String.Join(",",tips)))
                throw new Exception("duplicate or unstable layout");
            InvokePrivate("SyncGarden",false);
            if(!tips.SequenceEqual(Tips())) throw new Exception("layout changed on refresh");
            if(tips[0]<min || tips[0]>max)
            {
                // Advance the final plant's growth clock with the bloom clock.
                long start=time.ElapsedMilliseconds-3650;
                Set("ended",start);
                Set("moved",start);
                var plants=(System.Collections.IEnumerable)typeof(Window).GetField("plants",Flags).GetValue(this);
                object main=plants.Cast<object>().First();
                main.GetType().GetField("Born").SetValue(main,start);
                if(tips[0]<min) {min=tips[0];Render("layout-1",1);}
                if(tips[0]>max) {max=tips[0];Render("layout-2",1);}
                var layer=(Bitmap)typeof(Window).GetField("garden",Flags).GetValue(this);
                int h=(int)main.GetType().GetField("Height").GetValue(main);
                if(layer.GetPixel(tips[0],632-h+56).A<150) throw new Exception("missing main bloom");
            }
        }
        Console.WriteLine("PASS 32 distinct layouts, stable within a game; main flower range "+min+"-"+max);
    }
    void EndEffects()
    {
        var height=typeof(Window).Assembly.GetType("Heguang.Plant").GetMethod("HeightFor");
        var rng=new Random(1409);
        int previousMin=0,previousMax=0;
        for(int rank=1;rank<=11;rank++)
        {
            var samples=Enumerable.Range(0,800).Select(i=>(int)height.Invoke(null,new object[]{rank,rng})).ToArray();
            if(samples.Distinct().Count()<20 || samples.Min()<=previousMin || samples.Max()<=previousMax ||
               samples.Max()>474 || (rank>1 && samples.Min()>=previousMax))
                throw new Exception("unexpected height range at "+(1<<rank));
            previousMin=samples.Min();previousMax=samples.Max();
        }
        Console.WriteLine("PASS 11 variable height ranges with 10 adjacent overlaps and 75% ceiling");
        var draw=typeof(Window).GetMethod("DrawEndFrame",Flags);
        using(var layer=new Bitmap(984,632))
        using(var c=Graphics.FromImage(layer))
        {
            Set("g",c);
            Func<int,bool,Color> rim=(age,won)=>{
                c.Clear(Color.Transparent);
                draw.Invoke(this,new object[]{(long)age,won});
                return layer.GetPixel(55,312);
            };
            var solid=rim(0,true);
            var mid=rim(950,true);
            var done=rim(1800,true);
            if(solid.A!=255 || mid.A>=solid.A || done.A>=mid.A || done.A<80 ||
               solid.R>=mid.R || mid.R>=done.R || layer.GetPixel(312,316).A!=0)
                throw new Exception("unexpected win rim fade");
            Console.WriteLine("PASS win rim brightens continuously and remains translucent");
            rim(1250,false);
            int fallen=0;
            for(int y=110;y<590;y+=3) for(int x=0;x<620;x+=3)
                if(layer.GetPixel(x,y).A>15) fallen++;
            if(fallen<80) throw new Exception("missing falling fragments");
            rim(2200,false);
            for(int y=0;y<632;y+=3) for(int x=0;x<984;x+=3)
                if(layer.GetPixel(x,y).A!=0) throw new Exception("lingering frame after loss");
            Console.WriteLine("PASS loss fragments fall below the rim and leave the window");
        }
    }
    void Run()
    {
        using(var alpha=new Bitmap(130,130))
        using(var canvas=Graphics.FromImage(alpha))
        {
            var draw=typeof(Window).Assembly.GetType("Heguang.Numerals").GetMethod("Draw");
            canvas.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(int i=1;i<=11;i++)
            {
                canvas.Clear(Color.Transparent);
                draw.Invoke(null,new object[]{canvas,(1<<i).ToString(),65f,65f,90f,i<7?42f:36f,Color.Black});
                int l=130,r=-1,t=130,b=-1;
                for(int y=0;y<130;y++) for(int x=0;x<130;x++)
                {
                    if(alpha.GetPixel(x,y).A<110) continue;
                    l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                }
                if(l>=r || Math.Abs(l+r-130)>2 || Math.Abs(t+b-130)>2)
                    throw new Exception("numeral misaligned "+(1<<i));
            }
            Console.WriteLine("PASS visible ink centered for 11 tile values");
        }
        Palette();
        typeof(Game).GetProperty("Moves").SetValue(sample,968,null);
        typeof(Game).GetProperty("Points").SetValue(sample,18394,null);
        typeof(Game).GetProperty("Started").SetValue(sample,true,null);
        typeof(Game).GetField("start",Flags).SetValue(sample,-894271L);
        Render("load",1);Render("field",20);Render("still",16);CheckPlants("field");
        var rim=(Bitmap)typeof(Window).GetField("desk",Flags).GetValue(this);
        if(rim.GetPixel(55,312).A!=255 || rim.GetPixel(312,562+9).A!=255 || rim.GetPixel(312,316).A!=0)
            throw new Exception("unexpected frame transparency");
        Console.WriteLine("PASS opaque frame and open center");
        ulong initial=sample.Tiles;
        typeof(Game).GetProperty("Tiles").SetValue(sample,Core.B(2,4,8,16,32,64,128,256,512,1024,2048,2,0,4,0,0),null);
        Render("type-check",1);
        typeof(Game).GetProperty("Tiles").SetValue(sample,initial,null);
        InvokePrivate("SetTilt",2);Set("tiltStart",-1000L);Render("tilted",16);
        InvokePrivate("SetTilt",-1);Set("tiltStart",-1000L);
        ClientSize=new Size(1230,790);Render("large",1);Render("zoom-field",5);
        ClientSize=new Size(1476,948);Render("native-field",1);CheckLayers();
        ClientSize=new Size(984,632);Render("normal",1);
        Array.Copy(new[]{0,3300,2000,800,400,200,100,50,25,12,6,0},sample.Generated,12);
        InvokePrivate("SyncGarden",false);Render("long",12);CheckPlants("long");
        Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,1},sample.Generated,12);
        InvokePrivate("SyncGarden",false);
        typeof(Game).GetProperty("Moves").SetValue(sample,969,null);
        typeof(Game).GetProperty("Points").SetValue(sample,20452,null);
        End(Result.Won,700);Render("lightening",1);
        End(Result.Won,1660);Render("in-bloom",1);
        End(Result.Won,3500);Render("flowers",3);CheckPlants("flowers");
        ClientSize=new Size(1230,790);Render("zoom",1);Render("zoom-end",4);
        ClientSize=new Size(984,632);Render("normal",1);
        sample.Generated[11]=0;InvokePrivate("SyncGarden",false);
        typeof(Game).GetProperty("Tiles").SetValue(sample,Core.Dead,null);
        End(Result.Lost,590);Render("cracking",1);
        End(Result.Lost,965);Render("shattering",1);
        End(Result.Lost,1210);Render("falling",1);
        End(Result.Lost,1420);Render("powder",6);CheckPlants("powder");
        if(typeof(Window).GetField("powder",Flags).GetValue(this)==null)
            throw new Exception("loss did not create particles");
        Console.WriteLine("PASS particle conversion on loss");
        End(Result.Lost,3600);Render("lost",1);CheckPlants("lost");
        EndEffects();
        Set("review",true);Render("loss-board",1);
        using(var inspect=new Bitmap("build/loss-board.png"))
            if(inspect.GetPixel(55,312).R!=185) throw new Exception("review lost its frame");
        Set("review",false);
        Console.WriteLine("PASS viewing the final board restores the intact frame");
        Stress();
        VictoryAnimation();
        Layouts();
    }
    void VictoryAnimation()
    {
        // Exercise a real final merge, with the dense garden of a late game.
        var win=Core.Make(Core.NearWin);
        typeof(Game).GetField("GardenSeed").SetValue(win,0);
        Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,0},win.Generated,12);
        win.ToggleUndo();
        Set("game",win);Set("moved",-10000L);
        ClientSize=new Size(1476,948);
        InvokePrivate("MoveBoard",Dir.Left);
        if(win.State!=Result.Won || win.Flowers(11)!=1) throw new Exception("missing victory");
        var plants=(System.Collections.IEnumerable)typeof(Window).GetField("plants",Flags).GetValue(this);
        using(var b=new Bitmap(984,632))
        using(var c=Graphics.FromImage(b))
        {
            c.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            c.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            // Each plant has a different starting time. Sample the first few
            // milliseconds relative to each one, independent of frame rate.
            foreach(var plant in plants)
            {
                var grow=plant.GetType().GetMethod("Grow");
                for(int ms=0;ms<=16;ms++)
                {
                    float t=ms/620f;
                    grow.Invoke(plant,new object[]{c,ms/850f,0f});
                    grow.Invoke(plant,new object[]{c,1f,t*t*(3-2*t)});
                }
            }
        }
        Console.WriteLine("PASS first 17 growth and bloom samples for all 11 plant types");
        using(var b=new Bitmap(ClientSize.Width,ClientSize.Height))
        using(var c=Graphics.FromImage(b))
        {
            for(int age=0;age<=3664;age+=16)
            {
                long start=time.ElapsedMilliseconds-age;
                Set("moved",start);Set("ended",start);
                c.ResetTransform();
                OnPaint(new PaintEventArgs(c,ClientRectangle));
            }
        }
        CheckPlants("flowers");
        Console.WriteLine("PASS 230 victory frames at 150% from final merge to full bloom");
    }
    void Stress()
    {
        var active=Core.Make(Core.B(2,0,4,0,0,2,8,0,4,4,0,0,2));
        Array.Copy(sample.Generated,active.Generated,12);
        Set("game",active);Set("ended",-10000L);
        active.ToggleUndo();active.ToggleTeaching();
        InvokePrivate("SyncGarden",false);
        var tick=Stopwatch.StartNew();
        int frames=0,moves=0;
        double drawMs=0,inputMs=0;
        using(var b=new Bitmap(984,632,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        using(var c=Graphics.FromImage(b))
        {
            for(int d=0;d<4;d++)
            {
                InvokePrivate("SetTilt",d);Set("tiltStart",-1000L);
                c.ResetTransform();OnPaint(new PaintEventArgs(c,ClientRectangle));
                PointF tilt=(PointF)typeof(Window).GetField("targetTilt",Flags).GetValue(this);
                PointF edge=Window.BoardPoint(new PointF(312-tilt.X*257,316-tilt.Y*257),tilt,false);
                OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,(int)edge.X,(int)edge.Y,0));
                OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,312,316,0));
                if(active.Moves!=d+1) throw new Exception("drag missed on tilted edge "+d);
            }
            Console.WriteLine("PASS drag on each of four projected edges");
            tick.Restart();
            while(tick.ElapsedMilliseconds<2200)
            {
                if(moves<16 && tick.ElapsedMilliseconds>=moves*110)
                {
                    int gain,d=moves%4;
                    for(int j=0;j<4 && Board.Slide(active.Tiles,(Dir)d,out gain)==active.Tiles;j++) d=(d+1)%4;
                    double input=tick.Elapsed.TotalMilliseconds;
                    var msg=new Message();ProcessCmdKey(ref msg,new[]{Keys.Left,Keys.Up,Keys.Right,Keys.Down}[d]);
                    inputMs+=tick.Elapsed.TotalMilliseconds-input;moves++;
                }
                Application.DoEvents();
                double started=tick.Elapsed.TotalMilliseconds;
                c.ResetTransform();OnPaint(new PaintEventArgs(c,ClientRectangle));
                drawMs+=tick.Elapsed.TotalMilliseconds-started;frames++;
            }
            if(moves!=16 || active.Moves!=20 || active.Current.Estimate.HasValue || !active.Teaching)
                throw new Exception("missing move or unexpected live forecast during stress test");
            Console.WriteLine("PASS "+moves+" rapid turns with hints; mean input "+(inputMs/moves).ToString("F2")+"ms; "+frames+" frames at mean "+(drawMs/frames).ToString("F2")+"ms");
        }
    }
    [STAThread]
    static int Main()
    {
        try{using(var w=new GardenViews())w.Run();return 0;}
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
