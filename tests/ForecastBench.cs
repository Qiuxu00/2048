using System;
using System.Threading;
using System.Diagnostics;
using Heguang;
class Bench
{
    public static void Main()
    {
        var timer=new Stopwatch();
        var g=new Game(new Random(12),()=>0,0);
        for(int i=0;i<10000 && g.Active;i++)
        {
            if(i%100==0)
            {
                timer.Restart();
                Forecast f=Forecast.Estimate(g.Tiles,CancellationToken.None);
                Console.WriteLine("{0}: {1}% {2}ms",i,f.Percent,timer.ElapsedMilliseconds);
            }
            g.Move((Dir)new Solver().Recommend(g.Tiles,CancellationToken.None));
        }
        Console.WriteLine(g.State);
    }
}
