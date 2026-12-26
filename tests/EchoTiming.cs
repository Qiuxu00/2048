using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Heguang
{
    public partial class Window
    {
        internal void MeasureEcho(int dpi)
        {
            ClientSize=new Size(W*dpi/100,H*dpi/100);
            ResetMode(true);
            game=Ready(19);
            using(var b=Sheet(ClientSize.Width,ClientSize.Height))
            using(var c=Graphics.FromImage(b))
            {
                Action draw=()=>{c.ResetTransform();OnPaint(new PaintEventArgs(c,ClientRectangle));};
                draw();
                for(int k=0;k<4 && !game.Echoing;k++) MoveBoard((Dir)k);
                // Simulate a starved maintenance timer at high DPI.
                if(dpi==150 && frameClock.Available){refresh.Stop();Console.WriteLine("Frame clock only");}
                int startMoves=game.Moves;
                long start=moved;
                var samples=new List<double>();
                int index=0;
                // Exercise the UI synchronization context, without calling TickLab directly.
                while(game.Echoing && watch.ElapsedMilliseconds-start<2500)
                {
                    Application.DoEvents();
                    if(game.EchoIndex!=index)
                    {
                        index=game.EchoIndex;
                        Console.WriteLine("slot {0} at {1}ms, moves={2}",index,watch.ElapsedMilliseconds-start,game.Moves-startMoves);
                    }
                    var t=Stopwatch.StartNew();
                    draw();samples.Add(t.Elapsed.TotalMilliseconds);
                    Thread.Sleep(1);
                }
                refresh.Start();
                samples.Sort();
                Console.WriteLine("{0}% echo time={1}ms frames={2} draw mean={3:F2} p95={4:F2}ms",dpi,watch.ElapsedMilliseconds-start,samples.Count,samples.Average(),samples[(int)(samples.Count*.95)]);
                if(game.Echoing || index!=3 || game.Moves==startMoves || game.Remaining!=20) throw new Exception("Stuck echo");
            }
        }
    }
    class EchoTiming
    {
        [STAThread] static int Main()
        {
            try
            {
                using(var window=new Window(new History(System.IO.Path.GetFullPath("build/echo-test.csv"),()=>DateTime.UtcNow)))
                {
                    var handle=window.Handle;
                    window.MeasureEcho(100);window.MeasureEcho(150);
                }
                return 0;
            }
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
