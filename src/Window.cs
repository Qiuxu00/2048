using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Game2048
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Window(new History()));
        }
    }

    public partial class Window : Form
    {
        const int W=984,H=632;
        readonly History history;
        readonly FrameClock frameClock;
        readonly Stopwatch watch=Stopwatch.StartNew();
        readonly System.Windows.Forms.Timer refresh=new System.Windows.Forms.Timer();
        List<Entry> records=new List<Entry>();
        Game game=new Game();
        bool infinityPage,showingHistory,ranking,review,confirm,storageError,wasAnimating,saveFailed;
        int page, hint=-1;
        long moved=-10000,ended=-10000,nextCheck;
        int tenth=-1;
        CancellationTokenSource thinking;
        PointF down;
        string hover="",pressed="";
        const int PageSize=8;

        public Window(History storage)
        {
            history=storage;
            Text="2048";
            ShowIcon=false;
            DoubleBuffered=true;
            BackColor=Color.FromArgb(241,238,233);
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;
            using(Graphics gfx=CreateGraphics())
            {
                var area=Screen.FromControl(this).WorkingArea;
                float s=Math.Min(gfx.DpiX/96f,Math.Min((area.Height-75)/(float)H,(area.Width-30)/(float)W));
                ClientSize=new Size((int)(W*s),(int)(H*s));
            }
            KeyPreview=true;
            // Forecast and hint continuations touch WinForms timers and graphics.
            // The first request runs before Application.Run installs its context.
            if(!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            ReadHistory(false);
            frameClock=new FrameClock(this);
            refresh.Interval=30;
            refresh.Tick+=delegate {TickScreen();};
            refresh.Start();
        }
        void ReadHistory(bool save)
        {
            try
            {
                if(game.Lab) labRecords=history.LabRecords(save?game:null);
                else records=save?history.Append(game):history.Read();
                storageError=false;
                if(save) saveFailed=false;
            }
            catch(System.IO.IOException) {storageError=true;}
            catch(UnauthorizedAccessException) {storageError=true;}
            if(save && storageError) saveFailed=true;
            nextCheck=watch.ElapsedMilliseconds+60000;
            if(!game.Lab && records.Count>0)
            {
                var remaining=(records.Last().Utc-DateTime.UtcNow.AddDays(-30)).TotalMilliseconds;
                nextCheck=Math.Min(nextCheck,watch.ElapsedMilliseconds+Math.Max(100,(long)remaining+1));
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing && !IsDisposed)
            {
                refresh.Dispose();
                StopBot();CancelHint();CloseReview();
                Fast(false);
                if(frameClock!=null) frameClock.Dispose();
                DropArt();ClearGarden();
            }
            base.Dispose(disposing);
        }
        void CancelHint()
        {
            hint=-1;
            if(thinking==null) return;
            thinking.Cancel(); thinking.Dispose(); thinking=null;
        }
        async void RequestHint()
        {
            CancelHint();
            if(!game.Teaching || !game.Active) {SetTilt(-1);return;}
            var source=thinking=new CancellationTokenSource();
            var token=source.Token;
            ulong board=game.Tiles;
            try
            {
                int result=await Task.Run(Solver.Plan(game,false,token),token);
                if(thinking==source && !token.IsCancellationRequested && game.Tiles==board)
                { hint=result;SetTilt(result);Invalidate(); }
            }
            catch(OperationCanceledException) {}
        }
        void MoveBoard(Dir d)
        {
            if(intro || game.Echoing) return;
            ExecuteMove(d,false);
        }
        void ExecuteMove(Dir d,bool echo)
        {
            if((bot!=0 && !driving) || showingHistory || confirm || !game.Active) return;
            if(planted!=game) SyncGarden(false);
            ulong before=game.Tiles;
            priorWide=game.Wide;
            int[] priorDelays=game.Concealment;
            if(!(echo?game.RepeatDirection():game.Move(d))) return;
            AnimateMove(before,d,priorDelays);
            SyncGarden(true);
            if(!game.Active)
            {
                StopBot();ended=moved;
                if(!game.Practice) ReadHistory(true);
            }
            if(!echo && game.Echoing){echoDue=moved+250;pressed="";}
            if(!game.Lab) RequestHint();
            Invalidate();
        }
        void StartGame()
        {
            ResetMode(game.Lab);
        }
        void ResetMode(bool lab)
        {
            LabOptions options=game.Options;
            bool leavingLab=game.Lab && !lab;
            intro=false;echoPausedAt=-1;ReleaseEcho();
            StopBot();priorWide=null;CancelHint();CloseReview();game=new Game(); moved=ended=-10000;
            if(lab) game.ConfigureLab(options);
            if(leavingLab) ReadHistory(false);
            hits.Clear();
            hits["board"]=new RectangleF(48,52,528,528);
            originTilt=targetTilt=PointF.Empty;tiltStart=-1000;SyncGarden(false);
            review=confirm=showingHistory=saveFailed=false;
            hover=pressed="";
            Invalidate();
        }
        void Act(string action)
        {
            if(intro) return;
            if(action=="lab" && !game.Started && !game.Lab)
            {
                ResetMode(true);
                if(!seenIntro){intro=seenIntro=true;introStart=watch.ElapsedMilliseconds;}
                return;
            }
            if(game.Lab)
            {
                if(action=="classic" && !game.Started){ResetMode(false);return;}
                if(action=="mugen" || action=="invisible" || action=="echo" || action=="rift"){ChangeLab(action);return;}
                if(action!="history" && action!="back" && action!="reset" && action!="cancel" && action!="new") return;
            }
            else if(HandleReview(action)) return;
            switch(action)
            {
                case "mode": if(!game.Started) CancelStep();game.ToggleInfinity();RequestHint();break;
                case "assistant": ChangeBot(1);break;
                case "killer": ChangeBot(2);break;
                case "history": infinityPage=false; ReadHistory(false);showingHistory=true;ranking=false;page=0;break;
                case "back": showingHistory=false;break;
                case "all": case "rank": case "infinity": infinityPage=action=="infinity"; ranking=action=="rank";page=0;break;
                case "prev": page=Math.Max(0,page-1);break;
                case "next": page++;break;
                case "reset": if(game.Started && game.Active) confirm=true; else StartGame();break;
                case "cancel": confirm=false;break;
                case "new": StartGame();break;
                case "review": review=!review;gardenDirty=true;break;
                case "undo": if(bot!=0) break;
                    if(!game.Started) game.ToggleUndo();
                    else if(game.Undo()) { moved=-10000;SyncGarden(false); RequestHint(); }
                    break;
                case "teach": if(bot!=0) break; game.ToggleTeaching();RequestHint();break;
            }
            PauseEcho(watch.ElapsedMilliseconds);
            if(!game.Lab) UpdateBot();
            hover="";Cursor=Cursors.Default;
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(keyData==(Keys.Alt|Keys.F4)) return base.ProcessCmdKey(ref msg,keyData);
            if(intro) return true;
            if(replay!=null)
            {
                if(keyData==Keys.Escape) Act("leave");
                if(keyData==Keys.Left) Act("prior");
                if(keyData==Keys.Right) Act("later");
                if(keyData==Keys.Up) Act("earlierDrop");
                if(keyData==Keys.Down) Act("laterDrop");
                return true;
            }
            if(keyData==Keys.Escape)
            {
                if(showingHistory) Act("back");
                else if(confirm) Act("cancel");
                else if(!game.Active) Act("review");
                return true;
            }
            if(showingHistory)
            {
                if(keyData==Keys.Left) Act("prev");
                if(keyData==Keys.Right) Act("next");
                return true;
            }
            if(confirm)
            {
                if(keyData==Keys.Enter) Act("new");
                return true;
            }
            if(!game.Active && keyData==Keys.Enter) {Act("new");return true;}
            switch(keyData)
            {
                case Keys.A: case Keys.Left: MoveBoard(Dir.Left);return true;
                case Keys.D: case Keys.Right: MoveBoard(Dir.Right);return true;
                case Keys.W: case Keys.Up: MoveBoard(Dir.Up);return true;
                case Keys.S: case Keys.Down: MoveBoard(Dir.Down);return true;
                case Keys.Z: case Keys.Control|Keys.Z: if(game.UndoEnabled && game.Started) Act("undo");return true;
                case Keys.R: Act("reset");return true;
            }
            return base.ProcessCmdKey(ref msg,keyData);
        }
        float ScaleFactor {get {return Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);}}
        PointF Logical(Point p) {float s=ScaleFactor; return new PointF(p.X/s,p.Y/s);}
        readonly Dictionary<string,RectangleF> hits=new Dictionary<string,RectangleF>();
        string Hit(PointF p)
        {
            foreach(var rect in hits)
                if(rect.Value.Contains(rect.Key=="board"?BoardPoint(p,TiltAt(watch.ElapsedMilliseconds),true):p)) return rect.Key;
            return "";
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if(e.Button==MouseButtons.Left) DragTo(Logical(e.Location));
            string h=Hit(Logical(e.Location));
            if(h!=hover)
            {
                hover=h;
                Cursor=(h=="" || h=="board")?Cursors.Default:Cursors.Hand;
                Invalidate();
            }
        }
        protected override void OnMouseLeave(EventArgs e) {hover="";Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(e.Button!=MouseButtons.Left) return;
            down=Logical(e.Location); pressed=Hit(down);Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if(e.Button!=MouseButtons.Left) return;
            PointF p=Logical(e.Location);
            DragTo(p);
            string action=pressed; pressed="";
            if(action=="plot" && replay!=null) PickChart(p);
            else if(action!="" && action!="board" && action==Hit(p)) Act(action);
            Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if(replay!=null) Act(e.Delta>0?"prior":"later");
            else if(showingHistory) Act(e.Delta>0?"prev":"next");
        }
    }
}
