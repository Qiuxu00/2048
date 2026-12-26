using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Game2048
{
    public enum Dir { Left, Up, Right, Down }
    public enum Result { Playing, Won, Lost }

    // Each nibble is the exponent of one tile. Board order is row-major.
    public static class Board
    {
        internal static readonly ushort[][] Rows = {new ushort[65536],new ushort[65536]};
        static readonly bool[] overflow=new bool[65536];
        static readonly int[] points = new int[65536];
        public static readonly double[] Quality = new double[65536];

        static Board()
        {
            int[] a = new int[4];
            for (int row=0; row<65536; row++)
            {
                int n=0, locked=-1;
                for (int i=0;i<4;i++)
                {
                    int v=(row>>(4*i))&15;
                    if(v==0) continue;
                    if (n>0 && n-1!=locked && a[n-1]==v)
                    {
                        locked=n-1;
                        if(++a[locked]>15) overflow[row]=true;
                        points[row]+=1<<(v+1);
                    }
                    else a[n++]=v;
                }
                int merged=0;
                for (int i=0;i<n;i++) merged|=a[i]<<(i*4);
                Rows[0][row]=(ushort)merged;
                Rows[1][Reverse(row)]=(ushort)Reverse(merged);
                Quality[row]=Heuristic.Line(row&15,(row>>4)&15,(row>>8)&15,row>>12);
            }
        }
        static int Reverse(int x)
        {
            return ((x&15)<<12)|((x&240)<<4)|((x>>4)&240)|((x>>12)&15);
        }
        public static int At(ulong b,int i) { return (int)(b>>(i*4))&15; }
        public static ulong Transpose(ulong b)
        {
            ulong a=(b&0xf0f00f0ff0f00f0fUL)|((b&0x0000f0f00000f0f0UL)<<12)|((b&0x0f0f00000f0f0000UL)>>12);
            return (a&0xff00ff0000ff00ffUL)|((a&0x00000000ff00ff00UL)<<24)|((a&0x00ff00ff00000000UL)>>24);
        }
        public static ulong Slide(ulong b,Dir d,out int gain)
        {
            bool vertical=((int)d&1)!=0;
            if (vertical) b=Transpose(b);
            int rev=(int)d>>1;
            ulong m=0;
            gain=0;
            for (int shift=0;shift<64;shift+=16)
            {
                int row=(ushort)(b>>shift);
                if(overflow[row]) throw new OverflowException("Use Endless.Slide for ranks above 15.");
                m|=(ulong)Rows[rev][row]<<shift;
                gain+=points[row];
            }
            return vertical ? Transpose(m) : m;
        }
        public static bool Won(ulong b)
        {
            for(int i=0;i<16;i++) if (At(b,i)>=11) return true;
            return false;
        }
        public static bool Stuck(ulong b)
        {
            if(b==0) return true;
            for(int i=0;i<16;i++)
                if(At(b,i)==0 || (i%4>0 && At(b,i)==At(b,i-1)) || (i>=4 && At(b,i)==At(b,i-4))) return false;
            return true;
        }
        public static ulong Spawn(ulong b,Random rng,out int index)
        {
            int count=0;
            for(int i=0;i<16;i++) if (At(b,i)==0) count++;
            index=-1;
            if(count==0) return b;
            int pick=rng.Next(count);
            for(int i=0;i<16;i++)
                if(At(b,i)==0 && pick--==0) { index=i; break; }
            return b | ((rng.Next(10)==0 ? 2UL : 1UL)<<(4*index));
        }
    }

    public sealed class Turn
    {
        public readonly ulong Board;
        public Dir Played;
        public Forecast? Estimate;
        public Turn(ulong board) {Board=board;}
    }

    public sealed partial class Game
    {
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
        readonly Random rng;
        readonly Func<long> clock;
        struct Snapshot {public ulong Tiles;public int[] Counts,Wide;}
        readonly Stack<Snapshot> previous=new Stack<Snapshot>();
        public int[] Generated {get;private set;}
        public readonly int GardenSeed=Guid.NewGuid().GetHashCode();
        public int Flowers(int rank)
        {
            return (int)Math.Ceiling(Math.Sqrt(Generated[rank]/(rank<=2?2.0:1.0)));
        }
        void CountNewTiles(ulong next,int spawned)
        {
            // New tiles of rank r minus two consumed for every r+1 merge.
            // Exclude the random spawn while solving this recurrence.
            int[] change=new int[13];
            for(int i=0;i<16;i++)
            {
                if(i!=spawned) change[Board.At(next,i)]++;
                change[Board.At(Tiles,i)]--;
            }
            for(int r=11;r>=1;r--)
            {
                change[r]+=2*change[r+1];
                Generated[r]+=change[r];
            }
            if(spawned>=0) Generated[Board.At(next,spawned)]++;
        }
        long start,stop;
        internal bool Saved;
        internal DateTime SavedUtc;
        public bool Infinity {get;private set;}
        public bool Reached {get {return Infinity && MaxTile>=2048;}}
        public int MaxTile {get {
            if(Lab) return 1<<labPeak;
            int peak=0;
            for(int i=0;i<16;i++) peak=Math.Max(peak,Rank(i));
            return 1<<peak;
        }}
        // Above rank 15 Tiles is only an occupancy map for spawning.
        internal int[] Wide {get;private set;}
        public int Rank(int i) {return Wide==null?Board.At(Tiles,i):Wide[i];}
        public int[] Cells()
        {
            var cells=new int[16];
            for(int i=0;i<16;i++) cells[i]=Rank(i);
            return cells;
        }
        public void ToggleInfinity(){if(!Lab && !Started && Active) Infinity=!Infinity;}
        public void UseBot(){if(!Lab && Active){Assist();Teaching=false;}}
        public ulong Tiles {get;private set;}
        public Turn Current {get;private set;}
        public readonly List<Turn> Replay=new List<Turn>();
        public int Spawned {get;private set;}
        public int Moves {get;private set;}
        public int Points {get;private set;}
        public bool Started {get;private set;}
        public bool Practice {get;private set;}
        public bool Teaching {get;private set;}
        public bool UndoEnabled {get;private set;}
        public Result State {get;private set;}
        public bool Active { get {return State==Result.Playing;} }
        public int Score {get {return !Infinity && !Practice && State==Result.Won ? 10000-Moves : 0;}}
        public long Elapsed {get {return Lab || !Started ? 0 : (Active?clock():stop)-start;}}
        public Game() : this(new Random(Guid.NewGuid().GetHashCode()),()=> (long)GetTickCount64(),0) {}
        public Game(Random random,Func<long> time,ulong initial)
        {
            rng=random; clock=time;
            int last;
            Tiles=initial!=0 ? initial : Board.Spawn(Board.Spawn(0,rng,out last),rng,out last);
            Current=new Turn(Tiles);
            Generated=new int[12];
            for(int i=0;i<16;i++) if(Rank(i)>0 && Rank(i)<=11) Generated[Board.At(Tiles,i)]++;
            Spawned=-1;
        }
        void Assist() { Practice=true; Points=0; Replay.Clear(); }
        public void ToggleUndo()
        {
            if(Lab || Started || !Active) return;
            UndoEnabled=!UndoEnabled;
            if (UndoEnabled) Assist();
        }
        public void ToggleTeaching()
        {
            if(Lab || !Active) return;
            Teaching=!Teaching;
            if(Teaching) Assist();
        }
        public bool Undo()
        {
            if(!Active || previous.Count==0) return false;
            Snapshot saved=previous.Pop();
            Wide=saved.Wide;Tiles=saved.Tiles;Generated=saved.Counts;Current=new Turn(Tiles); Moves--; Spawned=-1;
            return true;
        }
        bool ApplyMove(Dir d)
        {
            if(!Active) return false;
            long now=Lab?0:clock();
            int gain=0;
            bool extended=Reached;
            ulong next=0;
            int[] after=null;
            int[] nextDelays=Concealment==null ? null : new int[16];
            if(extended || Lab)
            {
                after=new int[16];
                if(!Endless.Slide(Wide ?? Cells(),d,after,Concealment,nextDelays,Options.Rift,
                    Lab && !extended ? Generated : null)) return false;
                next=Occupancy(after);
            }
            else
            {
                next=Board.Slide(Tiles,d,out gain);
                if(next==Tiles) return false;
            }
            if(!Started) {start=now; Started=true;}
            if(UndoEnabled) previous.Push(new Snapshot{Tiles=Tiles,Wide=Wide,Counts=extended?Generated:(int[])Generated.Clone()});
            if(!Infinity && !Practice)
            {
                Points+=gain;
                Current.Played=d;
                Replay.Add(Current);
            }
            Moves++;
            int last=-1;
            if(!Infinity && Board.Won(next)) State=Result.Won;
            else
            {
                next=Board.Spawn(next,rng,out last);
                if(extended || Lab)
                {
                    after[last]=Board.At(next,last);
                    if(nextDelays!=null)
                    {
                        for(int i=0;i<16;i++) if(nextDelays[i]>0) nextDelays[i]--;
                        nextDelays[last]=3;
                        Concealment=nextDelays;
                    }
                    Wide=after;
                    if(Lab) RememberPeak();
                    if(Endless.Stuck(after,Options.Rift)) State=Reached?Result.Won:Result.Lost;
                }
                else if(Board.Stuck(next)) State=Board.Won(next)?Result.Won:Result.Lost;
            }
            // Halving invalidates the conservation formula. Lab counts actual
            // merges in Slide and adds exactly one random spawn here.
            if(!extended && Lab) Generated[after[last]]++;
            else if(!extended) CountNewTiles(next,last);
            Tiles=next; Current=new Turn(Tiles); Spawned=last;
            if(!Active) {stop=now; Teaching=false; previous.Clear();}
            return true;
        }
    }
}
