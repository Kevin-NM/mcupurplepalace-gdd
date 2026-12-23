using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 一小塊留在別的季節的地方。
internal sealed class Bubble { internal V at; internal float r; internal int season; }

/// 換季是一道從玩家腳下往外跑的波。著色器和碰撞都問同一個問題：這個點現在是什麼季節？
/// 只有數字，不碰引擎；GardenStage 每格把這些值交給著色器。
internal sealed class SeasonClock
{
    internal const int Spring=0, Summer=1, Autumn=2, Winter=3, All=4;
    internal static readonly string[] Names={"春","夏","秋","冬"};
    internal static readonly V Heart=new(0,0,6);     // 結尾四季同在時，四塊的交界
    internal const float Pace=36;                    // 波後動畫換算秒數用的速度
    internal int from=Winter, to=Winter;
    internal V centre;
    internal float age=9, wind=1;
    internal bool still=true;
    internal readonly Bubble lamp=new();             // 季節燈籠（溫室那盞也是它）

    internal float Radius => still?9999:2+30*age+14*age*age;
    internal void Begin(int season,V at) { from=to; to=season; centre=at; age=0; still=false; }
    internal void Tick(float dt) { if(still) return; age+=dt; if(Radius>190) { from=to; still=true; } }
    internal static int Quarter(V p) => p.z<Heart.z?(p.x<0?Spring:Summer):(p.x<0?Winter:Autumn);
    internal bool Passed(V p) => still || Radius>V.Distance(p,centre);
    internal bool Lit(V p) => lamp.r>.01f && (p-lamp.at).sqrMagnitude<lamp.r*lamp.r;
    internal int At(V p) { if(Lit(p)) return lamp.season; int s=Passed(p)?to:from; return s==All?Quarter(p):s; }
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
