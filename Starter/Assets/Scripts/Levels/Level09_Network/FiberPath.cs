using System;
using System.Collections.Generic;
using System.Numerics;

namespace MingChuan.Level09_Network
{
/// 軌道上一個點的位置與方向。right 是右邊那條光纖的方向，up 是小熊頭頂的方向。
public struct Spot { public Vector3 p, right, up, fwd; public Vector3 At(float x,float y) => p+right*x+up*y; }

/// 光纖的中心線：一段一段接起來的立體曲線。座標和 Unity 一樣，x 向右、y 向上、z 向前。純 C#，證明程式也用這一份。
public sealed class FiberPath
{
    public const float Step=.5f;
    const float Rad=MathF.PI/180;
    readonly List<Vector3> pos=new();
    readonly List<Quaternion> rot=new();
    public readonly float From;
    float yaw, pitch, bank;          // 度。pitch 往上為正，bank 往右傾為正
    Vector3 at;

    /// 平穩路線：不翻轉，彎道只微微內傾。只影響看起來的樣子，長度與轉彎都不變。
    readonly bool calm;
    float Lean(float a) => !calm?a:MathF.Abs(a)>=360?0:Math.Clamp(a*.3f,-8,8);

    public FiberPath(float from,Vector3 start,bool calm=false) { this.calm=calm; From=from; at=start; Put(Turned(0,0,0)); }
    public float End => From+(pos.Count-1)*Step;
    public Vector3 Tip => at;

    static Quaternion Turned(float yaw,float pitch,float bank) =>
        Quaternion.CreateFromAxisAngle(Vector3.UnitY,yaw*Rad)*Quaternion.CreateFromAxisAngle(Vector3.UnitX,-pitch*Rad)*Quaternion.CreateFromAxisAngle(Vector3.UnitZ,-bank*Rad);
    void Put(Quaternion q) { if(rot.Count>0 && Quaternion.Dot(rot[^1],q)<0) q=Quaternion.Negate(q); pos.Add(at); rot.Add(q); }
    /// 頭尾各四分之一慢慢轉進轉出，中間固定彎度。
    static float Ease(float u) { const float r=.25f; float k=1/(1-r); return u<r?k*u*u/(2*r):u>1-r?1-k*(1-u)*(1-u)/(2*r):k*(u-r/2); }
    static float Hump(float u) { float k=Math.Clamp(Math.Min(u,1-u)/.28f,0,1); return k*k*(3-2*k); }

    /// 走 len 公尺：轉 turn 度（右正左負），坡度變成 climb，傾斜變成 tilt，lean 是轉彎途中暫時的內傾。
    public FiberPath Go(float len,float turn=0,float climb=0,float lean=0,float tilt=0)
    {
        lean=Lean(lean); tilt=Lean(tilt);
        int n=(int)MathF.Round(len/Step);
        float y0=yaw, p0=pitch, b0=bank;
        for(int i=1;i<=n;i++)
        {
            float m=Ease((i-.5f)/n), w=Ease(i/(float)n);
            at+=Vector3.Transform(Vector3.UnitZ,Turned(y0+turn*m,p0+(climb-p0)*m,0))*Step;
            Put(Turned(y0+turn*w,p0+(climb-p0)*w,b0+(tilt-b0)*w+lean*Hump(i/(float)n)));
        }
        yaw=y0+turn; pitch=climb; bank=tilt%360;      // 轉完整整一圈等於沒有傾斜
        return this;
    }

    /// 固定彎度的圓弧，給核心周圍跑不完的環道用。
    public void Arc(float len,float turn)
    {
        int n=(int)MathF.Round(len/Step);
        for(int i=1;i<=n;i++)
        {
            at+=Vector3.Transform(Vector3.UnitZ,Turned(yaw+turn*(i-.5f)/n,pitch,0))*Step;
            Put(Turned(yaw+turn*i/n,pitch,bank));
        }
        yaw+=turn;
    }

    /// 直立的大迴圈。先偏一點方向再翻一整圈，出口才會落在入口旁邊。
    public FiberPath Loop(float len,float skew)
    {
        // 平穩路線改走一座一樣長的緩坡
        if(calm) { float q=(len+48)/4; return Go(q,0,8).Go(q).Go(q,0,-8).Go(q); }
        Go(24,skew);
        var axis=Vector3.Transform(Vector3.UnitX,Turned(yaw-skew,0,0));
        var q0=Turned(yaw,0,0);
        int n=(int)MathF.Round(len/Step);
        for(int i=1;i<=n;i++)
        {
            at+=Vector3.Transform(Vector3.UnitZ,Quaternion.CreateFromAxisAngle(axis,-2*MathF.PI*Ease((i-.5f)/n))*q0)*Step;
            Put(Quaternion.CreateFromAxisAngle(axis,-2*MathF.PI*Ease(i/(float)n))*q0);
        }
        return Go(24,-skew);
    }

    /// 從一點順順地接到另一點，做捷徑用。
    public static FiberPath Span(Spot a,Spot b)
    {
        float far=Vector3.Distance(a.p,b.p);
        Vector3 At(float t) { float t2=t*t, t3=t2*t; return a.p*(2*t3-3*t2+1)+a.fwd*far*(t3-2*t2+t)+b.p*(3*t2-2*t3)+b.fwd*far*(t3-t2); }
        var path=new FiberPath(0,a.p);
        path.pos.Clear(); path.rot.Clear();
        const int N=4000;
        Vector3 last=a.p; float gone=0, next=0;
        for(int i=0;i<=N;i++)
        {
            var p=At(i/(float)N);
            gone+=Vector3.Distance(p,last);
            if(gone>=next)
            {
                var f=Vector3.Normalize(At(MathF.Min(1,i/(float)N+.002f))-At(MathF.Max(0,i/(float)N-.002f)));
                path.at=p;
                path.Put(Turned(MathF.Atan2(f.X,f.Z)/Rad,MathF.Asin(f.Y)/Rad,0));
                next+=Step;
            }
            last=p;
        }
        return path;
    }

    public Spot Eval(float s)
    {
        float k=(s-From)/Step;
        int n=pos.Count-1, i=(int)MathF.Floor(Math.Clamp(k,0,n));
        if(i>=n) i=Math.Max(0,n-1);
        float t=Math.Clamp(k-i,0,1);
        var q=Quaternion.Normalize(Quaternion.Lerp(rot[i],rot[Math.Min(n,i+1)],t));
        var spot=new Spot{p=Vector3.Lerp(pos[i],pos[Math.Min(n,i+1)],t),right=Vector3.Transform(Vector3.UnitX,q),up=Vector3.Transform(Vector3.UnitY,q),fwd=Vector3.Transform(Vector3.UnitZ,q)};
        if(k<0) spot.p+=spot.fwd*(k*Step); else if(k>n) spot.p+=spot.fwd*((k-n)*Step);
        return spot;
    }

    public static Spot Mix(Spot a,Spot b,float t)
    {
        var f=Vector3.Normalize(Vector3.Lerp(a.fwd,b.fwd,t));
        var r=Vector3.Lerp(a.right,b.right,t);
        r=Vector3.Normalize(r-f*Vector3.Dot(r,f));
        return new Spot{p=Vector3.Lerp(a.p,b.p,t),fwd=f,right=r,up=Vector3.Cross(f,r)};
    }
}
}
