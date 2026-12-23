using System;

namespace MingChuan.Level05_Gym
{
// GymLayout.json 的樣子，由 tools/library_art/gym_map.py 產生。GymMap、GymSim、GymPilot 不碰 UnityEngine，遊戲、證明程式與測試共用同一份。
[Serializable] public sealed class BlockData { public string skin; public float x,y,z,w,d,h,mx,my,mz,period,phase,power; public int mode,sec; public bool round,hard; }
[Serializable] public sealed class SpotData { public float x,y,z; public string how; }
[Serializable] public sealed class FlagData { public float x,y,z,yaw; public string name; }
[Serializable] public sealed class FoeData { public string kind; public float x,y,z,bx,bz,yaw,period,phase,speed,reach,r; }
[Serializable] public sealed class RingData { public float x,y,z,yaw,r; }
[Serializable] public sealed class FanData { public float x,z,y0,y1,r,v; }
[Serializable] public sealed class PoolData { public float x0,z0,x1,z1,y; }
[Serializable] public sealed class CamData { public float x,z,yaw,pitch,dist; }
[Serializable] public sealed class StepData { public string act; public float x,y,z,r; public int wait; }
[Serializable] public sealed class FinalData { public float x,y,z,r,from_x,to_x; }
[Serializable] public sealed class GymLayout { public BlockData[] blocks; public SpotData[] coins,stars,suits; public FlagData[] flags; public FoeData[] foes; public RingData[] bars,hoops; public FanData[] fans; public PoolData[] pools; public CamData[] cams; public StepData[] path; public FinalData final; }

/// 平台的種類，數字和 gym_map.py 的 MODE 相同。
public enum BlockMode { Still, Slide, Drawer, Crumble, Red, Blue, Sink, Spring, Bridge, Doomed, Board }
public enum FoeKind { Crab, Ball, Gun, Bull, Glove }

public static class GymMath
{
    public const float Pi=MathF.PI;
    /// size 的大小，配上 like 的正負號。Unity 的執行環境沒有 MathF.CopySign。
    public static float Signed(float size,float like) => like<0?-MathF.Abs(size):MathF.Abs(size);
    public static float Lerp(float a,float b,float t) => a+(b-a)*Math.Clamp(t,0,1);
    public static float Smooth(float t) { t=Math.Clamp(t,0,1); return t*t*(3-2*t); }
    public static float Toward(float a,float b,float s) => a<b?Math.Min(b,a+s):Math.Max(b,a-s);
    public static float Wrap(float a) { a%=360; return a>180?a-360:a<-180?a+360:a; }
    public static float Turn(float a,float b,float s) { float d=Wrap(b-a); return a+Math.Clamp(d,-s,s); }
}
}
