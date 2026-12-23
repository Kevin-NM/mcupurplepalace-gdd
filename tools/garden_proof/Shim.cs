// The few engine types the level 14 rules touch (numbers only), so the same source files run here without Unity.
using System;
namespace UnityEngine
{
public struct Vector2 { public float x,y; public Vector2(float a,float b) { x=a; y=b; } public float sqrMagnitude => x*x+y*y; public float magnitude => MathF.Sqrt(sqrMagnitude); public static Vector2 zero => new(0,0); }
public struct Vector3
{
    public float x,y,z; public Vector3(float a,float b,float c) { x=a; y=b; z=c; }
    public static Vector3 zero => new(0,0,0); public static Vector3 up => new(0,1,0); public static Vector3 right => new(1,0,0); public static Vector3 forward => new(0,0,1);
    public float sqrMagnitude => x*x+y*y+z*z; public float magnitude => MathF.Sqrt(sqrMagnitude); public Vector3 normalized { get { float m=magnitude; return m>1e-5f?this/m:zero; } }
    public static Vector3 operator+(Vector3 a,Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z); public static Vector3 operator-(Vector3 a,Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z); public static Vector3 operator-(Vector3 a) => new(-a.x,-a.y,-a.z);
    public static Vector3 operator*(Vector3 a,float k) => new(a.x*k,a.y*k,a.z*k); public static Vector3 operator*(float k,Vector3 a) => a*k; public static Vector3 operator/(Vector3 a,float k) => new(a.x/k,a.y/k,a.z/k);
    public static float Dot(Vector3 a,Vector3 b) => a.x*b.x+a.y*b.y+a.z*b.z; public static float Distance(Vector3 a,Vector3 b) => (a-b).magnitude; public static Vector3 Lerp(Vector3 a,Vector3 b,float t) => a+(b-a)*Mathf.Clamp01(t);
    public static Vector3 ClampMagnitude(Vector3 v,float m) => v.sqrMagnitude>m*m?v.normalized*m:v; public override string ToString() => $"({x:F2},{y:F2},{z:F2})";
}
public struct Quaternion { float s,c; public static Quaternion Euler(float x,float y,float z) { if(x!=0 || z!=0) throw new NotSupportedException(); return new Quaternion{s=MathF.Sin(y*Mathf.Deg2Rad),c=MathF.Cos(y*Mathf.Deg2Rad)}; } public static Vector3 operator*(Quaternion q,Vector3 v) => new(v.x*q.c+v.z*q.s,v.y,-v.x*q.s+v.z*q.c); }
public static class Mathf
{
    public const float PI=MathF.PI, Deg2Rad=PI/180, Rad2Deg=180/PI; public static float Sqrt(float v) => MathF.Sqrt(v); public static float Sin(float v) => MathF.Sin(v); public static float Cos(float v) => MathF.Cos(v); public static float Atan2(float a,float b) => MathF.Atan2(a,b); public static float Exp(float v) => MathF.Exp(v); public static float Pow(float a,float b) => MathF.Pow(a,b); public static float Abs(float v) => MathF.Abs(v); public static float Sign(float v) => v>=0?1:-1; public static int FloorToInt(float v) => (int)MathF.Floor(v); public static int RoundToInt(float v) => (int)MathF.Round(v); public static int Abs(int v) => Math.Abs(v);
    public static float Max(float a,float b) => a>b?a:b; public static float Max(params float[] v) { float m=v[0]; foreach(var x in v) if(x>m) m=x; return m; } public static int Max(int a,int b) => a>b?a:b; public static float Min(float a,float b) => a<b?a:b; public static int Min(int a,int b) => a<b?a:b;
    public static float Clamp(float v,float a,float b) => v<a?a:v>b?b:v; public static int Clamp(int v,int a,int b) => v<a?a:v>b?b:v; public static float Clamp01(float v) => Clamp(v,0,1); public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t); public static float MoveTowards(float a,float b,float d) => Abs(b-a)<=d?b:a+Sign(b-a)*d;
    public static float DeltaAngle(float a,float b) { float d=(b-a)%360; if(d<0) d+=360; return d>180?d-360:d; }
}
}
