using System;
using System.Drawing;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace Heguang
{
    // Measure the real paint path on the same simulated timeline at each resolution.
    public partial class Window
    {
        [STAThread]
        static void Main()
        {
            var file=System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid()+".csv");
            using(var w=new Window(new History(file,()=>DateTime.UtcNow)))
            {
                foreach(int dpi in new[]{100,150})
                {
                    w.ClientSize=new Size(W*dpi/100,H*dpi/100);
                    using(var b=Sheet(w.ClientSize.Width,w.ClientSize.Height))
                    using(var c=Graphics.FromImage(b))
                    {
                        w.Measure(c,dpi,"slide",Core.B(0,2,4,8,0,8,16,32,0,2,32,4,0,64,128,256),80);
                        w.Measure(c,dpi,"growth",Core.B(2,2,4,8,0,8,8,16,0,0,32,32,0,64,128,256),54);
                        w.Measure(c,dpi,"win",Core.B(1024,1024,64,32,4,8,16,2,2,4,8,0,0,2,0,0),168);
                        w.Measure(c,dpi,"loss",Core.NearLoss,210);
                    }
                }
            }
        }
        void Measure(Graphics canvas,int dpi,string name,ulong board,int count)
        {
            StartGame();
            game=Core.Make(board);
            typeof(Game).GetField("GardenSeed").SetValue(game,74123);
            Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,0},game.Generated,12);
            game.ToggleUndo();
            var args=new PaintEventArgs(canvas,ClientRectangle);
            for(int warm=0;warm<3;warm++){canvas.ResetTransform();OnPaint(args);}
            var old=plants.ToArray();
            MoveBoard(Dir.Left);
            var added=plants.Except(old).ToArray();
            var born=typeof(Plant).GetField("Born");
            var sprout=shoots.Last();
            if((name=="win" && game.State!=Result.Won) || (name=="loss" && game.State!=Result.Lost)
                || (name=="slide" && !game.Active)) throw new Exception("bad fixture");
            var measured=new double[count];
            var t=new Stopwatch();
            for(int i=0;i<count;i++)
            {
                long age=(name=="slide"?i%16:i)*1000/60;
                moved=watch.ElapsedMilliseconds-age;
                if(!game.Active) ended=moved;
                foreach(var plant in added) born.SetValue(plant,moved);
                if(added.Length>0) plantsUntil=moved+850;
                if(shoots.Count>0) {sprout.Start=moved;shoots[0]=sprout;}
                canvas.ResetTransform();
                t.Restart();
                OnPaint(args);
                measured[i]=t.Elapsed.TotalMilliseconds;
            }
            Array.Sort(measured);
            Console.WriteLine("{0}% {1,-6} n={2} mean={3:F2} p95={4:F2} max={5:F2} ms",dpi,name,count,
                measured.Average(),measured[(int)Math.Ceiling(count*.95)-1],measured.Last());
        }
    }
}
