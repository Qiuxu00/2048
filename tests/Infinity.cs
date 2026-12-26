using System;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;

namespace Heguang
{
    public partial class Window
    {
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process,int flags);
        static void Memory(string phase)
        {
            long heap=GC.GetTotalMemory(true);
            using(var p=Process.GetCurrentProcess())
                Console.WriteLine("{0} private={1}KB managed={2}KB GDI={3}",phase,p.PrivateMemorySize64/1024,heap/1024,GetGuiResources(p.Handle,0));
        }
        static Game Infinite(ulong board)
        {
            var trial=Core.Make(board);trial.ToggleInfinity();return trial;
        }
        static void Pump(int time)
        {
            var t=Stopwatch.StartNew();
            do{Application.DoEvents();Thread.Sleep(1);}while(t.ElapsedMilliseconds<time);
        }
        static void Rules(string file)
        {
            DateTime now=DateTime.UtcNow;
            var h=new History(file,()=>now);
            var a=Infinite(Core.NearWin);
            Core.Check(!a.Move(Dir.Up) && !a.Started && a.Move(Dir.Left) && a.Active && a.Reached && a.Spawned>=0 && a.Generated[11]==1,"milestone continues");
            a.ToggleInfinity();
            var counts=(int[])a.Generated.Clone();
            Core.Check(a.Infinity && a.Move(Dir.Down) && counts.SequenceEqual(a.Generated) && a.Replay.Count==0 && h.Append(a).Count==0,"frozen garden and no trajectory");
            a=Infinite(Core.B(32768,32768,8,4));
            a.ToggleUndo();
            Core.Check(a.Move(Dir.Left) && a.MaxTile==65536 && a.Rank(1)==3 && a.Rank(2)==2 && a.Undo() && a.MaxTile==32768,"wide merge and undo");
            var win=Core.B(2,4,2,4,4,2,4,2,2,4,2,4,4,2,1024,1024);
            foreach(ulong board in new[]{Core.NearLoss,win,Core.B(2,4,2,4,4,2,4,2,2,4,2,4,4,2,2048,2048)})
            {
                a=Infinite(board);
                Core.Check(a.Move(Dir.Left) && a.State==(board==Core.NearLoss?Result.Lost:Result.Won),"dead end "+a.MaxTile);
                h.Append(a);h.Append(a);
            }
            Core.Check(h.Read().Count==3 && h.Read().Max(x=>x.MaxTile)==4096 && File.ReadAllLines(file).All(x=>x.Split(',').Length==3),"one minimal record per dead end");
            for(int i=0;i<3;i++)
            {
                a=Infinite(Core.NearLoss);
                if(i==0) a.ToggleUndo();
                if(i==1){a.ToggleTeaching();a.ToggleTeaching();}
                if(i==2) a.UseBot();
                a.Move(Dir.Left);
                Core.Check(a.Practice && h.Append(a).Count==3,"excluded "+i);
            }
            now=now.AddDays(30);
            Core.Check(h.Read().Count==0,"expiry");
            foreach(bool killer in new[]{true,false})
            {
                var only=Infinite(Core.B(2,4,8,16));
                Core.Check(Solver.Plan(only,killer,CancellationToken.None)()==3,"only legal move");
                a=Infinite(Core.B(2048,2048,8,4));
                Core.Check(a.Move((Dir)Solver.Plan(a,killer,CancellationToken.None)()),"post milestone plan");
            }
            a=Infinite(Core.NearLoss);
            Core.Check(a.Move((Dir)Solver.Plan(a,true,CancellationToken.None)()) && !a.Active,"killer forced death");
        }
        void WaitForFirst()
        {
            long until=watch.ElapsedMilliseconds+1000;
            while(game.Moves==0 && watch.ElapsedMilliseconds<until) Pump(1);
        }
        void ControlsTest()
        {
            records=Enumerable.Range(0,12).Select(i=>new Entry{MaxTile=i==11?4096:2048,Utc=DateTime.UtcNow.AddHours(-i)}).ToList();
            infinityPage=true;
            Core.Check(HistoryItems().First().MaxTile==4096 && HistoryItems().Count==12 && HistoryItems().All(x=>!x.HasReplay),"infinity order");
            infinityPage=false;
            Core.Check(HistoryItems().Count==0,"isolated classic records");
            Act("assistant");Act("history");
            WindowState=FormWindowState.Minimized;
            Act("back");Pump(350);
            Core.Check(!game.Started && bot==1,"minimize over history");
            WindowState=FormWindowState.Normal;
            WaitForFirst();
            Core.Check(game.Moves==1,"resume once");
            StartGame();
            Act("killer");
            Thread.Sleep(155); // Hold the UI past the first deadline.
            long ready=watch.ElapsedMilliseconds;
            WaitForFirst();
            Core.Check(game.Moves==1 && moved-ready<100 && SlideMs+SettleMs<=100,"late result dispatched without another delay");
            long first=moved;
            while(game.Moves==1 && watch.ElapsedMilliseconds-first<500) Pump(2);
            Console.WriteLine("After late move: {0}ms",moved-first);
            Core.Check(game.Moves==2 && moved-first>=100,"no burst after a late move");
            StartGame();
            foreach(bool infinite in new[]{false,true})
            foreach(string id in new[]{"assistant","killer"})
            {
                StartGame();if(infinite) Act("mode");
                Act(id);int choice=bot;
                Act(id=="killer"?"assistant":"killer");
                MoveBoard(Dir.Left);
                Core.Check(bot==choice && game.Practice && !game.Started && game.Infinity==infinite,"exclusive "+id+" "+infinite);
                Act(id);Act(id=="killer"?"assistant":"killer");
                Core.Check(bot!=choice && bot!=0,"manual handoff");
                Act("history");Pump(330);
                Core.Check(!game.Started,"pause before first move");
                Act("back");Pump(55);
                Core.Check(!game.Started,"no catch up");
                WaitForFirst();
                Core.Check(game.Moves==1 && game.Replay.Count==0,"first scheduled move");
                Act("reset");long time=game.Elapsed;Pump(340);
                Core.Check(game.Moves==1 && game.Elapsed>time,"confirm runs clock");
                Act("cancel");StartGame();Pump(340);
                Core.Check(!game.Started && bot==0 && !game.Practice,"cancel late plan");
            }
        }
        void RenderCases(int dpi)
        {
            StartGame();
            ClientSize=new Size(W*dpi/100,H*dpi/100);
            game=Infinite(Core.NearWin);game.ToggleUndo();
            using(var b=Sheet(ClientSize.Width,ClientSize.Height))
            using(var c=Graphics.FromImage(b))
            {
                var args=new PaintEventArgs(c,ClientRectangle);
                Action draw=()=>{c.ResetTransform();OnPaint(args);};
                draw();
                Core.Check(hits["mode"].Bottom<hits["undo"].Top && hits["teach"].Bottom<hits["assistant"].Top && hits["killer"].Bottom<hits["reset"].Top,"controls "+dpi);
                MoveBoard(Dir.Left);draw();
                Core.Check(!game.Current.Estimate.HasValue && game.Active && bloomAt>=0,"bloom");
                Act("undo");draw();
                Core.Check(!game.Reached && bloomAt<0 && birds.Count==0,"undo across milestone");
                game=Infinite(Core.B(32768,32768,16384,8192,4096,2048));
                MoveBoard(Dir.Left);
                moved=-10000;
                bloomAt=watch.ElapsedMilliseconds-3600;
                gardenDirty=true;
                for(int j=0;j<3;j++) birds.Add(new Bird(sky,watch.ElapsedMilliseconds-1000*j));
                draw();
                Core.Check(tiles[16]!=null && tiles[16].Width>0 && birds.Count==3,"large tiles and flock");
                Memory("birds "+dpi);
                double[] frames=new double[60];
                for(int j=0;j<60;j++)
                {
                    var t=Stopwatch.StartNew();draw();frames[j]=t.Elapsed.TotalMilliseconds;
                }
                Array.Sort(frames);
                Console.WriteLine("{0}% 3 birds render mean={1:F2} p95={2:F2}ms",dpi,frames.Average(),frames[56]);
                b.Save("build/infinity-"+dpi+".png");
                for(int j=0;j<100;j++)
                {
                    var bird=new Bird(sky,0);
                    if(bird.Hops<2 || bird.Hops>5 || (bird.Giant?(bird.Ground<6 || bird.Ground>10 || bird.Size!=20):bird.Ground>6) || bird.Draw(c,18000)) throw new Exception("bird timing");
                }
                birds.Clear();
                var giant=new Bird(sky,watch.ElapsedMilliseconds,true);
                birds.Add(giant);
                nextBird=watch.ElapsedMilliseconds+20000;
                long sample=giant.Start+(long)(giant.Down*1000)+50;
                PrepareBirds(sample);
                Core.Check(patchCount==1 && giant.Ground>=6 && giant.Ground<=10 && giant.Size==20 && giant.Y+11*giant.Size<=H && giant.Y-12*giant.Size>=0,"giant landing");
                birds.Clear();
                birds.Add(new Bird(new Random(27),watch.ElapsedMilliseconds-3800,true));
                draw();
                b.Save("build/giant-"+dpi+".png");
                birds.Clear();birds.Add(giant);
                PrepareBirds(sample+(long)((giant.Ground+giant.Up*.5f)*1000));
                Core.Check(giant.Y<400,"giant departure");
                PrepareBirds(sample+14000);
                Core.Check(birds.Count==0,"giant released");
                Act("killer");
                long last=watch.ElapsedMilliseconds;
                for(int j=0;j<4 && game.Active;j++)
                {
                    int old=game.Moves;
                    while(game.Moves==old && watch.ElapsedMilliseconds-last<1200) Pump(2);
                    long delta=moved-last;
                    Console.WriteLine("AI interval {0}ms",delta);
                    if(delta<90 || delta>220) throw new Exception("cadence");
                    last=moved;
                }
                StartGame();draw();
            }
        }
        static void Compare()
        {
            System.Threading.Tasks.Parallel.For(1,4,seed=>{
            for(int mode=0;mode<3;mode++)
            {
                var rng=new Random(seed+77);
                var a=new Game(new Random(seed),()=>0,0);
                a.ToggleInfinity();a.UseBot();
                while(a.Active)
                {
                    if(mode==2){while(!a.Move((Dir)rng.Next(4))){}}
                    else if(!a.Move((Dir)Solver.Plan(a,mode==1,CancellationToken.None)())) throw new Exception("illegal bot");
                }
                Console.WriteLine("seed={0} bot={1} max={2} moves={3} state={4}",seed,mode,a.MaxTile,a.Moves,a.State);
                lock(typeof(Core)) Core.Check(!a.Active && a.Replay.Count==0,"no replay growth");
            }
            });
        }
        [STAThread] static int Main()
        {
            try {RunChecks();return 0;}
            catch(Exception ex){Console.WriteLine(ex.Message);Console.WriteLine(ex.StackTrace);return 1;}
        }
        static void RunChecks()
        {
            string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".csv");
            Rules(file);
            using(var w=new Window(new History(file,()=>DateTime.UtcNow)))
            {
                Memory("start");
                w.ControlsTest();
                foreach(int dpi in new[]{100,125,150}) w.RenderCases(dpi);
                Memory("restart");
            }
            if(Environment.GetCommandLineArgs().Contains("--timing")) return;
            Memory("disposed");
            var undo=new Game(new Random(43),()=>0,0);
            undo.ToggleInfinity();undo.ToggleUndo();
            Memory("before undo");
            for(int i=0;i<500 && undo.Active;i++) undo.Move((Dir)Solver.Plan(undo,false,CancellationToken.None)());
            Memory("undo 500");
            while(undo.Undo()){}
            Core.Check(undo.Moves==0 && undo.Replay.Count==0,"full undo");
            Memory("undo released");
            Compare();
            Memory("simulation");
        }
    }
}
