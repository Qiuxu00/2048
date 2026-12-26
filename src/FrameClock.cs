using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace Game2048
{
    // Frame deadlines are independent of the low-priority WinForms maintenance timer.
    // The worker only requests a paint. The UI thread owns all game and graphics state.
    sealed class FrameClock : IDisposable
    {
        [DllImport("kernel32.dll",EntryPoint="CreateWaitableTimerExW",ExactSpelling=true)]
        static extern SafeWaitHandle CreateTimer(IntPtr security,IntPtr name,uint flags,uint access);
        [DllImport("kernel32.dll")]
        static extern bool SetWaitableTimer(SafeWaitHandle handle,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);

        const uint HighResolution=2,ModifyAndWait=0x100002;
        readonly Window owner;
        readonly MethodInvoker request;
        readonly ManualResetEvent enabled=new ManualResetEvent(false);
        readonly EventWaitHandle alarm=new EventWaitHandle(false,EventResetMode.AutoReset);
        readonly Thread worker;
        volatile bool stopping,failed;
        int pending;
        internal bool Available {get {return worker!=null && !failed;}}
        public FrameClock(Window window)
        {
            owner=window;
            request=delegate
            {
                Interlocked.Exchange(ref pending,0);
                if(!stopping && enabled.WaitOne(0)) owner.OnFrameDeadline();
            };
            SafeWaitHandle handle;
            try {handle=CreateTimer(IntPtr.Zero,IntPtr.Zero,HighResolution,ModifyAndWait);}
            catch(EntryPointNotFoundException){return;}
            if(handle.IsInvalid){handle.Dispose();return;}
            alarm.SafeWaitHandle=handle;
            worker=new Thread(Tick){IsBackground=true,Name="2048 frame clock"};
            worker.Start();
        }
        public void Run(bool on)
        {
            if(on) enabled.Set();else enabled.Reset();
        }
        void Tick()
        {
            long period=Stopwatch.Frequency/60;
            while(true)
            {
                enabled.WaitOne();
                if(stopping) return;
                long next=Stopwatch.GetTimestamp();
                while(!stopping && enabled.WaitOne(0))
                {
                    long now=Stopwatch.GetTimestamp();
                    next+=period;
                    // Discard missed deadlines instead of queuing a burst of old frames.
                    if(next<=now) next=now+period;
                    long due=-Math.Max(1,(next-now)*10000000L/Stopwatch.Frequency);
                    if(!SetWaitableTimer(alarm.SafeWaitHandle,ref due,0,IntPtr.Zero,IntPtr.Zero,false))
                    {failed=true;return;}
                    alarm.WaitOne();
                    if(stopping || !enabled.WaitOne(0) || Interlocked.Exchange(ref pending,1)!=0) continue;
                    try {owner.BeginInvoke(request);}
                    catch(InvalidOperationException){Interlocked.Exchange(ref pending,0);}
                }
            }
        }
        public void Dispose()
        {
            if(stopping) return;
            stopping=true;
            enabled.Set();
            if(worker!=null) worker.Join();
            alarm.Dispose();enabled.Dispose();
        }
    }
}
