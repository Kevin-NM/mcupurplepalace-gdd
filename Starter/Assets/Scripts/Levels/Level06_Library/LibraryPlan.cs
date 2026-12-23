using System;

namespace MingChuan.Level06_Library
{
// LibraryWings.json 的樣子，由 tools/library_art/library_map.py 產生。LibraryPlan、LibrarySim、LibraryPilot 不碰 UnityEngine，遊戲、證明程式與測試共用同一份。
[Serializable] public sealed class WallData { public int room,gate,clear; public float x0,z0,x1,z1,h; }
[Serializable] public sealed class RugData { public float x0,z0,x1,z1; }
[Serializable] public sealed class DoorData { public string name; public int room,need; public float x,z,w,yaw; }
[Serializable] public sealed class SpotData { public int room,color,off,mark; public float x,y,z,yaw,w; }
[Serializable] public sealed class RowData { public float x; public float[] gaps; }
[Serializable] public sealed class FindData { public int row,side,mark; public float off; }
[Serializable] public sealed class StormData { public float wait; public int big; }
[Serializable] public sealed class PointData { public float x,y,z; }
[Serializable] public sealed class ListenerData { public string kind; public int room; public float yaw; public PointData[] path; }
[Serializable] public sealed class WingsPlan
{
    public float deep,caseWidth,gapWidth,rowThick;
    public WallData[] solids; public RugData[] rugs; public DoorData[] doors; public SpotData[] enter,panes,mirrors,flowers,dens,papers,plates;
    public RowData[] rows; public FindData[] finds; public int[] answers; public StormData[] storms; public SpotData moth,nightlamp,lamp; public ListenerData[] listeners;
}
/// LibraryLayout.json 裡規則用得到的部分，由 hall.py 產生。
[Serializable] public sealed class HallPlan { public WallData[] solids; public PointData[] papers,steps; }

public enum Hall { Main, Maze, Storm, Glass, Vault }
public enum Ground { Carpet, Wood, Creak, Tile, Stone, Paper }
public enum EarKind { Owl, Guard, Worm, Walker }
public enum Tome { Moon, Tide, Index, Storm, Glass, Dawn, None=-1 }
/// 晨曦之書的狀態。
public enum Prank { Hiding, Peeking, Fleeing, Dizzy, Caught }

/// 一步的操作。Use、Back、Toss 是「剛按下」，Hold 是 E 還按著。
public struct Pad { public float X,Z,Yaw,Pitch; public bool Sneak,Focus,Use,Back,Toss,Hold; }
/// 規則要畫面或音效做的事。
public struct Cue { public string name; public System.Numerics.Vector3 at; public float volume; }
/// 傳出去的一圈聲音。半徑就是聽得到的範圍，heard 是有沒有碰到耳朵。
public struct Ripple { public System.Numerics.Vector3 at; public float radius; public bool heard,decoy; }

public static class LibMath
{
    public const float Deg=MathF.PI/180;
    public static float Lerp(float a,float b,float t) => a+(b-a)*Math.Clamp(t,0,1);
    public static float Smooth(float t) { t=Math.Clamp(t,0,1); return t*t*(3-2*t); }
    public static float Toward(float a,float b,float s) => a<b?Math.Min(b,a+s):Math.Max(b,a-s);
    public static float Wrap(float a) { a%=360; return a>180?a-360:a<-180?a+360:a; }
    public static float Flat(System.Numerics.Vector3 a,System.Numerics.Vector3 b) { float x=a.X-b.X,z=a.Z-b.Z; return MathF.Sqrt(x*x+z*z); }
}
}
