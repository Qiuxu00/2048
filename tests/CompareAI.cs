using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Heguang;

// Compile this file against either executable. Only Game.Move consumes the seeded RNG.
class CompareAI
{
    static int Potential(Game g)
    {
        int value=0;
        for(int i=0;i<16;i++){int rank=g.Rank(i);value+=rank<<rank;}
        return value;
    }
    static int Main(string[] args)
    {
        int count=int.Parse(args[0]);
        int first=args.Length>1?int.Parse(args[1]):1;
        var score=new int[count];
        var max=new int[count];
        var elapsed=new double[count];
        var moves=new int[count];
        Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=8},i=>{
            var g=new Game(new Random(i+first),()=>0,0);
            g.ToggleInfinity();g.UseBot();
            var clock=new Stopwatch();
            while(g.Active)
            {
                int prior=Potential(g);
                clock.Start();
                int d=Solver.Plan(g,false,CancellationToken.None)();
                clock.Stop();
                if(d<0 || !g.Move((Dir)d)) throw new Exception("illegal move");
                int r=g.Rank(g.Spawned);
                score[i]+=Potential(g)-prior-(r<<r);
                if(g.Moves%2000==0) Console.WriteLine("progress seed={0} moves={1} tile={2} ms={3:F3}",i+first,g.Moves,g.MaxTile,clock.Elapsed.TotalMilliseconds/g.Moves);
            }
            moves[i]=g.Moves;max[i]=g.MaxTile;elapsed[i]=clock.Elapsed.TotalMilliseconds;
            Console.WriteLine("seed={0} score={1} tile={2} moves={3} ms={4:F4}",i+first,score[i],max[i],moves[i],elapsed[i]/moves[i]);
        });
        Array.Sort(score);
        Console.WriteLine("n={0} mean={1:F1} median={2:F1} best={3} ms={4:F4}",count,score.Average(),(score[(count-1)/2]+score[count/2])/2.0,score.Last(),elapsed.Sum()/moves.Sum());
        for(int k=2048;k<=32768;k*=2) Console.WriteLine("{0} {1}/{2}",k,max.Count(x=>x>=k),count);
        return 0;
    }
}
