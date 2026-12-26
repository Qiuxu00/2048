using System;
using System.Diagnostics;
using System.Threading;

namespace Game2048
{
    public sealed partial class Solver
    {
        const double Cutoff=.0002, Win=3000000, Loss=-1000000;
        readonly bool infinity;
        bool killer,wide,forecast;
        readonly Stopwatch timer=new Stopwatch();
        CancellationToken token;
        int limit,budget,visited,generation;
        double progress;
        public int CompletedDepth {get;private set;}
        public Solver(bool endless=false){infinity=endless;}

        // Low nibbles plus one extra bit per tile for wide boards. The extra
        // bit is stored at the low position of its corresponding nibble.
        internal struct Position
        {
            public ulong Low,High;
            public int Rank(int i){return Board.At(Low,i)+16*Board.At(High,i);}
            public void Place(int i,int rank)
            {
                if(rank<0 || rank>31) throw new ArgumentOutOfRangeException("rank");
                Low|=(ulong)(rank&15)<<(i*4);
                High|=(ulong)(rank>>4)<<(i*4);
            }
            internal static Position Pack(int[] a)
            {
                Position b=new Position();
                for(int i=0;i<16;i++) b.Place(i,a[i]);
                return b;
            }
            public ulong Empty()
            {
                ulong n=Low|High;
                n|=n>>2;n|=n>>1;
                return ~n&0x1111111111111111UL;
            }
        }
        static int Count(ulong bits)
        {
            bits+=bits>>32;bits+=bits>>16;bits+=bits>>8;
            return (int)(bits&15)+(int)((bits>>4)&15);
        }
        struct Value
        {
            internal double Score,Odds;
            internal Value(double score,double odds){Score=score;Odds=odds;}
        }
        struct Slot
        {
            internal Position Board;
            internal double Probability;
            internal int Tag,Generation;
            internal Value Result;
        }
        // One bounded table per active worker. Collisions evict, never alias.
        readonly Slot[] cache=new Slot[32768];
        int Index(Position b,int tag)
        {
            ulong x=unchecked((b.Low^(b.High*0x9e3779b97f4a7c15UL))+(ulong)tag);
            return (int)(unchecked((x^(x>>29))*0x9e3779b97f4a7c15UL)>>49);
        }
        bool Hit(int i,Position b,int tag,double probability)
        {
            return cache[i].Generation==generation && cache[i].Tag==tag &&
                cache[i].Board.Low==b.Low && cache[i].Board.High==b.High && cache[i].Probability==probability;
        }
        Value Save(int i,Position b,int tag,double p,Value v)
        {
            cache[i]=new Slot{Board=b,Tag=tag,Probability=p,Generation=generation,Result=v};
            return v;
        }

        static readonly Solver[] idle=new Solver[2];
        static Forecast Run(Position b,bool endless,bool lose,bool odds,CancellationToken cancellation)
        {
            int slot=endless?1:0;
            var solver=Interlocked.Exchange(ref idle[slot],null) ?? new Solver(endless);
            try {return solver.Search(b,cancellation,0,lose,odds);}
            finally
            {
                solver.token=CancellationToken.None;
                Interlocked.CompareExchange(ref idle[slot],solver,null);
            }
        }
        public static int Evaluate(ulong board,bool endless,CancellationToken token)
        {
            return Run(new Position{Low=board},endless,false,false,token).Ai;
        }
        internal static Forecast Estimate(ulong b,CancellationToken token)
        {
            return Run(new Position{Low=b},false,false,true,token);
        }
        internal static int FromCells(int[] a,bool endless,bool lose,CancellationToken cancellation)
        {
            return Run(Position.Pack(a),endless,lose,false,cancellation).Ai;
        }
        public static Func<int> Plan(Game game,bool killer,CancellationToken token)
        {
            Position board=game.Wide==null?new Position{Low=game.Tiles}:Position.Pack(game.Wide);
            bool endless=game.Infinity;
            return ()=>Run(board,endless,killer,false,token).Ai;
        }
        public int Recommend(ulong b,CancellationToken cancellation)
        {
            return Search(new Position{Low=b},cancellation,0,false,false).Ai;
        }
        public int Suggest(ulong b,CancellationToken cancellation,int milliseconds)
        {
            return Search(new Position{Low=b},cancellation,Math.Max(1,milliseconds),false,false).Ai;
        }
        readonly int[] input=new int[16],output=new int[16];
        internal Position SlideWide(Position b,int d)
        {
            for(int i=0;i<16;i++) input[i]=b.Rank(i);
            Endless.Slide(input,(Dir)d,output);
            return Position.Pack(output);
        }
        static ulong Shift(ulong b,ushort[] rows)
        {
            return (ulong)rows[(ushort)b] | ((ulong)rows[(ushort)(b>>16)]<<16) |
                ((ulong)rows[(ushort)(b>>32)]<<32) | ((ulong)rows[(ushort)(b>>48)]<<48);
        }
        static double WideSum(Position b)
        {
            double sum=0;
            for(int i=0;i<16;i+=4) sum+=Heuristic.Line(b.Rank(i),b.Rank(i+1),b.Rank(i+2),b.Rank(i+3));
            return sum;
        }
        bool Dead(Position b)
        {
            if(b.Empty()!=0) return false;
            if(!wide) return Board.Stuck(b.Low);
            for(int i=0;i<16;i++) input[i]=b.Rank(i);
            return Endless.Stuck(input);
        }
        Value Terminal(){return new Value(killer?Win:Loss,0);}
        Value Leaf(Position b,int count,bool integrate)
        {
            if(count==0 && Dead(b)) return Terminal();
            ulong t=Board.Transpose(b.Low);
            double q;
            if(b.High==0)
            {
                q=Heuristic.Sum(Board.Quality,b.Low)+Heuristic.Sum(Board.Quality,t);
                if(integrate)
                {
                    var delta=Heuristic.Tables.Delta;
                    q+=(Heuristic.Sum(delta,b.Low)+Heuristic.Sum(delta,t))/count;
                    count--;
                }
            }
            else q=WideSum(b)+WideSum(new Position{Low=t,High=Board.Transpose(b.High)});
            if(killer)
            {
                // Speed up a loss by denying mobility and future pairs.
                int pairs=0;
                for(int j=0;j<16;j++)
                {
                    int r=b.Rank(j);
                    if(r!=0 && j%4!=0 && r==b.Rank(j-1)) pairs++;
                    if(r!=0 && j>=4 && r==b.Rank(j-4)) pairs++;
                }
                return new Value(-1000*count-450*pairs,0);
            }
            double odds=0;
            if(forecast)
            {
                if(!integrate) odds=Forecast.LeafOdds(q,count,progress);
                else
                {
                    // Utility is linear in row deltas, the odds transform is not.
                    // Average the transformed estimates over actual outcomes.
                    ulong mask=b.Empty();
                    while(mask!=0)
                    {
                        ulong bit=mask&unchecked(0UL-mask);
                        mask-=bit;
                        odds+=.9*OutcomeOdds(b.Low|bit,count)+.1*OutcomeOdds(b.Low|(bit<<1),count);
                    }
                    odds/=count+1;
                }
            }
            return new Value(Math.Max(Loss+1,q),odds);
        }
        double OutcomeOdds(ulong board,int blanks)
        {
            var q=Board.Quality;
            return Forecast.LeafOdds(Heuristic.Sum(q,board)+Heuristic.Sum(q,Board.Transpose(board)),blanks,progress);
        }
        void Check()
        {
            if((++visited&511)!=0) return;
            token.ThrowIfCancellationRequested();
            if(CompletedDepth>0 && (visited>=budget || timer.ElapsedMilliseconds>=limit)) throw new TimeoutException();
        }

        Value Max(Position b,int depth,double path,out int best)
        {
            Check();
            int tag=depth*2,slot=Index(b,tag);
            best=-1;
            // Only the root needs the actual direction, and it is never cached
            // at path 1 from an earlier (shallower) iteration.
            if(path<1 && Hit(slot,b,tag,path)) return cache[slot].Result;
            Value top=Terminal();
            ulong transposed=Board.Transpose(b.Low);
            for(int d=0;d<4;d++)
            {
                Position moved;
                if(wide) moved=SlideWide(b,d);
                else
                {
                    bool vertical=(d&1)!=0;
                    ulong row=Shift(vertical?transposed:b.Low,Board.Rows[d>>1]);
                    moved=new Position{Low=vertical?Board.Transpose(row):row};
                }
                if(moved.Low==b.Low && moved.High==b.High) continue;
                Value v;
                if(!infinity && (moved.High!=0 || Board.Won(moved.Low)))
                    v=new Value(killer?Loss:Win,1);
                else v=Chance(moved,depth-1,path);
                if(best<0 || v.Score>top.Score){best=d;top=v;}
            }
            return Save(slot,b,tag,path,top);
        }
        Value Chance(Position b,int depth,double path)
        {
            Check();
            ulong mask=b.Empty();
            int n=Count(mask),ignore;
            if(n==0) return depth==0?Leaf(b,0,false):Max(b,depth,path,out ignore);
            // Two or more blanks guarantee survival of the last spawn.
            if(path<Cutoff) depth=0;
            if(depth==0 && n>1 && b.High==0 && !killer)
                return Leaf(b,n,true);
            int tag=depth*2+1,slot=Index(b,tag);
            if(Hit(slot,b,tag,path)) return cache[slot].Result;
            double score=0,odds=0;
            double p2=path*.9/n,p4=path*.1/n;
            while(mask!=0)
            {
                ulong bit=mask&unchecked(0UL-mask);
                mask-=bit;
                Position two=b,four=b;
                two.Low|=bit;four.Low|=bit<<1;
                Value a=depth==0?Leaf(two,n-1,false):Max(two,depth,p2,out ignore);
                Value c=depth==0?Leaf(four,n-1,false):Max(four,depth,p4,out ignore);
                score+=.9*a.Score+.1*c.Score;
                odds+=.9*a.Odds+.1*c.Odds;
            }
            return Save(slot,b,tag,path,new Value(score/n,odds/n));
        }
        Forecast Search(Position b,CancellationToken cancellation,int milliseconds,bool lose,bool odds)
        {
            token=cancellation;token.ThrowIfCancellationRequested();
            timer.Restart();
            generation++;killer=lose;forecast=odds;
            int blanks=Count(b.Empty());long mass=0;
            for(int i=0;i<16;i++) if(b.Rank(i)>0) mass+=1L<<b.Rank(i);
            // A rank-16 merge requires at least 65536 mass. At most four
            // additional units enter per ply, even on the least likely path.
            wide=b.High!=0 || mass>=65536-8*4;
            progress=Math.Min(1,mass/2048.0);
            int target=lose?3:blanks>=10?3:blanks>=7?4:blanks>=5?5:blanks>=3?6:8;
            budget=milliseconds>0?int.MaxValue:lose?7000:blanks>=8?24000:blanks>=5?65000:blanks>=3?125000:180000;
            limit=milliseconds>0?milliseconds:120;
            int best=-1;
            visited=CompletedDepth=0;
            Value value=Terminal();
            for(int depth=1;depth<=target;depth++)
            {
                try
                {
                    int next;
                    Value current=Max(b,depth,1,out next);
                    best=next;value=current;CompletedDepth=depth;
                    if(best<0 || value.Score>=Win || timer.ElapsedMilliseconds>=limit || visited>=budget) break;
                }
                catch(TimeoutException){break;}
            }
            token.ThrowIfCancellationRequested();
            return new Forecast(best,(int)Math.Round(100*value.Odds));
        }
    }
}
