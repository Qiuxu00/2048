using System;
using Heguang;
using System.IO;
using System.Linq;
using System.Threading;

public static class Core
{
    static int count;
    public static void Check(bool ok,string name)
    {
        if(!ok) throw new Exception("FAILED "+name);
        Console.WriteLine("PASS "+(++count)+" "+name);
    }
    public static ulong B(params int[] a)
    {
        ulong b=0;
        for(int i=0;i<a.Length;i++)
            if(a[i]>0)b|=(ulong)Math.Log(a[i],2)<<(4*i);
        return b;
    }
    static ulong Slide(ulong b,Dir d) {int gain;return Board.Slide(b,d,out gain);}
    public static ulong Dead=B(2,4,2,4,4,2,4,2,2,4,2,4,4,2,4,2);
    public static ulong NearLoss=B(2,4,2,4,4,2,4,2,2,4,2,4,4,2,8,8);
    public static ulong NearWin=B(1024,1024,4,8);
    public sealed class First : Random {public override int Next(int n) {return n==10?1:0;}}
    static long t;
    public static Game Make(ulong b) { return new Game(new First(),()=>t,b); }
    public static void Main()
    {
        Game g=Make(0);
        Check(g.Tiles==B(2,2) && Make(0).Tiles==g.Tiles,"repeatable opening with two distinct tiles");
        Check(Slide(B(2,2,2,2),Dir.Left)==B(4,4) && Slide(B(2,2,4),Dir.Left)==B(4,4),"no chain merge");
        Check(Slide(B(2,2,2),Dir.Right)==B(0,0,2,4),"right priority");
        Check(Slide(B(2,0,0,0,2),Dir.Up)==B(4) && Slide(B(0,0,0,2,0,0,0,2),Dir.Down)==(2UL<<60),"vertical directions");
        for(ulong i=0;i<65536;i++)
        {
            ulong b=i*0x0001000100010001UL;
            if(Board.Transpose(Board.Transpose(b))!=b) throw new Exception("transpose");
        }
        Check(Board.Stuck(Dead) && !Board.Stuck(NearLoss),"full board with and without moves");
        g=Make(B(2,2,2,2)); t=10000;
        Check(!g.Move(Dir.Up) && !g.Started && g.Moves==0 && g.Tiles==B(2,2,2,2),"idle and wall");
        Check(g.Move(Dir.Left) && g.Points==8 && g.Moves==1 && g.Tiles==B(4,4,2) && g.Elapsed==0,"spawn, score and first move");
        Check(g.Generated[1]==5 && g.Generated[2]==2 && g.Generated.Sum()==7,"initial tiles, two merges and one spawn counted once");
        Game blooms=Make(B(2,2,4,4));blooms.ToggleUndo();blooms.Move(Dir.Left);
        Check(blooms.Generated[1]==3 && blooms.Generated[2]==3 && blooms.Generated[3]==1,"simultaneous merges at adjacent ranks");
        blooms.Undo();
        Check(blooms.Generated.Sum()==4 && blooms.Generated[3]==0,"undo restores generation counts");
        int[] input={0,900,512,256,128,64,32,16,8,4,2,1};
        Array.Copy(input,blooms.Generated,12);
        Check(Enumerable.Range(1,11).Select(blooms.Flowers).SequenceEqual(new[]{22,16,16,12,8,6,4,3,2,2,1}),"92-flower sample by species");
        foreach(int n in new[]{0,1,2,3,59,60,72,73})
        {
            blooms.Generated[1]=n;
            if(blooms.Flowers(1)!=(n==0?0:n<=2?1:n==3?2:n<=72?6:7)) throw new Exception("bloom counts");
        }
        Check(true,"flower thresholds including 60 twos");
        t+=10000;
        Check(g.Elapsed==10000,"elapsed without refresh");
        g.ToggleUndo();g.ToggleTeaching();g.ToggleTeaching();
        Check(g.Practice && g.Points==0 && !g.UndoEnabled && !g.Teaching && g.Moves==1 && g.Elapsed==10000,"teaching disqualifies permanently");
        g=Make(0);g.ToggleUndo();ulong initial=g.Tiles;
        g.Move(Dir.Left);g.Move(Dir.Down);g.Move(Dir.Right);t+=305;
        Check(g.Undo() && g.Undo() && g.Undo() && !g.Undo() && g.Tiles==initial && g.Moves==0 && g.Elapsed==305,"undo to start");
        t+=200;g.ToggleUndo();
        Check(g.Elapsed==505 && g.Practice && g.UndoEnabled && g.Started,"mode and clock after undo");
        Game win=Make(NearWin);
        typeof(Game).GetProperty("Moves").SetValue(win,979,null);
        win.Move(Dir.Left);t+=500;
        Check(win.Generated[11]==1 && win.Flowers(11)==1 && win.Generated.Sum()==5,"2048 bloom with no extra spawn");
        Check(win.State==Result.Won && win.Score==9020 && win.Points==2048 && win.Tiles==B(2048,4,8) && !win.Move(Dir.Down) && win.Elapsed==0,"980th turn victory, no spawn, frozen");
        Game loss=Make(NearLoss);loss.Move(Dir.Left);
        Check(loss.State==Result.Lost && loss.Points==16 && loss.Score==0 && !loss.Undo(),"defeat keeps points");
        Game practice=Make(NearWin);practice.ToggleUndo();practice.Move(Dir.Left);
        Check(practice.Practice && practice.Score==0 && practice.Points==0 && !practice.Undo(),"unused undo still practice");
        Check(practice.Replay.Count==0 && g.Replay.Count==0,"no practice replay retained");
        var abandoned=Make(B(2,2));abandoned.Move(Dir.Left);abandoned.ToggleTeaching();
        Check(abandoned.Replay.Count==0,"mid-game practice discards captured moves");
        Check(Forecast.Estimate(Dead,CancellationToken.None).Percent==0 &&
              Forecast.Estimate(NearWin,CancellationToken.None).Percent==100,"AI chance endpoints");
        var a=Forecast.Estimate(B(2,2),CancellationToken.None);
        var again=Forecast.Estimate(B(2,2),CancellationToken.None);
        Check(a.Percent>0 && a.Percent<100 && a.Percent==again.Percent && a.Ai==new Solver().Recommend(B(2,2),CancellationToken.None),"reproducible odds and matching hint");
        var legacy=new Entry{Utc=DateTime.UtcNow,Won=false,Moves=18,Elapsed=5000,Points=32};
        Check(!Entry.Parse(legacy.ToString()).HasReplay && Entry.Parse(legacy.ToString()).Points==32 && !Entry.Parse(legacy+",v1:bad").HasReplay,"legacy summaries and invalid replay preserve stats");
        var solver=new Solver();
        ulong row=B(2,4,8,16);
        int hint=solver.Suggest(row,CancellationToken.None,70);
        Check(hint==(int)Dir.Down,"only legal direction");
        Check(solver.Suggest(NearWin,CancellationToken.None,70)%2==0 && solver.Suggest(Dead,CancellationToken.None,70)==-1,"winning and terminal suggestions");
        int any=solver.Suggest(g.Tiles,CancellationToken.None,70);
        Check(any>=0 && any<4 && Slide(g.Tiles,(Dir)any)!=g.Tiles,"legal suggestion");
        DateTime now=DateTime.UtcNow;
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".csv");
        var h=new History(path,()=>now);
        h.Append(practice);h.Append(g);
        Check(h.Read().Count==0,"no practice or abandoned records");
        h.Append(win);
        Check(h.Append(win).Count==1,"classic settlement saved once");
        now=now.AddHours(1);h.Append(loss);
        var rows=new History(path,()=>now).Read();
        Check(rows.Count==2 && !rows[0].Won && rows[1].Moves==980 && rows[1].Score==9020 && rows[1].Points==2048 && rows[1].Elapsed==0,"persistent record order");
        rows.Add(new Entry{Won=true,Moves=980,Elapsed=500});
        rows.Add(new Entry{Won=true,Moves=981,Elapsed=10});
        var ranks=History.Ranked(rows);
        Check(ranks.Count==3 && ranks[0].Elapsed==0 && ranks[1].Elapsed==500 && ranks[2].Moves==981,"steps before time, wins only");
        now=now.AddHours(719);
        Check(h.Read().Count==1 && File.ReadAllLines(path).Length==1,"30-day expiration at boundary");
        now=now.AddHours(2);
        Check(new History(path,()=>now).Read().Count==0,"expiration after reopening");
        File.Delete(path);
    }
}
