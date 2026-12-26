using System;

namespace Game2048
{
    public struct LabOptions
    {
        public bool Mugen,Echo;
        public int Invisible;
        public double InvisiblePoints {get{return Invisible==1 ? 0.5 : Invisible;}}
        public double Difficulty {get{return (Mugen?2:0)+InvisiblePoints+(Echo?3:0);}}
    }

    public sealed partial class Game
    {
        public const int MugenRank=-1;
        public bool Lab {get;private set;}
        public LabOptions Options {get;private set;}
        public int Remaining {get;private set;}
        public bool Echoing {get{return Lab && Options.Echo && Active && Remaining==0;}}
        public int EchoIndex {get;private set;}
        public int Hidden {get{return Lab && Options.Invisible!=0?Spawned:-1;}}
        // II only. 3 hides the whole tile, 2 and 1 hide just the number.
        internal int[] Concealment {get;private set;}
        internal int Delay(int index)
        {
            if(Concealment!=null) return Concealment[index];
            return index==Hidden ? 1 : 0;
        }
        readonly Dir[] recent=new Dir[3];
        int[] opening;
        int replacement;

        public void ConfigureLab(LabOptions options)
        {
            if(Started || !Active || Practice) return;
            if(options.Invisible<0 || options.Invisible>2) throw new ArgumentOutOfRangeException("options");
            if(!Lab)
            {
                opening=Cells();
                var pick=new Random(GardenSeed);
                int ties=0;
                for(int i=0;i<16;i++)
                {
                    if(opening[i]>opening[replacement]) {replacement=i;ties=1;}
                    else if(opening[i]==opening[replacement] && pick.Next(++ties)==0) replacement=i;
                }
            }
            Lab=Infinity=true;
            Options=options;
            Concealment=options.Invisible==2 ? new int[16] : null;
            Remaining=20;
            Wide=(int[])opening.Clone();
            if(options.Mugen) Wide[replacement]=MugenRank;
            Array.Clear(Generated,0,Generated.Length);
            for(int i=0;i<16;i++) if(Wide[i]>0 && Wide[i]<=11) Generated[Wide[i]]++;
            Tiles=Occupancy(Wide);
            Current=new Turn(Tiles);
        }
        // Wide is authoritative. For spawning every occupied cell needs a
        // nonzero nibble. The marker cancels in the pre-2048 flower counts.
        static ulong Occupancy(int[] cells)
        {
            ulong result=0;
            for(int i=0;i<16;i++)
                result|=(ulong)(cells[i]==MugenRank?12:Math.Min(15,cells[i]))<<(4*i);
            return result;
        }
        public bool Move(Dir d)
        {
            if(Echoing || !ApplyMove(d)) return false;
            if(Lab && Options.Echo)
            {
                recent[0]=recent[1];recent[1]=recent[2];recent[2]=d;
                if(--Remaining==0) EchoIndex=0;
            }
            return true;
        }
        public bool RepeatDirection()
        {
            if(!Echoing || EchoIndex>=3) return false;
            // A blocked direction consumes its slot but leaves the spawn hidden.
            return ApplyMove(recent[EchoIndex++]);
        }
        internal Dir NextEcho {get{return recent[EchoIndex];}}
        public void FinishEcho()
        {
            if(Echoing && EchoIndex==3) Remaining=20;
        }
    }
}
