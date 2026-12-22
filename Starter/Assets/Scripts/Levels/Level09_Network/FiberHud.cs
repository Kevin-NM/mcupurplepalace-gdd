using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level09_Network
{
/// 介面都貼在畫面邊緣：左上護盾、右上傳輸速率、頂端細進度條、右下相位。中間留給賽道。
internal sealed class FiberHud : MonoBehaviour
{
    internal StageHud hud;
    readonly Image[] shields=new Image[4];
    Image bar, fill, dot, phasePlate, phaseIcon;
    readonly Image[] ticks=new Image[4];
    TMP_Text rate, rateLabel, phaseName, combo, pop, badge;
    float popAge=9, popLife=1, shieldPulse;
    int lastShields=4;
    static readonly Color ink=new(.03f,.04f,.11f,.82f), cream=new(.94f,.97f,1);
    const float BarW=460;

    internal void Build()
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(ink,cream,"A / D 切道　空白鍵 跳躍　左鍵或 Shift 切換相位　R 從檢查點重來　Esc 暫停");
        hud.shoutHeight=170;
        var plate=hud.Picture("LibCard",null,new(0,1),new(112,-38),new(196,52),ink);
        for(int i=0;i<4;i++) shields[i]=hud.Picture("LibHexOn",plate.transform,Vector2.one*.5f,new(-66+i*44,0),new(36,36),Color.white);
        combo=hud.Text("",null,new(0,1),new(112,-80),new(200,24),16,cream);
        StageHud.Drop(combo,2);
        var r=hud.Picture("LibCard",null,new(1,1),new(-104,-40),new(180,58),ink);
        rateLabel=hud.Text("傳輸速率",r.transform,Vector2.one*.5f,new(0,14),new(170,20),13,new Color(.7f,.82f,1));
        rate=hud.Text("",r.transform,Vector2.one*.5f,new(0,-8),new(170,30),24,cream);
        rate.fontStyle=FontStyles.Bold;
        badge=hud.Text("",null,new(1,1),new(-150,-84),new(280,22),14,cream,TextAlignmentOptions.Right);
        StageHud.Drop(badge,2);
        bar=hud.Picture("LibCard",null,new(.5f,1),new(0,-16),new(BarW+8,12),ink);
        fill=hud.Picture("LibCard",bar.transform,new(0,.5f),new(4,0),new(0,6),new Color(.35f,.9f,1));
        fill.rectTransform.pivot=new(0,.5f);
        float[] at={300,860,1400,1840};
        for(int i=0;i<4;i++) ticks[i]=hud.Picture("LibCard",bar.transform,new(0,.5f),new(4+BarW*at[i]/FiberCourse.CoreZ,0),new(3,12),new Color(1,1,1,.55f));
        dot=hud.Picture("LibHexOn",bar.transform,new(0,.5f),new(4,0),new(18,18),Color.white);
        phasePlate=hud.Picture("LibCard",null,new(1,0),new(-108,98),new(184,54),ink);
        phaseIcon=hud.Picture("LibPhase",phasePlate.transform,new(0,.5f),new(30,0),new(34,34),FiberWorld.Cyan);
        phaseName=hud.Text("",phasePlate.transform,Vector2.one*.5f,new(18,0),new(130,40),20,cream);
        pop=hud.Text("",null,Vector2.one*.5f,new(0,200),new(900,70),46,Color.white);
        pop.fontStyle=FontStyles.Bold|FontStyles.Italic;
        StageHud.Drop(pop,4);
    }

    internal void Badge(string text) => badge.text=text;
    internal void Pop(string text,Color color,float seconds=.8f) { pop.text=text; pop.color=color; popAge=0; popLife=seconds; }

    internal void Show(int shield,float speed,float progress,int phase,int bits,bool visible,float dt)
    {
        float t=Time.time;
        if(shield<lastShields) shieldPulse=1;
        lastShields=shield;
        shieldPulse=Mathf.MoveTowards(shieldPulse,0,dt*2);
        for(int i=0;i<4;i++)
        {
            bool on=i<shield;
            shields[i].sprite=hud.Icon(on?"LibHexOn":"LibHexOff");
            shields[i].color=on?(shield==1?new Color(1,.45f+.3f*Mathf.Sin(t*10),.35f):new Color(.45f,.95f,1)):new Color(1,1,1,.30f);
            shields[i].rectTransform.localScale=Vector3.one*(i==shield?1+.4f*shieldPulse:1);
        }
        rate.text=$"{speed/10:0.0} <size=60%>Gbps</size>";
        rate.color=speed>26?new Color(1,.85f,.45f):cream;
        float k=Mathf.Clamp01(progress/FiberCourse.CoreZ);
        fill.rectTransform.sizeDelta=new(BarW*k,6);
        dot.rectTransform.anchoredPosition=new(4+BarW*k,0);
        var c=FiberWorld.Phase(phase);
        var soft=new Color(Mathf.Min(1,c.r),Mathf.Min(1,c.g),Mathf.Min(1,c.b));
        dot.color=soft;
        phaseIcon.color=soft;
        phaseIcon.rectTransform.localRotation=Quaternion.Euler(0,0,phase==0?0:180);
        phaseName.text=phase==0?"青色相位":"橘色相位";
        phaseName.color=soft;
        combo.text=bits>0?$"光點 × {bits}":"";
        popAge+=dt;
        float s=popAge<.1f?Mathf.Lerp(1.6f,.95f,popAge/.1f):Mathf.Lerp(.95f,1,(popAge-.1f)*8);
        pop.rectTransform.localScale=Vector3.one*s;
        pop.alpha=Mathf.Clamp01((popLife-popAge)*5);
        SetVisible(visible);
        hud.Tick(dt);
    }

    bool shownState=true;
    void SetVisible(bool on)
    {
        if(on==shownState) return;
        shownState=on;
        foreach(var g in new Graphic[]{bar,phasePlate,shields[0].transform.parent.GetComponent<Image>(),rate.transform.parent.GetComponent<Image>()}) g.gameObject.SetActive(on);
        combo.gameObject.SetActive(on);
    }
}
}
