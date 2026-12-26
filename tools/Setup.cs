using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Heguang 2048 Setup")]
[assembly: AssemblyCompany("Qiuxu00")]
[assembly: AssemblyProduct("Heguang 2048")]
[assembly: AssemblyVersion("1.0.0.0")]

class Setup
{
    const string Title="合光 2048";
    static readonly string[] Files={"2048.exe","2048.exe.sha256","install.ps1","LICENSE"};
    static string Quote(string path){return "\""+path+"\"";}

    // Run the same installer as the portable package, without a network request.
    [STAThread] static int Main(string[] args)
    {
        bool quiet=args.Length==1 && args[0]=="--quiet";
        bool test=args.Length==1 && args[0]=="--self-test";
        if(args.Length!=0 && !quiet && !test) return 2;
        string work=Path.Combine(Path.GetTempPath(),"Heguang2048-"+Guid.NewGuid().ToString("N"));
        try
        {
            if(!quiet && !test && MessageBox.Show("安装或更新合光 2048，并在桌面创建快捷方式？\n\n仅为当前用户安装。请先关闭正在运行的游戏。",Title,
                MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK) return 0;
            Directory.CreateDirectory(work);
            try
            {
                foreach(string file in Files)
                    using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
                    using(var output=new FileStream(Path.Combine(work,file),FileMode.CreateNew,FileAccess.Write))
                        resource.CopyTo(output);
                string target=Path.Combine(work,"Program"),desktop=Path.Combine(work,"Desktop");
                string options="";
                if(test)
                {
                    Directory.CreateDirectory(desktop);
                    options=" -Directory "+Quote(target)+" -Desktop "+Quote(desktop);
                }
                Run(Path.Combine(work,"install.ps1"),options);
                if(test)
                {
                    if(!File.Exists(Path.Combine(target,"2048.exe")) || !File.Exists(Path.Combine(desktop,"Heguang 2048.lnk"))) return 3;
                    Run(Path.Combine(target,"uninstall.ps1")," -Desktop "+Quote(desktop));
                    if(Directory.Exists(target)) return 4;
                    Directory.Delete(desktop);
                }
            }
            finally
            {
                foreach(string file in Files) File.Delete(Path.Combine(work,file));
                if(Directory.GetFileSystemEntries(work).Length==0) Directory.Delete(work);
            }
            if(!quiet && !test) MessageBox.Show("安装完成。双击桌面的 Heguang 2048 即可开始。",Title);
            return 0;
        }
        catch(Exception ex)
        {
            if(!quiet && !test) MessageBox.Show("安装未完成。\n"+ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);
            else Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
    static void Run(string script,string options)
    {
        var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "+Quote(script)+options)
            {UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
        using(var p=Process.Start(start))
        {
            string error=p.StandardError.ReadToEnd();
            p.WaitForExit();
            if(p.ExitCode!=0) throw new IOException(error);
        }
    }
}
