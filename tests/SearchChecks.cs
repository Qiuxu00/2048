using System;
using System.Linq;
using System.Threading;

namespace Heguang
{
    public sealed partial class Solver
    {
        // Independent, exhaustive short-horizon oracle. No lookup of spawn deltas.
        static double Explicit(ulong b,int remaining)
        {
            if(Board.Stuck(b)) return Loss;
            if(remaining==0) return Math.Max(Loss+1,
                Heuristic.Sum(Board.Quality,b)+Heuristic.Sum(Board.Quality,Board.Transpose(b)));
            double high=double.NegativeInfinity;
            for(int d=0;d<4;d++)
            {
                int pts;
                ulong m=Board.Slide(b,(Dir)d,out pts);
                if(m==b) continue;
                double sum=0;
                int blanks=0;
                for(int i=0;i<16;i++)
                {
                    if(Board.At(m,i)!=0) continue;
                    blanks++;
                    sum+=.9*Explicit(m|(1UL<<(4*i)),remaining-1)+.1*Explicit(m|(2UL<<(4*i)),remaining-1);
                }
                high=Math.Max(high,sum/blanks);
            }
            return high;
        }
        static void Require(bool ok,string label)
        {
            if(!ok) throw new Exception(label);
        }
        static int Main()
        {
            try {Verify();return 0;}
            catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
        static void Verify()
        {
            var solver=new Solver(true);
            var random=new Random(113);
            var none=CancellationToken.None;
            int[] a=new int[16],m=new int[16];
            for(int row=0;row<65536;row++)
            {
                ulong b=(ulong)row;
                for(int i=0;i<16;i++) a[i]=Board.At(b,i);
                for(int d=0;d<4;d++)
                {
                    Endless.Slide(a,(Dir)d,m);
                    var exact=Position.Pack(m);
                    var wide=solver.SlideWide(new Position{Low=b},d);
                    Require(wide.Low==exact.Low && wide.High==exact.High,"wide slide");
                    int pts;
                    if(exact.High!=0) continue;
                    ulong shifted=Board.Slide(b,(Dir)d,out pts);
                    Require(shifted==exact.Low,"lookup slide");
                    int score=0;
                    for(int i=0;i<16;i++) score+=(m[i]<<m[i])-(a[i]<<a[i]);
                    Require(pts==score,"gain");
                }
            }
            Console.WriteLine("PASS 65536 rows, moves and rewards");
            Require(Heuristic.Line(2,0,2,3)>Heuristic.Line(2,0,3,2),"merge separated by blank");
            Require(Heuristic.Line(3,3,3,3)==200000+2800-44*Math.Pow(3,3.5),"equal run");
            Require(Heuristic.Line(2,5,8,11)==Heuristic.Line(11,8,5,2),"reflection");
            Console.WriteLine("PASS merge runs and symmetry");
            solver.generation++;
            solver.budget=int.MaxValue;solver.limit=int.MaxValue;
            for(int n=1;n<=16;n++)
            {
                double mass=0;
                for(int i=0;i<n;i++) mass+=.9/n+.1/n;
                Require(Math.Abs(mass-1)<1e-12,"spawn mass");
                for(int sample=0;sample<10;sample++)
                {
                    for(int j=0;j<16;j++) a[j]=j<n?0:random.Next(1,12);
                    a=a.OrderBy(x=>random.Next()).ToArray();
                    var state=Position.Pack(a);
                    Require(Count(state.Empty())==n,"blank count");
                    double sum=0;
                    for(int i=0;i<16;i++) if(a[i]==0)
                        sum+=(.9*Explicit(state.Low|(1UL<<(4*i)),0)+.1*Explicit(state.Low|(2UL<<(4*i)),0))/n;
                    Require(Math.Abs(solver.Chance(state,0,1).Score-sum)<.00001,"spawn expectation");
                    if(n==16 || sample>1) continue;
                    int best;
                    double actual=solver.Max(state,2,1,out best).Score;
                    Require(Math.Abs(actual-Explicit(state.Low,2))<.00001,"two-ply oracle");
                }
            }
            Console.WriteLine("PASS spawn mass, exact last ply and two-ply exhaustive comparison");
            var g=new Game(new Random(9),()=>0,0);
            var untouched=new Game(new Random(9),()=>0,0);
            g.ToggleInfinity();untouched.ToggleInfinity();
            for(int j=0;j<40;j++)
            {
                var original=g.Cells();
                int d=Plan(g,false,none)();
                Require(g.Cells().SequenceEqual(original) && g.Moves==j,"search mutated game");
                Require(d>=0 && d<4 && g.Move((Dir)d) && untouched.Move((Dir)d) && g.Tiles==untouched.Tiles,"legal move, untouched RNG");
            }
            Console.WriteLine("PASS solver purity, legal directions and untouched spawn RNG");
            a=new int[16];a[0]=a[1]=15;a[2]=16;a[3]=17;
            var large=solver.SlideWide(Position.Pack(a),0);
            Require(large.Rank(0)==16 && large.Rank(1)==16 && large.Rank(2)==17,"large ranks");
            Require(solver.SlideWide(large,0).Rank(0)==17,"131072");
            int legal=FromCells(a,true,false,none);
            Require(legal>=0 && Endless.Slide(a,(Dir)legal,m),"wide plan");
            Console.WriteLine("PASS 32768, 65536 and 131072");
            var cts=new CancellationTokenSource();cts.Cancel();
            try {solver.Recommend(g.Tiles,cts.Token);throw new Exception("ignored cancellation");}
            catch(OperationCanceledException){}
            int quick=solver.Suggest(g.Tiles,none,1),gain;
            Require(quick>=0 && solver.CompletedDepth>=1 && Board.Slide(g.Tiles,(Dir)quick,out gain)!=g.Tiles,"timeout fallback");
            Console.WriteLine("PASS cancellation and completed depth fallback");
            var t=new Turn(0x11){Played=Dir.Left,Estimate=new Forecast(0,77)};
            var entry=new Entry{Moves=1,Turns=new[]{t},Utc=DateTime.UtcNow};
            Require(Entry.Parse(entry.ToString()).Turns[0].Estimate.Value.Percent==77 &&
                !Entry.Parse(entry.ToString().Replace("v2:","v1:")).Turns[0].Estimate.HasValue,"old replay");
            Console.WriteLine("PASS replay version migration");
        }
    }
}
