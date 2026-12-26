using System;
using System.Threading;

namespace Game2048
{
    public static class Endless
    {
        static int Index(int line,int pos,Dir d)
        {
            if((int)d>=2) pos=3-pos;
            return ((int)d&1)==0 ? line*4+pos : pos*4+line;
        }
        public static bool Slide(int[] cells,Dir d,int[] result)
        {
            return Slide(cells,d,result,null,null);
        }
        static int Halve(int rank)
        {
            return rank<=0 ? rank : rank==1 ? Game.OneRank : rank-1;
        }
        // Positions are measured from the destination edge. Try contact
        // across the rift first, but never charge for a blocked crossing.
        internal static int Place(bool rift,int line,int j,ref int rank,ref int count,ref int prev,out bool merge)
        {
            bool far=rift && (line==1 || line==2) && j>=2 && count<=2;
            int contact=far ? Halve(rank) : rank;
            merge=contact==prev && rank!=Game.MugenRank;
            if(merge)
            {
                rank=contact;
                prev=0;
                return count-1;
            }
            if(far && count<2) rank=contact;
            prev=rank;
            return count++;
        }
        internal static bool Slide(int[] cells,Dir d,int[] result,int[] delays,int[] nextDelays,
            bool rift=false,int[] generated=null)
        {
            Array.Clear(result,0,16);
            for(int line=0;line<4;line++)
            {
                int count=0,prev=0;
                for(int j=0;j<4;j++)
                {
                    int from=Index(line,j,d),r=cells[from];
                    if(r==0) continue;
                    bool merge;
                    int to=Index(line,Place(rift,line,j,ref r,ref count,ref prev,out merge),d);
                    if(merge)
                    {
                        r=r==Game.OneRank ? 1 : r+1;
                        if(generated!=null && r<generated.Length) generated[r]++;
                    }
                    result[to]=r;
                    if(delays!=null)
                    {
                        // Compare both sources before this move consumes a turn.
                        int wait=delays[from];
                        if(merge) wait=wait==0 || nextDelays[to]==0 ? 0 : Math.Max(wait,nextDelays[to]);
                        nextDelays[to]=wait;
                    }
                }
            }
            for(int i=0;i<16;i++) if(cells[i]!=result[i]) return true;
            return false;
        }
        static bool Pair(int a,int b,bool cross)
        {
            if(a==Game.MugenRank || b==Game.MugenRank) return false;
            return cross ? Halve(a)==b || Halve(b)==a : a==b;
        }
        public static bool Stuck(int[] a,bool rift=false)
        {
            for(int i=0;i<16;i++)
            {
                if(a[i]==0) return false;
                if(i>=4 && Pair(a[i],a[i-4],rift && (i==9 || i==10))) return false;
                if(i%4!=0 && Pair(a[i],a[i-1],rift && (i==6 || i==10))) return false;
            }
            return true;
        }
        public static int Choose(int[] a,bool killer,CancellationToken token)
        {
            return Solver.FromCells(a,true,killer,token);
        }
    }
}
