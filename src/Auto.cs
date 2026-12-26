using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Game2048
{
    public partial class Window
    {
        const int BotIntervalMs=100;
        int bot;
        bool driving,preciseBot;
        CancellationTokenSource pendingBot;
        bool Blocked {get {return showingHistory || replay!=null || confirm || WindowState==FormWindowState.Minimized;}}
        void CancelStep()
        {
            if(preciseBot){timeEndPeriod(1);preciseBot=false;}
            if(pendingBot==null) return;
            pendingBot.Cancel();
            pendingBot=null;
        }
        void StopBot(){bot=0;CancelStep();}
        void ChangeBot(int choice)
        {
            if(game.Lab || Blocked || !game.Active || (bot!=0 && choice!=bot)) return;
            if(bot==choice){StopBot();return;}
            bot=choice;
            game.UseBot();
            RequestHint();
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if(game!=null && game.Echoing) PauseEcho(watch.ElapsedMilliseconds);
            if(bot!=0) UpdateBot();
        }
        void UpdateBot(){ScheduleNext(watch.ElapsedMilliseconds);}
        async void ScheduleNext(long started)
        {
            if(bot==0 || Blocked || !game.Active){CancelStep();return;}
            if(pendingBot!=null) return;
            if(!preciseBot) preciseBot=timeBeginPeriod(1)==0;
            Turn turn=game.Current;
            long due=started+BotIntervalMs;
            using(var step=pendingBot=new CancellationTokenSource())
            {
                try
                {
                    var token=step.Token;
                    int direction=await Task.Run(Solver.Plan(game,bot==2,token),token);
                    long remaining;
                    while((remaining=due-watch.ElapsedMilliseconds)>0)
                        await Task.Delay((int)remaining,token);
                    if(pendingBot!=step || Blocked || game.Current!=turn || token.IsCancellationRequested) return;
                    pendingBot=null;
                    if(direction<0){StopBot();return;}
                    driving=true;
                    try {MoveBoard((Dir)direction);}
                    finally {driving=false;}
                    if(game.Current==turn) StopBot();
                    else ScheduleNext(moved);
                }
                catch(OperationCanceledException) {}
                finally {if(pendingBot==step) pendingBot=null;}
            }
        }
    }
}
