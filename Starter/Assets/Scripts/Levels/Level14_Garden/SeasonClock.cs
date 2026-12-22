using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 換季是一道從玩家腳下往外跑的波。著色器和碰撞都問同一個問題：這個點現在是什麼季節？
internal sealed class SeasonClock
{
    internal const int Spring=0, Summer=1, Autumn=2, Winter=3, All=4;
    internal static readonly string[] Names={"春","夏","秋","冬"};
    internal static readonly V Heart=new(0,0,6);     // 結尾四季同在時，四塊的交界
    const float Pace=36;                             // 波後動畫換算秒數用的速度
    internal int from=Winter, to=Winter;
    internal V centre;
    internal float age=9, wind=1;
    internal bool still=true;
    readonly Transform level;
    internal SeasonClock(Transform level) { this.level=level; Push(); }

    internal float Radius => still?9999:2+30*age+14*age*age;
    internal void Begin(int season,V at) { from=to; to=season; centre=at; age=0; still=false; Push(); }
    internal void Tick(float dt)
    {
        if(!still) { age+=dt; if(Radius>130) { from=to; still=true; } }
        Push();
    }
    internal static int Quarter(V p) => p.z<Heart.z?(p.x<0?Spring:Summer):(p.x<0?Winter:Autumn);
    internal bool Passed(V p) => still || Radius>V.Distance(p,centre);
    internal int At(V p) { int s=Passed(p)?to:from; return s==All?Quarter(p):s; }

    void Push()
    {
        var c=level.TransformPoint(centre); var h=level.TransformPoint(Heart); var o=level.position;
        Shader.SetGlobalVector("_GardenWave",new Vector4(c.x,c.y,c.z,Radius));
        Shader.SetGlobalVector("_GardenTurn",new Vector4(from,to,Pace,0));
        Shader.SetGlobalVector("_GardenHeart",new Vector4(h.x,h.y,h.z,wind));
        Shader.SetGlobalVector("_GardenBase",o);
    }
}

/// 有彈性的數值：長出來會先過頭再彈回。
internal sealed class Bouncy
{
    internal float x, v;
    internal float Tick(float goal,float dt,float stiff=170,float damp=13)
    {
        for(int i=0;i<2;i++) { v+=((goal-x)*stiff-v*damp)*dt*.5f; x+=v*dt*.5f; }
        return x;
    }
}
}
