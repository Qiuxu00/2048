using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using System.IO;

namespace Game2048
{
    public partial class Window
    {
        const int DropThreshold=15;
        const int DropPage=4;
        CancellationTokenSource reviewing;
        Entry replay;
        int selected,dropStart,processed,matches;
        readonly List<int> drops=new List<int>();
        int[] odds;
        static Color Mix(Color a,Color b,float t)
        {
            return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        }
        void CloseReview()
        {
            if(reviewing!=null) {reviewing.Cancel();reviewing.Dispose();reviewing=null;}
            replay=null;
            odds=null;
            drops.Clear();
        }
        async void OpenReview(Entry entry)
        {
            if(entry==null || !entry.HasReplay) return;
            CloseReview();
            replay=entry;
            selected=dropStart=matches=processed=0;
            drops.Clear();odds=null;hover=pressed="";
            hits.Clear();Invalidate();
            var work=reviewing=new CancellationTokenSource();
            var token=work.Token;
            try
            {
                var values=new int[entry.Moves+1];
                bool changed=false;
                for(int i=0;i<entry.Moves;i++)
                {
                    Turn turn=entry.Turns[i];
                    if(!turn.Estimate.HasValue)
                    {
                        var f=await Task.Run(()=>Forecast.Estimate(turn.Board,token),token);
                        if(work!=reviewing) return;
                        turn.Estimate=f;changed=true;
                        Invalidate();
                    }
                    Forecast eval=turn.Estimate.Value;
                    values[i]=eval.Percent;
                    if((int)turn.Played==eval.Ai) matches++;
                    processed++;
                }
                values[entry.Moves]=entry.Won?100:0;
                odds=values;
                for(int i=0;i<entry.Moves;i++)
                    if(Delta(i)<=-DropThreshold) drops.Add(i);
                if(drops.Count>0) selected=drops[0];
                Invalidate();
                if(changed)
                {
                    try {records=history.SaveReview(entry);}
                    catch(IOException) {storageError=true;}
                    catch(UnauthorizedAccessException) {storageError=true;}
                }
            }
            catch(OperationCanceledException) {}
        }
        int Delta(int i) {return odds[i+1]-odds[i];}
        void SelectTurn(int i)
        {
            selected=Math.Max(0,Math.Min(replay.Moves-1,i));
            int d=drops.IndexOf(selected);
            if(d>=0) dropStart=d/DropPage*DropPage;
            Invalidate();
        }
        bool HandleReview(string action)
        {
            if(action=="analyze")
            {
                if(game.Active || game.Infinity || game.Practice || game.Replay.Count==0) return true;
                OpenReview(records.FirstOrDefault(e=>e.HasReplay && e.Utc==game.SavedUtc && e.Moves==game.Moves && e.Elapsed==game.Elapsed && e.Points==game.Points) ??
                    new Entry{Turns=game.Replay.ToArray(),Moves=game.Moves,Won=game.State==Result.Won,
                        Elapsed=game.Elapsed,Points=game.Points,Utc=DateTime.UtcNow});
                return true;
            }
            if(action.StartsWith("entry"))
            {
                if(infinityPage) return true;
                var list=HistoryItems();
                int i=int.Parse(action.Substring(5));
                if(i<list.Count) OpenReview(list[i]);
                return true;
            }
            if(replay==null) return false;
            if(action=="leave") {CloseReview();hits.Clear();hover="";Invalidate();return true;}
            if(odds==null) return true;
            if(action=="prior") SelectTurn(selected-1);
            if(action=="later") SelectTurn(selected+1);
            if(action=="older") dropStart=Math.Max(0,dropStart-DropPage);
            if(action=="more" && dropStart+DropPage<drops.Count) dropStart+=DropPage;
            if(action.StartsWith("jump")) SelectTurn(int.Parse(action.Substring(4)));
            if(action=="earlierDrop" && drops.Exists(i=>i<selected)) SelectTurn(drops.Last(i=>i<selected));
            if(action=="laterDrop" && drops.Exists(i=>i>selected)) SelectTurn(drops.First(i=>i>selected));
            Invalidate();
            return true;
        }
    }
}
