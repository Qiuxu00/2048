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
        internal static bool Slide(int[] cells,Dir d,int[] result,int[] delays,int[] nextDelays)
        {
            Array.Clear(result,0,16);
            for(int line=0;line<4;line++)
            {
                int count=0,prev=0;
                for(int j=0;j<4;j++)
                {
                    int from=Index(line,j,d),r=cells[from];
                    if(r==0) continue;
                    bool merge=r==prev;
                    int to=Index(line,merge?count-1:count,d);
                    if(merge){result[to]++;prev=0;}
                    else {result[to]=r;count++;prev=r;}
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
        public static bool Stuck(int[] a)
        {
            for(int i=0;i<16;i++)
                if(a[i]==0 || (i>=4 && a[i]==a[i-4]) || (i%4!=0 && a[i]==a[i-1])) return false;
            return true;
        }
        public static int Choose(int[] a,bool killer,CancellationToken token)
        {
            return Solver.FromCells(a,true,killer,token);
        }
    }
}
