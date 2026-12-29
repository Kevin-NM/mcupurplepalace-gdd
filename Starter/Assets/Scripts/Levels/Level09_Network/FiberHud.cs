using MingChuan.CampusCore;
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
    readonly Image[] ticks=new Image[5];
    TMP_Text rate, rateLabel, phaseName, combo, pop, badge;
    float popAge=9, popLife=1, shieldPulse;
    Image foePlate, resultPlate; readonly Image[] hearts=new Image[3], plates=new Image[6]; TMP_Text foeName, foeHint, result, score;
    float foeShown, resultShown; bool inFight;
    int lastShields=4;
    static readonly Color ink=new(.03f,.04f,.11f,.82f), cream=new(.94f,.97f,1);
    const float BarW=460;

    internal void Build()
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(ink,cream,Thumbs.Say("A / D 切道　空白鍵 跳躍　左鍵或 Shift 切換相位　R 從檢查點重來　Esc 暫停",""));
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
        for(int i=0;i<5;i++) ticks[i]=hud.Picture("LibCard",bar.transform,new(0,.5f),new(4+BarW*FiberCourse.Zones[i+1]/FiberCourse.Arena,0),new(3,12),new Color(1,1,1,.55f));
        dot=hud.Picture("LibHexOn",bar.transform,new(0,.5f),new(4,0),new(18,18),Color.white);
        phasePlate=hud.Picture("LibCard",null,new(1,0),new(-108,98),new(184,54),ink);
        phaseIcon=hud.Picture("LibPhase",phasePlate.transform,new(0,.5f),new(30,0),new(34,34),FiberWorld.Cyan);
        phaseName=hud.Text("",phasePlate.transform,Vector2.one*.5f,new(18,0),new(130,40),20,cream);
        // 核心的血量：三顆心，下面六格是護甲
        foePlate=hud.Picture("LibCard",null,new(.5f,1),new(0,-40),new(430,62),new Color(.10f,.02f,.12f,.86f));
        foeName=hud.Text("防火牆核心",foePlate.transform,new(0,.5f),new(92,10),new(170,30),21,new Color(1,.72f,.62f)); foeName.fontStyle=FontStyles.Bold;
        for(int i=0;i<3;i++) hearts[i]=hud.Picture("LibHexOn",foePlate.transform,new(1,.5f),new(-148+i*50,8),new(38,38),Color.white);
        for(int i=0;i<6;i++) plates[i]=hud.Picture("LibCard",foePlate.transform,new(0,.5f),new(26+i*27,-17),new(22,7),Color.white);
        foeHint=hud.Text("",foePlate.transform,new(1,.5f),new(-98,-18),new(190,18),13,new Color(1,.86f,.80f));
        // 結算：深色底板，早晨的天空再亮也看得清楚
        resultPlate=hud.Picture("LibCard",null,new(.5f,1),new(0,-104),new(640,146),new Color(.03f,.05f,.15f,.90f));
        result=hud.Text("",resultPlate.transform,Vector2.one*.5f,new(0,24),new(620,80),58,new Color(1,.90f,.55f)); result.fontStyle=FontStyles.Bold; StageHud.Drop(result,4);
        score=hud.Text("",resultPlate.transform,Vector2.one*.5f,new(0,-42),new(620,36),23,cream);
        pop=hud.Text("",null,Vector2.one*.5f,new(0,200),new(900,70),46,Color.white);
        pop.fontStyle=FontStyles.Bold|FontStyles.Italic;
        StageHud.Drop(pop,4);
        if(Thumbs.On) Roomy(plate,r);
    }

    /// 觸控：相位牌變成右手的一顆大鍵，在「跳」的上面；其他字放大，左上讓給暫停鍵。位置從右下角量起。
    internal static readonly Vector2 JumpAt=new(112,116), PhaseAt=new(106,284); internal const float PhaseSize=140; internal bool phaseKey=true;
    void Roomy(Image plate,Image speed)
    {
        var e=Thumbs.Edge; plate.rectTransform.localScale=speed.rectTransform.localScale=Vector3.one*1.25f; plate.rectTransform.anchoredPosition=new(e.x+226,-46); combo.rectTransform.anchoredPosition=new(e.x+226,-96); combo.fontSize=21;
        speed.rectTransform.anchoredPosition=new(-e.z-126,-48); rateLabel.fontSize=15; badge.rectTransform.anchoredPosition=new(-e.z-156,-102); badge.fontSize=18; foePlate.rectTransform.localScale=Vector3.one*1.25f; foeHint.fontSize=15;
        var p=phasePlate.rectTransform; p.sizeDelta=Vector2.one*PhaseSize; p.anchoredPosition=new(-e.z-PhaseAt.x,e.y+PhaseAt.y); var i=phaseIcon.rectTransform; i.anchorMin=i.anchorMax=Vector2.one*.5f; i.anchoredPosition=new(0,16); i.sizeDelta=new(74,74);
        var n=phaseName.rectTransform; n.anchorMin=n.anchorMax=new(.5f,0); n.anchoredPosition=new(0,26); n.sizeDelta=new(130,30); phaseName.fontSize=22; phaseName.fontStyle=FontStyles.Bold;
    }

    /// 練習：只在練換色時留著相位的牌子。
    internal void Bare(bool phase) { SetVisible(false); bar.gameObject.SetActive(false); phasePlate.gameObject.SetActive(phase); }
    internal void Badge(string text) => badge.text=text;
    internal void Pop(string text,Color color,float seconds=.8f) { pop.text=text; pop.color=color; popAge=0; popLife=seconds; }

    internal void Result(string title,string text) { result.text=title; score.text=text; resultShown=.001f; }

    /// 核心戰的面板。hits 是已經撞到幾次，armour 是剩幾片護甲。
    internal void Foe(bool on,int hits,int armour,int color,string hint,float dt)
    {
        inFight=on;
        foeShown=Mathf.MoveTowards(foeShown,on?1:0,dt*3);
        foePlate.gameObject.SetActive(foeShown>0); foePlate.rectTransform.anchoredPosition=new(0,Mathf.Lerp(50,Thumbs.Pick(-40,-50),Mathf.SmoothStep(0,1,foeShown)));
        if(resultShown>0) resultShown=Mathf.MoveTowards(resultShown,1,dt*3.5f);
        resultPlate.gameObject.SetActive(resultShown>0); resultPlate.rectTransform.localScale=Vector3.one*(resultShown<1?Mathf.Lerp(.6f,1,1-(1-resultShown)*(1-resultShown)):1);
        if(!on) return;
        var c=FiberWorld.Phase(color); c=new Color(Mathf.Min(1,c.r),Mathf.Min(1,c.g),Mathf.Min(1,c.b));
        for(int i=0;i<3;i++) { bool alive=i<3-hits; hearts[i].sprite=hud.Icon(alive?"LibHexOn":"LibHexOff"); hearts[i].color=alive?new Color(1,.42f,.52f):new Color(1,1,1,.28f); }
        for(int i=0;i<6;i++) plates[i].color=i<armour?c:new Color(1,1,1,.16f);
        foeHint.text=hint;
    }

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
        float k=Mathf.Clamp01(progress/FiberCourse.Arena);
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
        SetVisible(visible); if(Thumbs.On) phasePlate.gameObject.SetActive(visible && phaseKey);
        bar.gameObject.SetActive(visible && !inFight);
        hud.Tick(dt);
    }

    bool shownState=true;
    void SetVisible(bool on)
    {
        if(on==shownState) return;
        shownState=on;
        foreach(var g in new Graphic[]{phasePlate,shields[0].transform.parent.GetComponent<Image>(),rate.transform.parent.GetComponent<Image>()}) g.gameObject.SetActive(on);
        combo.gameObject.SetActive(on);
    }
}
}
