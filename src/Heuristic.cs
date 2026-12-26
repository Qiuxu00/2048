using System;

namespace Game2048
{
    // All arguments are log2 ranks. Zeros break monotonicity but not a merge run.
    internal static class Heuristic
    {
        static readonly double[] power=new double[32];
        static Heuristic(){for(int i=0;i<power.Length;i++) power[i]=Math.Pow(i,3.5);}
        static int Fourth(int n){int sq=n*n;return sq*sq;}
        internal static double Line(int a,int b,int c,int d)
        {
            int empty=0,merges=0,last=0;
            bool run=false;
            for(int i=0;i<4;i++)
            {
                int r=i==0?a:i==1?b:i==2?c:d;
                if(r==0){empty++;continue;}
                if(r==last){merges+=run?1:2;run=true;}
                else run=false;
                last=r;
            }
            int x=Fourth(a)-Fourth(b),y=Fourth(b)-Fourth(c),z=Fourth(c)-Fourth(d);
            // min(total rise,total fall) = (total variation - absolute net change)/2.
            int disorder=(Math.Abs(x)+Math.Abs(y)+Math.Abs(z)-Math.Abs(x+y+z))/2;
            return 200000+270*empty+700*merges-47*disorder-11*(power[a]+power[b]+power[c]+power[d]);
        }

        // Sum of the changes to this line from all single-square spawns.
        // Each spawn changes exactly one row and one column. Summing these
        // deltas and dividing by the number of blanks integrates the last ply.
        internal static class Tables
        {
            internal static readonly double[] Delta=new double[65536];
            static Tables()
            {
                var q=Board.Quality;
                for(int row=0;row<65536;row++)
                    for(int bit=1;bit<=4096;bit<<=4)
                        if((row & (15*bit))==0)
                            Delta[row]+=.9*q[row+bit]+.1*q[row+2*bit]-q[row];
            }
        }
        internal static double Sum(double[] q,ulong b)
        {
            return q[(ushort)b]+q[(ushort)(b>>16)]+q[(ushort)(b>>32)]+q[(ushort)(b>>48)];
        }
    }
}
