using System;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using Heguang;

class Views : Window
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".csv");
    static readonly History store=new History(path,()=>DateTime.UtcNow);
    public Views():base(store) {ClientSize=new Size(984,632);}
    void Set(string field,object value){typeof(Window).GetField(field,Flags).SetValue(this,value);}
    T Get<T>(string field){return (T)typeof(Window).GetField(field,Flags).GetValue(this);}
    Game Current {get{return Get<Game>("game");} set{Set("game",value);}}
    void Snap(string name)
    {
        using(var bitmap=new Bitmap(ClientSize.Width,ClientSize.Height))
        using(var graphics=Graphics.FromImage(bitmap))
        {
            OnPaint(new PaintEventArgs(graphics,ClientRectangle));
            if(name!="") bitmap.Save("build/"+name+".png",ImageFormat.Png);
        }
    }
    void Key(Keys k){var msg=new Message();ProcessCmdKey(ref msg,k);}
    void ClickAt(int x,int y)
    {
        Snap("");
        MouseEventArgs m=new MouseEventArgs(MouseButtons.Left,1,x,y,0);
        OnMouseDown(m);OnMouseUp(m);
    }
    static void Wait(int ms)
    {
        var w=System.Diagnostics.Stopwatch.StartNew();
        do {Application.DoEvents();Thread.Sleep(10);} while(w.ElapsedMilliseconds<ms);
    }
    void Test()
    {
        var h=Handle;
        int ticks=0;
        var refresh=Get<System.Windows.Forms.Timer>("refresh");
        refresh.Tick+=delegate{ticks++;};
        Wait(450);Snap("start");
        Core.Check(!Current.Current.Estimate.HasValue && !Current.Practice,"no live forecast at launch");
        Core.Check(Current.Active && !Current.Practice && !Current.Started && Current.Moves==0,"default window ready");
        ClickAt(680,551);Snap("empty");Key(Keys.Escape);
        Current=Core.Make(Core.B(2,4,8,16));
        Key(Keys.Up);
        Core.Check(!Current.Started && Current.Moves==0,"invalid keyboard move");
        ClickAt(888,450);Wait(450);Core.Check(refresh.Enabled && ticks>10,"window timer active after asynchronous hint");
        Core.Check(Get<int>("hint")==3 && Current.Moves==0 && !Current.Started,"opening suggestion without auto move");
        Key(Keys.D);Key(Keys.S);Wait(400);
        Core.Check(Current.Moves==1 && Get<int>("hint")>=0,"automatic next suggestion");
        ClickAt(888,450);Wait(200);
        Core.Check(Get<int>("hint")==-1 && Current.Practice && !Current.Teaching && !Current.UndoEnabled,"teaching off");
        ClickAt(888,450);Key(Keys.Left);Key(Keys.Up);ClickAt(888,450);Wait(300);
        Core.Check(Get<int>("hint")==-1,"late results discarded");
        ClickAt(839,556);Snap("confirm");Key(Keys.Enter);
        Core.Check(!Current.Started && !Current.Teaching && !Current.Practice && !Current.UndoEnabled && store.Read().Count==0,"abandon and reset");
        ClickAt(888,382);ClickAt(888,450);
        var before=Current.Tiles;
        Key(Keys.Left);if(Current.Moves==0)Key(Keys.Right);
        Key(Keys.Control|Keys.Z);Wait(500);
        Core.Check(before==Current.Tiles && Current.Moves==0 && Current.Started && Current.Teaching && Get<int>("hint")>=0,"combined undo and hint");
        Current=Core.Make(Core.B(2,4,8,16,32,64,128,256,512,1024,2,4,8,16,32,0));
        Set("moved",-10000L);
        ClickAt(888,450);Wait(400);Snap("practice");
        for(int d=0;d<4;d++)
        {
            typeof(Window).GetMethod("SetTilt",Flags).Invoke(this,new object[]{d});
            Set("tiltStart",-1000L);Snap("hint"+d);
            PointF tilt=Get<PointF>("targetTilt");
            PointF far=new PointF(312+tilt.X*258,316+tilt.Y*258);
            PointF near=new PointF(312-tilt.X*258,316-tilt.Y*258);
            var projected=Window.BoardPoint(far,tilt,false);
            var returned=Window.BoardPoint(projected,tilt,true);
            Func<PointF,float> distance=p=>Math.Abs(p.X-312)+Math.Abs(p.Y-316);
            Core.Check(distance(projected)<distance(Window.BoardPoint(near,tilt,false)) &&
                Math.Abs(returned.X-far.X)<.01 && Math.Abs(returned.Y-far.Y)<.01,"tilt and inverse projection "+d);
        }
        ClickAt(888,450);
        Core.Check(Get<PointF>("targetTilt")==PointF.Empty && Current.Practice,"hint off returns to level in practice");
        Key(Keys.R);
        if(Get<bool>("confirm"))Key(Keys.Enter);
        Current=Core.Make(Core.NearWin);ClickAt(888,450);ClickAt(888,450);Key(Keys.Left);
        Core.Check(Current.State==Result.Won && Current.Practice && store.Read().Count==0,"no teaching record on victory");
        Key(Keys.Enter);
        Current=Core.Make(Core.NearLoss);ClickAt(888,382);Key(Keys.Left);
        Core.Check(Current.State==Result.Lost && Current.Practice && store.Read().Count==0,"no undo record on defeat");
        Key(Keys.Enter);
        Current=Core.Make(Core.NearWin);Key(Keys.Left);Wait(900);Snap("win");
        Core.Check(Current.State==Result.Won && store.Read().Count==1,"win stored");
        Core.Check(!store.Read()[0].Turns[0].Estimate.HasValue,"no automatic analysis at settlement");
        ClickAt(812,449);Wait(160);Snap("single-review");
        Core.Check(Get<Entry>("replay")!=null && Get<int>("matches")==1,"direct win review and AI match");
        Core.Check(store.Read()[0].Turns[0].Estimate.HasValue,"direct review cached");
        Key(Keys.Escape);ClickAt(705,449);Snap("review");Key(Keys.Down);
        Core.Check(Current.State==Result.Won && store.Read().Count==1,"review cannot save twice");
        Key(Keys.Enter);Current=Core.Make(Core.NearLoss);Key(Keys.Left);Wait(900);Snap("loss");
        Core.Check(Current.State==Result.Lost && store.Read().Count==2,"defeat stored");
        Key(Keys.Enter);
        Core.Check(!Current.Started && !Current.Practice && !Current.Undo() && Current.Moves==0 && Current.Elapsed==0 && Get<int>("hint")==-1,"clean modes after win and defeat");
        Key(Keys.W);if(!Current.Started) Key(Keys.S);
        ClickAt(680,551);Snap("history");
        Core.Check(!store.Read()[0].Turns[0].Estimate.HasValue,"history list leaves analysis pending");
        ClickAt(862,257);
        for(int i=0;i<100 && Get<int[]>("odds")==null;i++) Wait(30);
        Core.Check(Get<Entry>("replay")!=null && Get<int[]>("odds")!=null && Get<int[]>("odds")[1]==0,"history loss review");
        Key(Keys.Escape);
        var elapsed=Current.Elapsed;Wait(260);
        Core.Check(Get<bool>("showingHistory") && Current.Elapsed>=elapsed+200,"clock runs while viewing history");
        ClickAt(230,175);Snap("ranking");
        Key(Keys.Escape);Core.Check(!Get<bool>("showingHistory"),"back to game");
        Key(Keys.R);Wait(150);Key(Keys.Escape);
        Core.Check(Current.Started && Current.Elapsed>=elapsed+350,"cancel restart keeps clock running");
        Current=Core.Make(Core.B(2,0,0,0,4,0,0,0,8,0,0,0,16));
        ClickAt(888,450);Wait(400);
        Core.Check(Get<int>("hint")==2,"only right is legal");
        Key(Keys.Right);Wait(400);
        int dir=Get<int>("hint"),score;
        Core.Check(dir>=0 && Board.Slide(Current.Tiles,(Dir)dir,out score)!=Current.Tiles,"new hint matches board");
        int alt=-1;
        for(int i=0;i<4;i++) if(i!=dir && Board.Slide(Current.Tiles,(Dir)i,out score)!=Current.Tiles) {alt=i;break;}
        if(alt>=0)
        {
            Key(new[]{Keys.Left,Keys.Up,Keys.Right,Keys.Down}[alt]);Wait(350);
            int changed=Get<int>("hint");
            Core.Check(changed>=0 && Current.Moves==2 && Board.Slide(Current.Tiles,(Dir)changed,out score)!=Current.Tiles,"different user direction");
        }
        Key(Keys.R);Key(Keys.Enter);
        Core.Check(Get<int>("hint")==-1 && !Current.Started && !Current.Practice,"no cross-game hint");
        Current=Core.Make(Core.B(2,2,2,2));
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,255,370,0));
        OnMouseMove(new MouseEventArgs(MouseButtons.Left,1,232,370,0));
        Core.Check(Current.Moves==1,"swipe recognized before release");
        OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,50,370,0));
        Core.Check(Current.Moves==1 && Current.Points==8,"drag on board");
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,255,370,0));
        OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,259,372,0));
        Core.Check(Current.Moves==1,"short gesture ignored");
        ClickAt(888,450);
        Core.Check(Current.Practice && Current.Points==0 && Current.Moves==1,"mid-game points cleared");
        ClickAt(888,450);Key(Keys.R);Key(Keys.Enter);
        long simulated=0;
        Current=new Game(new Core.First(),()=>simulated,Core.B(2,2));
        simulated+=10000;Key(Keys.Up);
        Core.Check(Current.Elapsed==0 && Current.Moves==0,"10 seconds before first effective move");
        Key(Keys.Left);ClickAt(680,551);simulated+=10000;Key(Keys.Escape);
        Core.Check(Current.Elapsed==10000 && Current.Moves==1,"10 seconds in history");
        Key(Keys.R);Key(Keys.Enter);
        Key(Keys.Up);if(!Current.Started) Key(Keys.Down);
        var startTime=Current.Elapsed;
        WindowState=FormWindowState.Minimized;Wait(200);
        WindowState=FormWindowState.Normal;
        Core.Check(Current.Elapsed>=startTime+160,"timer includes minimized interval");
        var expired=DateTime.UtcNow.AddDays(-30);
        File.AppendAllLines(path,new[]{new Entry{Utc=expired,Won=true,Moves=920,Points=20000,Elapsed=30000}.ToString()});
        Set("nextCheck",0L);
        for(int i=0;i<60 && Get<long>("nextCheck")==0;i++)Wait(25);
        Core.Check(File.ReadAllLines(path).Length==2,"live history cleanup");
        Key(Keys.R);Key(Keys.Enter);
        Current=Core.Make(Core.B(2,4,8,16));
        ClickAt(880,382);
        Key(Keys.Down);
        long now=Get<System.Diagnostics.Stopwatch>("watch").ElapsedMilliseconds;
        Set("moved",now-65); Snap("slide");
        Key(Keys.Right);Key(Keys.Up);Key(Keys.Left);Key(Keys.Down);
        int fast=Current.Moves;ulong target=Current.Tiles;
        Wait(300);Snap("settled");
        Core.Check(fast>=4 && Current.Moves==fast && Current.Tiles==target,"rapid moves settle without extra steps");
        ClickAt(754,380);
        Core.Check(Current.Moves==fast-1,"undo button after rapid input");
    }
    void ReviewTests()
    {
        Game sample=new Game(new Random(35),()=>0L,0);
        var rng=new Random(17);
        while(sample.Active) sample.Move((Dir)rng.Next(4));
        Core.Check(sample.Moves>15 && sample.Replay.Count==sample.Moves,"valid moves each have a pre-move board");
        store.Append(sample);
        ClickAt(680,551);ClickAt(866,258);
        if(Get<int[]>("odds")==null) Snap("analyzing");
        for(int i=0;i<900 && Get<int[]>("odds")==null;i++) Wait(50);
        var entry=Get<Entry>("replay");
        var values=Get<int[]>("odds");
        Core.Check(entry!=null && values!=null && values.Length==sample.Moves+1 && values[entry.Moves]==0,"all moves computed including terminal outcome");
        var turns=store.Read()[0].Turns;
        int same=0,drop=-1;
        for(int i=0;i<turns.Length;i++)
        {
            if(turns[i].Board!=sample.Replay[i].Board || turns[i].Played!=sample.Replay[i].Played ||
                turns[i].Estimate.Value.Percent!=values[i]) throw new Exception("replay order or cache mismatch");
            if((int)turns[i].Played==turns[i].Estimate.Value.Ai) same++;
            if(values[i]-values[i+1]>=15 && drop<0) drop=i;
        }
        Core.Check(same==Get<int>("matches"),"match rate uses whole game");
        Snap("replay");
        Key(Keys.Right);Core.Check(Get<int>("selected")>0,"next move");
        Key(Keys.Left);ClickAt(896,230);
        Core.Check(Get<int>("selected")>=sample.Moves-3,"chart jump");
        if(drop>=0)
        {
            // A chart jump can page the list to a later group of drops.
            for(int i=0;i<sample.Moves && Get<int>("dropStart")>0;i++) ClickAt(790,385);
            ClickAt(651,426);
            Core.Check(Get<int>("selected")==drop,"drop row selects position before move");
            ClickAt(488,330);
            ClickAt((int)Math.Round(486+(drop+1)*414.0/entry.Moves),(int)Math.Round(209+(100-values[drop+1])*1.28));
            Core.Check(Get<int>("selected")==drop,"drop marker selects same move");
        }
        Key(Keys.Escape);ClickAt(860,258);
        Core.Check(Get<int[]>("odds")!=null,"cached history reopens instantly");
        Key(Keys.Escape);Key(Keys.Escape);
    }
    [STAThread]
    public static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        AppDomain.CurrentDomain.UnhandledException+=delegate(object o,UnhandledExceptionEventArgs e)
        {
            var failure=(Exception)e.ExceptionObject;
            Console.Error.WriteLine(failure.GetType().Name);
            Console.Error.WriteLine(failure.Message);
            Console.Error.WriteLine(failure.StackTrace);
        };
        Application.EnableVisualStyles();
        try
        {
            using(var w=new Views()) w.Test();
            using(var w=new Views())
            {
                w.ClickAt(680,551);
                Core.Check(store.Read().Count==2 && !w.Current.Started,"reopened window persisted results only");
                w.Key(Keys.Escape);w.ReviewTests();
            }
        }
        catch(Exception failure)
        {
            Console.Error.WriteLine(failure.Message+" "+failure.StackTrace);
            Environment.ExitCode=1;
        }
        finally {if(File.Exists(path)) File.Delete(path);}
    }
}
