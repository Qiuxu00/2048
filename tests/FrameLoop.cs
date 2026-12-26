using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Heguang;

// Standalone interactive-loop benchmark. Keep the window transparent and non-activating.
// This measures paint delivery, not physical monitor refresh or DWM presentation.
sealed class FrameLoop : Window
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    readonly Stopwatch timer=new Stopwatch();
    readonly List<double> stamps=new List<double>();
    protected override bool ShowWithoutActivation { get { return true; } }
    FrameLoop():base(new History(System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".csv"),()=>DateTime.UtcNow))
    {
        ShowInTaskbar=false;
        Opacity=0;
        ClientSize=new Size(1476,948);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if(timer.IsRunning) stamps.Add(timer.Elapsed.TotalMilliseconds);
    }
    readonly Timer driver=new Timer{Interval=25};
    readonly Stopwatch stageTime=new Stopwatch();
    int stage=-1,nextMove;
    readonly string[] names={"slide","win","loss"};
    readonly int[] durations={2400,2800,3500};
    Game sample;
    void Next()
    {
        if(++stage>=names.Length) {driver.Stop();Close();return;}
        typeof(Window).GetMethod("StartGame",Private).Invoke(this,null);
        ulong board=stage==0?Core.B(2,2,4,4,8,8,16,16,32,32,64,64,128,128,256,256):
            stage==1?Core.B(1024,1024,64,32,4,8,16,2,2,4,8,0,0,2,0,0):Core.NearLoss;
        sample=Core.Make(board);
        typeof(Game).GetField("GardenSeed").SetValue(sample,74123);
        Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,0},sample.Generated,12);
        sample.ToggleUndo();
        typeof(Window).GetField("game",Private).SetValue(this,sample);
        nextMove=0;
        stamps.Clear();
        stageTime.Restart();
        Invalidate();
    }
    void Step(object sender,EventArgs args)
    {
        if(stageTime.ElapsedMilliseconds<400) return;
        if(!timer.IsRunning) timer.Restart();
        if(timer.ElapsedMilliseconds>=durations[stage])
        {
            timer.Stop();
            if(stamps.Count<2 || (stage==0 && (sample.Moves!=12 || !sample.Active)) || (stage==1 && sample.State!=Result.Won) ||
               (stage==2 && sample.State!=Result.Lost)) throw new Exception("incomplete sample "+names[stage]);
            var intervals=stamps.Skip(1).Select((t,i)=>t-stamps[i]).OrderBy(x=>x).ToArray();
            Console.WriteLine("{0}x{1} {2} frames={3} paints/sec={4:F1} p95={5:F1}ms gaps>33ms={6} moves={7}",
                ClientSize.Width,ClientSize.Height,names[stage],stamps.Count,stamps.Count*1000/timer.Elapsed.TotalMilliseconds,
                intervals[(int)Math.Ceiling(.95*intervals.Length)-1],intervals.Count(x=>x>33.33),sample.Moves);
            Next();
            return;
        }
        if(timer.ElapsedMilliseconds>=nextMove && sample.Active)
        {
            var msg=new Message();
            int d=stage==0?(nextMove/200)%4:0,gain;
            for(int j=0;j<4 && Board.Slide(sample.Tiles,(Dir)d,out gain)==sample.Tiles;j++) d=(d+1)%4;
            ProcessCmdKey(ref msg,new[]{Keys.Left,Keys.Up,Keys.Right,Keys.Down}[d]);
            nextMove+=200;
        }
    }
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        using(var w=new FrameLoop())
        using(w.driver)
        {
            w.driver.Tick+=w.Step;
            w.Shown+=delegate{w.Next();w.driver.Start();};
            Application.Run(w);
        }
    }
}
