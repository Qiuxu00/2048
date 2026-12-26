using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace Heguang
{
    // Compiled only into the interactive preview, alongside src/*.cs.
    public partial class Window
    {
        void LabPreview(bool echo)
        {
            ResetMode(false);
            if(!echo){Act("lab");return;}
            seenIntro=true;
            var sample=new Game(new Random(81),()=>0,0);
            sample.ConfigureLab(new LabOptions{Mugen=true,Invisible=1,Echo=true});
            for(int i=0;i<19;i++)
            {
                for(int k=0;k<4;k++)
                    if(sample.Move((Dir)((i+k)%4))) break;
            }
            game=sample;
            SyncGarden(false);Invalidate();
        }
        void Sample(int key)
        {
            LoadPreview(true);
            if(key==7) {Act("mode");return;}
            ulong board=key==9?Core.B(2,4,2,4,4,2,4,2,2,4,2,4,4,2,1024,1024):Core.B(2048,2048,128,64,8,4,2);
            game=new Game(new Core.First(),()=>watch.ElapsedMilliseconds,board);
            game.ToggleInfinity();game.ToggleUndo();
            Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,key==9?0:1},game.Generated,12);
            SyncGarden(false);
            if(key==10)
                for(int i=0;i<3;i++) birds.Add(new Bird(sky,watch.ElapsedMilliseconds-i*700));
            if(key==12)
            {
                birds.Add(new Bird(sky,watch.ElapsedMilliseconds,true));
                nextBird=watch.ElapsedMilliseconds+4500;
            }
            if(key==11) Act("assistant");
            Invalidate();
        }
        void LoadPreview(bool win)
        {
            StartGame();
            ulong board=win?Core.B(1024,1024,64,32, 4,8,16,2, 2,4,8,0, 0,2,0,0):Core.NearLoss;
            var check=Core.Make(board);
            if(!check.Move(Dir.Left) || check.State!=(win?Result.Won:Result.Lost))
                throw new InvalidOperationException("Preview requires a one-move ending.");
            var clock=Stopwatch.StartNew();
            game=new Game(new Core.First(),()=>clock.ElapsedMilliseconds,board);
            game.ToggleUndo();
            Array.Copy(new[]{0,900,512,256,128,64,32,16,8,4,2,0},game.Generated,12);
            SyncGarden(false);
            Invalidate();
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".csv");
            using(var preview=new Window(new History(path,()=>DateTime.UtcNow)))
            {
                preview.Text="2048  |  F3 Lab   F4 Echo   F5 Win   F6 Loss   F7 Infinity   F8 4096   F9 Last move   F10 Birds   F11 AI   F12 Giant";
                preview.LoadPreview(true);
                preview.KeyDown+=delegate(object sender,KeyEventArgs e)
                {
                    if(e.KeyCode==Keys.F3 || e.KeyCode==Keys.F4)
                    {
                        preview.LabPreview(e.KeyCode==Keys.F4);
                        e.SuppressKeyPress=true;
                    }
                    if(e.KeyCode>=Keys.F7 && e.KeyCode<=Keys.F12)
                    {
                        preview.Sample(e.KeyCode-Keys.F1+1);
                        e.SuppressKeyPress=true;
                    }
                    if(e.KeyCode==Keys.F5 || e.KeyCode==Keys.F6)
                    {
                        preview.LoadPreview(e.KeyCode==Keys.F5);
                        e.SuppressKeyPress=true;
                    }
                };
                Application.Run(preview);
            }
        }
    }
}
