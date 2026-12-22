using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace MingChuan.Level15_Stop
{
/// 滑鼠按下的真正時間。
/// Windows 的滑鼠訊息要等遊戲跑到下一格才被取走，Input System 蓋的時間最多會晚一整格；
/// 這裡另開一條執行緒，約每毫秒看一次按鍵，只負責補上時間。有沒有按、按了哪一個，仍由 Input System 決定。
internal sealed class StopFinger : IDisposable
{
    const int Size=32; const double Reach=.13;
    readonly double[,] down=new double[2,Size]; readonly int[] wrote=new int[2], used=new int[2]; readonly object gate=new(); volatile bool running; Thread thread;
    internal int matched;

    internal void Start()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        running=true; thread=new Thread(Watch) { IsBackground=true, Name="StopFinger", Priority=ThreadPriority.AboveNormal }; thread.Start();
#endif
    }
    public void Dispose() { running=false; thread?.Join(100); thread=null; }

    /// 找出這次按下對應的真正時間；seen 與 zero 都用 realtimeSinceStartup 的刻度，找不到就照舊。
    internal double Exact(int button,double seen,double zero)
    {
        lock(gate)
        {
            while(used[button]<wrote[button])
            {
                double t=down[button,used[button]%Size]+zero; if(t>seen+.003) return seen; used[button]++;
                if(t>=seen-Reach) { matched++; return Math.Min(t,seen); }
            }
        }
        return seen;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    void Watch()
    {
        timeBeginPeriod(1); var was=new[]{true,true};
        try { while(running) { for(int b=0;b<2;b++) { bool now=(GetAsyncKeyState(b+1)&0x8000)!=0; if(now && !was[b]) lock(gate) { down[b,wrote[b]%Size]=StopPulse.Watch; wrote[b]++; if(wrote[b]-used[b]>Size) used[b]=wrote[b]-Size; } was[b]=now; } Thread.Sleep(1); } }
        finally { timeEndPeriod(1); }
    }
#endif
}
}
