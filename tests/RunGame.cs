using System;
using System.Threading;
using Heguang;
public static class RunGame
{
    public static int Main(string[] args)
    {
        var clock=System.Diagnostics.Stopwatch.StartNew();
        int seed=int.Parse(args[0]), budget=int.Parse(args[1]);
        var g=new Game(new Random(seed),()=>clock.ElapsedMilliseconds,0);
        var solver=new Solver();
        var trace=new System.Text.StringBuilder();
        while (g.Active && g.Moves<10000)
        {
            int d=budget==0?solver.Recommend(g.Tiles,CancellationToken.None):solver.Suggest(g.Tiles,CancellationToken.None,budget);
            if(d<0 || !g.Move((Dir)d)) throw new Exception("Illegal hint");
            trace.Append("LURD"[d]);
            if(g.Moves%200==0) Console.WriteLine("moves {0} game points {1}",g.Moves,g.Points);
        }
        Console.WriteLine("seed={0} budget={1} state={2} moves={3} points={4} score={5} ms={6}",seed,budget,g.State,g.Moves,g.Points,g.Score,g.Elapsed);
        System.IO.File.WriteAllText("build/game-"+seed+".txt",trace.ToString());
        return g.Active?1:0;
    }
}
