using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using System.Text;

public class Launch
{
    delegate bool Visit(IntPtr window,IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(int id,Visit visit,IntPtr p);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder text,int n);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window,uint msg,IntPtr w,IntPtr l);
    static IntPtr FindGame(Process p)
    {
        IntPtr main=IntPtr.Zero;
        p.Refresh();
        foreach(ProcessThread t in p.Threads)
        {
            EnumThreadWindows(t.Id,delegate(IntPtr win,IntPtr param){
                var title=new StringBuilder(128);
                GetWindowText(win,title,128);
                if(title.ToString()=="2048") main=win;
                return main==IntPtr.Zero;
            },IntPtr.Zero);
            if(main!=IntPtr.Zero) break;
        }
        return main;
    }
    public static int Main()
    {
        var path=Path.GetFullPath("build/portable/2048.exe");
        if(Directory.GetFiles(Path.GetDirectoryName(path)).Length!=1) return 1;
        var info=new ProcessStartInfo(path);
        info.WorkingDirectory=Path.GetDirectoryName(path);
        info.WindowStyle=ProcessWindowStyle.Hidden;
        info.UseShellExecute=true;
        using(var p=Process.Start(info))
        {
            p.WaitForInputIdle(5000);
            IntPtr win=IntPtr.Zero;
            for(int i=0;i<30 && !p.HasExited && win==IntPtr.Zero;i++)
            {Thread.Sleep(100);win=FindGame(p);}
            if(win==IntPtr.Zero) return 2;
            Console.WriteLine("PASS isolated EXE window initialized");
            PostMessage(win,0x100,(IntPtr)0x25,IntPtr.Zero);
            PostMessage(win,0x100,(IntPtr)0x27,IntPtr.Zero);
            Thread.Sleep(450);
            if(p.HasExited) return 3;
            PostMessage(win,0x10,IntPtr.Zero,IntPtr.Zero);
            if(!p.WaitForExit(5000) || p.ExitCode!=0) return 4;
            Console.WriteLine("PASS standalone process closed cleanly after input");
        }
        return 0;
    }
}
