using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Heguang
{
    public partial class Window
    {
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process,int flags);
        static long[] SampleResources(int cycles)
        {
            Application.DoEvents();
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            using(var p=Process.GetCurrentProcess())
            {
                long[] data={GC.GetTotalMemory(false)/1024,p.PrivateMemorySize64/1024,p.HandleCount,
                    GetGuiResources(p.Handle,0),GetGuiResources(p.Handle,1),p.Threads.Count};
                Console.WriteLine("{0} windows: managed KiB, private KiB, handles, GDI, USER, threads = {1}",
                    cycles,String.Join(", ",data));
                return data;
            }
        }
        void Stress(int cycle)
        {
            ClientSize=new Size(W,H);
            using(var b=Sheet(W,H))
            using(var c=Graphics.FromImage(b))
            {
                Action paint=delegate {c.ResetTransform();OnPaint(new PaintEventArgs(c,ClientRectangle));};
                for(int i=0;i<4;i++)
                {
                    StartGame();
                    game=Core.Make(i%2==0?Core.NearWin:Core.NearLoss);
                    game.ToggleUndo();
                    MoveBoard(Dir.Left);
                    ended-=1200;moved-=1200;
                    paint();
                }
                ResetMode(true);
                Act("echo");Act("invisible");Act("invisible");
                for(int i=0;i<100 && !game.Echoing && game.Active;i++) MoveBoard((Dir)(i%4));
                paint();
                ResetMode(false);
                Act("teach");Act("teach");
                OpenReview(new Entry{Moves=1,Turns=new[]{new Turn(Core.B(2,2))}});
                CloseReview();
                Act(cycle%2==0?"assistant":"killer");
                Application.DoEvents();
            }
        }
        [STAThread] static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            string file=System.IO.Path.GetFullPath("build/stress-"+Guid.NewGuid()+".csv");
            var store=new History(file,()=>DateTime.UtcNow);
            var windows=new WeakReference[60];
            long[] baseline=null,last=null;
            for(int i=0;i<windows.Length;i++)
            {
                using(var window=new Window(store))
                {
                    windows[i]=new WeakReference(window);
                    window.Stress(i);
                }
                if(i%10==9)
                {
                    Thread.Sleep(100);
                    last=SampleResources(i+1);
                    if(i==19) baseline=last;
                }
            }
            Core.Check(windows.Count(w=>w.IsAlive)<=1,"disposed windows collectable");
            Core.Check(last[0]-baseline[0]<2048 && last[2]-baseline[2]<24 &&
                last[3]-baseline[3]<5 && last[4]-baseline[4]<5 && last[5]-baseline[5]<5,
                "bounded heap, handles, GUI objects and threads after warmup");
            Core.Check(!File.Exists(file) && !File.Exists(file+".lab"),"no practice or abandoned history");
            File.WriteAllLines(file,new[]{new Entry{Utc=DateTime.MaxValue,Moves=1}.ToString()});
            using(var window=new Window(store)) Core.Check(window.records.Count==1,"extreme date cannot crash startup");
            File.Delete(file);
        }
    }
}
