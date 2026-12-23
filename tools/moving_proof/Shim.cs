// The few engine types the level 13 rules touch (numbers only), so the same source files run here without Unity.
using System;
namespace UnityEngine
{
public struct Vector2 { public float x,y; public Vector2(float a,float b) { x=a; y=b; } }
public struct Color { public float r,g,b,a; public Color(float x,float y,float z,float w=1) { r=x; g=y; b=z; a=w; } public static Color white => new(1,1,1); public static Color gray => new(.5f,.5f,.5f); }
public struct Vector3
{
    public float x,y,z; public Vector3(float a,float b,float c) { x=a; y=b; z=c; }
    public static Vector3 up => new(0,1,0);
    public static Vector3 operator+(Vector3 a,Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z); public static Vector3 operator*(float k,Vector3 a) => new(a.x*k,a.y*k,a.z*k);
    public static Vector3 Cross(Vector3 a,Vector3 b) => new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
}
public struct Vector3Int : IEquatable<Vector3Int>
{
    public int x,y,z; public Vector3Int(int a,int b,int c) { x=a; y=b; z=c; }
    public static Vector3Int zero => new(0,0,0); public static Vector3Int one => new(1,1,1); public static Vector3Int up => new(0,1,0); public static Vector3Int down => new(0,-1,0);
    public static Vector3Int Min(Vector3Int a,Vector3Int b) => new(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Min(a.z,b.z)); public static Vector3Int Max(Vector3Int a,Vector3Int b) => new(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));
    public static Vector3Int operator+(Vector3Int a,Vector3Int b) => new(a.x+b.x,a.y+b.y,a.z+b.z); public static Vector3Int operator-(Vector3Int a,Vector3Int b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
    public static bool operator==(Vector3Int a,Vector3Int b) => a.x==b.x && a.y==b.y && a.z==b.z; public static bool operator!=(Vector3Int a,Vector3Int b) => !(a==b);
    public static implicit operator Vector3(Vector3Int v) => new(v.x,v.y,v.z); public static Vector3Int RoundToInt(Vector3 v) => new((int)MathF.Round(v.x),(int)MathF.Round(v.y),(int)MathF.Round(v.z));
    public bool Equals(Vector3Int o) => this==o; public override bool Equals(object o) => o is Vector3Int v && v==this; public override int GetHashCode() => x*73856093^y*19349663^z*83492791; public override string ToString() => $"({x}, {y}, {z})";
}
public struct Quaternion
{
    public float x,y,z,w; public Quaternion(float a,float b,float c,float d) { x=a; y=b; z=c; w=d; } public static Quaternion identity => new(0,0,0,1);
    static Quaternion Axis(int k,float deg) { float h=deg*MathF.PI/360, s=MathF.Sin(h), c=MathF.Cos(h); return k==0?new(s,0,0,c):k==1?new(0,s,0,c):new(0,0,s,c); }
    // Unity turns around z first, then x, then y
    public static Quaternion Euler(float a,float b,float c) => Axis(1,b)*Axis(0,a)*Axis(2,c);
    public static Quaternion operator*(Quaternion a,Quaternion b) => new(a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w,a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z);
    public static Vector3 operator*(Quaternion q,Vector3 v) { var u=new Vector3(q.x,q.y,q.z); var t=2*Vector3.Cross(u,v); return v+q.w*t+Vector3.Cross(u,t); }
}
}
