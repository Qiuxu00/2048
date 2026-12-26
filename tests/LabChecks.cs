using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;
namespace Heguang
{
    public partial class Window
    {
        static void AssertLab(bool ok,string label)
        {
            if(!ok) throw new Exception(label);
        }
        static Game Setup(int seed,LabOptions o)
        {
            var a=new Game(new Random(seed),()=>{throw new Exception("Lab used clock");},0);
            a.ConfigureLab(o);
            return a;
        }
        static void Walk(Game a,int i)
        {
            for(int k=0;k<4;k++) if(a.Move((Dir)((i+k)%4))) return;
            throw new Exception("no legal direction");
        }
        static Game Ready(int count)
        {
            var a=Setup(81,new LabOptions{Mugen=true,Invisible=1,Echo=true});
            for(int i=0;i<count;i++) Walk(a,i);
            return a;
        }
        static void TestRules()
        {
            var sample=Core.Make(Core.B(2,4));
            var all=new LabOptions{Mugen=true,Invisible=2,Echo=true};
            sample.ConfigureLab(all);
            Core.Check(sample.Rank(1)==-1 && sample.MaxTile==2 && sample.Generated[2]==0,"replace larger, exclude symbol");
            sample.ConfigureLab(new LabOptions());
            Core.Check(sample.Rank(1)==2 && sample.MaxTile==4,"restore opening");
            int[] a={0,1,-1,1,0,0,0,0,0,0,0,0,0,0,0,0},dest=new int[16];
            Core.Check(Endless.Slide(a,Dir.Left,dest) && dest.Take(4).SequenceEqual(new[]{1,-1,1,0}),"Mugen separates pairs");
            var large=Core.Make(Core.B(32768,32768,32768,4));
            large.ConfigureLab(all);
            large.Move(Dir.Down);
            Core.Check(large.Cells().Count(v=>v==-1)==1 && large.MaxTile==32768,"wide rank and Mugen");
            for(int bits=0;bits<12;bits++)
            {
                bool mug=bits%2==1,echo=bits>=6;
                int invis=(bits/2)%3;
                var opt=new LabOptions{Mugen=mug,Echo=echo,Invisible=invis};
                var g=Setup(81,opt);
                g.ToggleTeaching();g.ToggleUndo();g.UseBot();g.ToggleInfinity();
                AssertLab(g.Infinity && !g.Practice && !g.UndoEnabled && !g.Teaching && g.Hidden==-1,"assists");
                for(int i=0;i<20;i++) Walk(g,i);
                g.ConfigureLab(new LabOptions());
                Core.Check(g.Options.Difficulty==(invis==1 ? 0.5 : invis)+(mug?2:0)+(echo?3:0) && g.Echoing==echo &&
                    g.Replay.Count==0 && g.Elapsed==0 && (g.Hidden>=0)==(invis!=0) &&
                    g.Cells().Count(v=>v==-1)==(mug?1:0),"options "+bits);
            }
            var hidden=Core.Make(Core.B(2,2));
            hidden.ConfigureLab(new LabOptions{Invisible=2});
            hidden.Move(Dir.Left);
            int slot=hidden.Hidden;
            Core.Check(slot==1 && hidden.Rank(0)==2 && !hidden.Move(Dir.Up) && hidden.Hidden==slot,"merge visible, invalid input preserves hidden");
            Core.Check(hidden.Delay(slot)==3 && hidden.Move(Dir.Down) && hidden.Delay(13)==2 &&
                hidden.Rank(13)==1 && hidden.Delay(0)==3,"II hidden to blue, next spawn hidden");
            Core.Check(hidden.Move(Dir.Up) && hidden.Delay(1)==1 && hidden.Delay(0)==2 &&
                hidden.Delay(2)==3 && !hidden.Move(Dir.Up) && hidden.Delay(1)==1,"II independent timers, wall freezes all");
            Core.Check(hidden.Move(Dir.Down) && hidden.Delay(13)==0 && hidden.Rank(13)==1,"II unlock after two blue moves");
            var still=Core.Make(Core.B(2,0,4));
            still.ConfigureLab(new LabOptions{Invisible=2});
            still.Concealment[0]=3;
            Core.Check(still.Move(Dir.Left) && still.Delay(0)==2,"stationary tile ages");
            foreach(Dir dir in new[]{Dir.Left,Dir.Right})
            {
                var pair=Core.Make(Core.B(2,2,4,4));
                pair.ConfigureLab(new LabOptions{Invisible=2});
                pair.Concealment[0]=1;pair.Concealment[1]=2;pair.Concealment[2]=3;
                int at=dir==Dir.Left?0:2;
                Core.Check(pair.Move(dir) && pair.Rank(at)==2 && pair.Delay(at)==1 &&
                    pair.Rank(at+1)==3 && pair.Delay(at+1)==0,"II two blues take max, known reveals "+dir);
            }
            var simple=Core.Make(Core.B(2,2));
            simple.ConfigureLab(new LabOptions{Invisible=1});
            Core.Check(simple.Move(Dir.Left) && simple.Delay(1)==1 && simple.Move(Dir.Down) &&
                simple.Delay(13)==0,"I reveals on next move");
            bool wall=false,echoEnd=false,end20=false,won20=false;
            for(int seed=1;seed<=150;seed++)
            {
                var g=Setup(seed,all);
                var rng=new Random(seed+2);
                var directions=new Dir[3];
                int count=0;
                while(g.Active && count<500)
                {
                    Dir d=(Dir)rng.Next(4);
                    if(!g.Move(d)) continue;
                    directions[count++%3]=d;
                    if(!g.Active){end20|=count%20==0;break;}
                    if(!g.Echoing) continue;
                    AssertLab(count%20==0 && !g.Move(Dir.Left),"echo input blocked");
                    for(int k=0;k<3 && g.Active;k++)
                    {
                        var expected=directions[(count-3+k)%3];
                        AssertLab(g.NextEcho==expected,"direction");
                        bool valid=Endless.Slide(g.Cells(),expected,dest);
                        int prev=g.Hidden;
                        var timers=(int[])g.Concealment.Clone();
                        AssertLab(g.RepeatDirection()==valid && g.EchoIndex==k+1,"slot");
                        if(!valid){wall=true;AssertLab(prev==g.Hidden && timers.SequenceEqual(g.Concealment),"wall revealed");}
                        else AssertLab(g.Delay(g.Spawned)==3 && g.Concealment.Count(v=>v==3)==1,"echo spawn timer");
                        if(valid) dest[g.Spawned]=g.Rank(g.Spawned);
                        AssertLab(dest.SequenceEqual(g.Cells()),"live replay");
                    }
                    if(!g.Active) echoEnd=true;
                    g.FinishEcho();
                    AssertLab(!g.Active || g.Remaining==20,"reset");
                }
            }
            Core.Check(wall && echoEnd && end20,"150 seeds: directions, wall, input lock and deaths");
            var win=Core.Make(Core.NearWin);
            win.ConfigureLab(new LabOptions{Echo=true});
            typeof(Game).GetProperty("Remaining").SetValue(win,1,null);
            win.Move(Dir.Left);
            won20=win.Reached && win.Echoing && win.Active;
            Core.Check(won20,"milestone during echo trigger");
        }
        static void TestRanks(string path)
        {
            DateTime now=DateTime.UtcNow;
            var h=new History(path,()=>now);
            for(int i=0;i<17;i++)
            {
                var g=Core.Make(Core.NearLoss);g.ConfigureLab(new LabOptions());
                g.Move(Dir.Left);
                AssertLab(g.State==Result.Lost,"fixture");
                h.Append(g);h.Append(g);
                AssertLab(h.LabRecords().Count==Math.Min(i+1,15),"duplicate save");
            }
            var high=Core.Make(Core.B(2,4,2,4,4,2,4,2,2,4,2,4,4,2,1024,1024));
            high.ConfigureLab(new LabOptions{Invisible=2,Echo=true});
            high.Move(Dir.Left);h.Append(high);
            now=now.AddYears(2);
            var best=h.LabRecords();
            Core.Check(high.State==Result.Won && best.Count==15 && best[0].LabScore==12288 &&
                h.Read().Count==0 && !File.Exists(path) && File.ReadAllLines(path+".lab").Length==15,"separate permanent top 15");
            Core.Check(new Entry{MaxTile=2048,Difficulty=7}.LabScore>new Entry{MaxTile=4096,Difficulty=1}.LabScore,"ranking formula");
            var half=Core.Make(Core.NearLoss);
            half.ConfigureLab(new LabOptions{Invisible=1});
            half.Move(Dir.Left);h.Append(half);
            best=h.LabRecords();
            Core.Check(best.Count==15 && best[0].LabScore==12288 && best[1].Difficulty==0.5 &&
                best[1].LabScore==24 && best[2].Difficulty==0,"half points persist alongside integer records");
        }
        void Shot(string name)
        {
            using(var b=Sheet(ClientSize.Width,ClientSize.Height))
            using(var c=Graphics.FromImage(b))
            {
                OnPaint(new PaintEventArgs(c,ClientRectangle));
                if(name=="echo")
                {
                    for(int i=90;i<520;i+=11)
                    {
                        Color p=b.GetPixel(i,143);
                        AssertLab(Math.Abs(p.R-p.B)<=1,"gray");
                    }
                }
                b.Save("build/lab-"+name+".png");
            }
        }
        void TestUi()
        {
            ClientSize=new Size(W,H);Shot("entry");
            AssertLab(hits.ContainsKey("lab"),"no lab entry");
            Act("assistant");Act("lab");
            MoveBoard(Dir.Left);
            Core.Check(intro && !game.Started && bot==0 && pendingBot==null,"entry cancels bot, locks input");
            introStart=watch.ElapsedMilliseconds-3100;Shot("intro");
            introStart=watch.ElapsedMilliseconds-3580;Shot("transition");
            TickLab(introStart+IntroHold+IntroFade);Act("classic");Act("lab");
            Core.Check(!intro && game.Lab,"intro once");
            Act("mugen");Act("invisible");Act("echo");Shot("options");
            Act("assistant");Act("teach");Act("undo");Act("review");
            Core.Check(bot==0 && !game.Teaching && !game.UndoEnabled && !review && !hits.ContainsKey("killer"),"lab controls");
            game=Ready(19);SyncGarden(false);Shot("one");
            for(int k=0;k<4 && !game.Echoing;k++) MoveBoard((Dir)k);
            long due=echoDue;
            Core.Check(game.Echoing && due==moved+250,"gray start");
            Shot("echo");Act("history");Shot("history");TickLab(due+5000);
            Core.Check(game.EchoIndex==0 && !hits.ContainsKey("rank"),"history pause");
            Act("back");due=echoDue;
            for(int k=0;k<3;k++)
            {
                TickLab(due+500*k-1);AssertLab(game.EchoIndex==k,"early");
                TickLab(due+500*k);AssertLab(game.EchoIndex==k+1,"late");
            }
            TickLab(due+1250);
            Core.Check(!game.Echoing && game.Remaining==20,"1500ms cycle");
            game=Ready(20);Act("reset");Act("new");TickLab(due+9000);
            Core.Check(game.Lab && !game.Started && game.Options.Difficulty==5.5 && !game.Echoing,"restart cancels echo");
            Act("invisible");
            for(int k=0;k<4 && !game.Started;k++) MoveBoard((Dir)k);
            moved=-10000;
            int hidden=game.Hidden;
            Core.Check(game.Options.Invisible==2 && hidden>=0,"II spawn tracked");
            foreach(int dpi in new[]{100,125,150})
            {
                ClientSize=new Size(W*dpi/100,H*dpi/100);
                using(var b=Sheet(ClientSize.Width,ClientSize.Height))
                using(var c=Graphics.FromImage(b))
                {
                    OnPaint(new PaintEventArgs(c,ClientRectangle));
                    int x=(int)(X(hidden)*ScaleFactor),y=(int)(Y(hidden)*ScaleFactor);
                    bool same=true;
                    for(int i=-40;i<=40;i+=2)
                    for(int j=-40;j<=40;j+=2)
                        if(b.GetPixel(x+i,y+j)!=playfield.GetPixel(x+i,y+j)) same=false;
                    Core.Check(same,"II matches empty background at "+dpi+"%");
                }
            }
            game=Core.Make(Core.B(2,2));
            game.ConfigureLab(new LabOptions{Invisible=2});
            MoveBoard(Dir.Left);MoveBoard(Dir.Down);
            Core.Check(tracks.Take(trackCount).Any(p=>p.To==13 && p.Rank==-2),"II moving spawn uses question mark");
            moved=-10000;Shot("blue");
            StartGame();
            Act("classic");Core.Check(!game.Lab && !game.Infinity,"return to classic");
        }
        [STAThread] static int Main()
        {
            try
            {
                string path=System.IO.Path.GetFullPath("build/lab-"+Guid.NewGuid()+".csv");
                TestRules();TestRanks(path);
                using(var w=new Window(new History(path,()=>DateTime.UtcNow))) w.TestUi();
                return 0;
            }
            catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
