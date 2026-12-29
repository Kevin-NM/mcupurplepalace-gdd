using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level14_Garden
{
/// 左上是帶回來的花瓣與花蕊，右上是押花與燈籠，下面一行提示。所有白字都墊著深色底，雪地上也讀得清楚。
internal sealed class GardenHud : MonoBehaviour
{
    internal static readonly Color Ink=new(.20f,.16f,.30f), Cream=new(1,.98f,.92f,.95f), Dark=new(.13f,.10f,.24f,.74f);
    internal static readonly Color[] Tone={new(1,.42f,.60f),new(.22f,.68f,.36f),new(.95f,.46f,.14f),new(.30f,.60f,.96f)}; static readonly Color Empty=new(.35f,.32f,.42f,.40f), Well=new(.20f,.16f,.30f,.10f);
    internal StageHud hud; Image card, side, lamp, lampRing, aim, blue, board, strip; readonly Image[] icon=new Image[7], ring=new Image[7]; readonly float[] pop=new float[7]; readonly int[] state=new int[7];
    TMP_Text big, small, keys, count, key; float titleAge=99, titleLife, wide, pressPop; bool shown; int pressed=-1, lampState=-2;
    static readonly float[] X={-154,-104,-54,-4,58,104,150};

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Cream,Ink,controls); foreach(var t in GetComponentsInChildren<TMP_Text>(true)) if(t.text==controls) keys=t;
        card=hud.Picture("LibCard",null,new(0,1),new(206,-44),new(372,58),Cream);
        for(int i=0;i<7;i++) { float s=i<4?44:38; ring[i]=hud.Picture("LibCard",card.transform,Vector2.one*.5f,new(X[i],0),new(s,s),Well); icon[i]=hud.Picture(i<4?"LibSeason"+i:"LibStamen",card.transform,Vector2.one*.5f,new(X[i],0),new(s-8,s-8),Empty); }
        hud.Picture("LibCard",card.transform,Vector2.one*.5f,new(27,0),new(3,34),new Color(.20f,.16f,.30f,.18f));
        side=hud.Picture("LibCard",null,new(1,1),new(-116,-44),new(192,58),Cream); hud.Picture("LibPressed",side.transform,Vector2.one*.5f,new(-68,0),new(36,36),new Color(.80f,.42f,.58f)); count=hud.Text("",side.transform,Vector2.one*.5f,new(-16,0),new(64,40),22,Ink);
        lampRing=hud.Picture("LibCard",side.transform,Vector2.one*.5f,new(42,0),new(44,44),Well); lamp=hud.Picture("LibLantern",side.transform,Vector2.one*.5f,new(42,0),new(36,36),Empty); key=hud.Text("F",side.transform,Vector2.one*.5f,new(76,0),new(24,30),18,Ink); key.fontStyle=FontStyles.Bold;
        aim=hud.Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(9,9),new Color(.13f,.10f,.24f,.55f)); hud.Picture("LibCard",aim.transform,Vector2.one*.5f,Vector2.zero,new(5,5),Color.white);
        board=hud.Picture("LibCard",null,new(.5f,1),new(0,-154),new(640,150),Color.clear); big=hud.Text("",null,new(.5f,1),new(0,-132),new(1100,96),62,Color.white); big.fontStyle=FontStyles.Bold; small=hud.Text("",null,new(.5f,1),new(0,-194),new(1100,44),26,Color.white);
        // 操作列往左挪一點，不壓在轉盤上
        float w=keys.GetPreferredValues(controls,1200,26).x; strip=hud.Picture("LibCard",null,new(.5f,0),new(-54,20),new(w+34,27),Dark); strip.transform.SetSiblingIndex(keys.transform.GetSiblingIndex()); keys.rectTransform.anchoredPosition=new(-54,20.5f); keys.color=Color.white; foreach(var s in keys.GetComponents<Shadow>()) s.enabled=false; hud.TipCard.rectTransform.anchoredPosition=new(-54,64);
        blue=hud.Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(6000,6000),Color.clear); blue.transform.SetSiblingIndex(0); if(Thumbs.On) Roomy(); Press(0,GardenSim.Presses); Lamp(-1,0); Show(false);
    }
    // ---------------------------------------------------------------- 觸控：四季轉盤畫在右下，順時針是春夏秋冬
    internal const float SeasonSize=100; static readonly Vector2 Hub=new(140,144); internal static readonly Vector2[] Seasons={Hub+Vector2.up*84,Hub-Vector2.right*84,Hub-Vector2.up*84,Hub+Vector2.right*84};
    RectTransform wheel; readonly Image[] slice=new Image[4], glyph=new Image[4]; readonly TMP_Text[] season=new TMP_Text[4]; float right;
    void Roomy()
    {
        var e=Thumbs.Edge; right=e.z; card.rectTransform.localScale=Vector3.one*1.1f; card.rectTransform.anchoredPosition=new(e.x+306,-46); strip.enabled=false;
        var back=hud.Picture("LibCard",null,new(1,0),new(-e.z-Hub.x,e.y+Hub.y),new(150,150),Dark,45); wheel=back.rectTransform; for(int i=0;i<4;i++) { slice[i]=hud.Picture("LibCard",null,new(1,0),new(-e.z-Seasons[i].x,e.y+Seasons[i].y),new(SeasonSize,SeasonSize),Tone[i]); glyph[i]=hud.Picture("LibSeason"+i,slice[i].transform,Vector2.one*.5f,new(0,12),new(52,52),Color.white); season[i]=hud.Text(SeasonClock.Names[i],slice[i].transform,Vector2.one*.5f,new(0,-31),new(90,30),24,Color.white); season[i].fontStyle=FontStyles.Bold; StageHud.Drop(season[i],2); }
    }
    /// 現在（或馬上要轉到）的那一季亮著、大一點。
    internal void Dial(int now,float dt)
    {
        if(!wheel) return; for(int i=0;i<4;i++) { bool on=i==now; var c=Color.Lerp(Tone[i],on?Color.white:Ink,on?.12f:.38f); c.a=on?1:.86f; slice[i].color=Color.Lerp(slice[i].color,c,1-Mathf.Exp(-14*dt)); slice[i].rectTransform.localScale=Vector3.Lerp(slice[i].rectTransform.localScale,Vector3.one*(on?1.12f:.94f),1-Mathf.Exp(-16*dt)); }
    }
    internal void Show(bool on) { shown=on; card.gameObject.SetActive(on && !Drill.On); side.gameObject.SetActive(on && !Drill.On); if(Drill.On) strip.enabled=false; aim.gameObject.SetActive(on); keys.gameObject.SetActive(on); strip.gameObject.SetActive(on); if(wheel) { wheel.gameObject.SetActive(on); foreach(var s in slice) s.gameObject.SetActive(on); } }
    internal void Title(string a,string b,float seconds) { big.text=a; small.text=b; titleAge=0; titleLife=seconds; wide=Mathf.Max(big.GetPreferredValues(a,1100,96).x,small.GetPreferredValues(b,1100,44).x)+90; board.rectTransform.sizeDelta=new(wide,b==""?100:138); board.rectTransform.anchoredPosition=new(0,b==""?-134:-154); }
    /// 0 還沒找到、1 帶在身上、2 已插回樹上。
    internal void Item(int k,int now) { if(state[k]==now) return; state[k]=now; pop[k]=1; var c=k<4?Tone[k]:new Color(.86f,.36f,.50f); icon[k].color=now==0?Empty:c; ring[k].color=now==2?new Color(c.r,c.g,c.b,.28f):Well; }
    internal void Press(int n,int all) { if(n==pressed) return; if(pressed>=0 && n>pressed) pressPop=1; pressed=n; count.text=$"{n}/{all}"; }
    /// -1 還沒有燈籠；0 拿在手上；1 放在地上，顏色是它留住的季節。
    internal void Lamp(int now,int season) { int v=now<=0?now:10+season; if(v==lampState) return; lampState=v; lamp.gameObject.SetActive(now>=0); lampRing.gameObject.SetActive(now>=0); key.gameObject.SetActive(now>=0 && !Thumbs.On); side.rectTransform.sizeDelta=new(now>=0?192:124,58); side.rectTransform.anchoredPosition=new((now>=0?-116:-82)-right,-44); float dx=now>=0?0:34; for(int i=0;i<2;i++) { var r=(RectTransform)side.transform.GetChild(i); r.anchoredPosition=new((i==0?-68:-16)+dx,0); } lamp.color=now==1?Tone[season]:new Color(.86f,.56f,.22f); lampRing.color=now==1?new Color(Tone[season].r,Tone[season].g,Tone[season].b,.28f):Well; }
    internal void Under(float k) => blue.color=new Color(.30f,.74f,.84f,k*.72f);
    internal void Violet(float k) { if(k>0) blue.color=new Color(.42f,.20f,.62f,k*.70f); }
    internal void Tick(float dt)
    {
        // 長句的提示往左靠，不伸到轉盤上
        hud.Tick(dt); hud.TipCard.rectTransform.anchoredPosition=new(Mathf.Min(-54,240-hud.TipCard.rectTransform.sizeDelta.x*.5f),64); if(Thumbs.On) { var r=hud.TipCard.rectTransform; r.anchorMin=r.anchorMax=new(.5f,1); r.anchoredPosition=new(0,Titling?-262:-116); } titleAge+=dt; float a=Mathf.Clamp01(titleAge*3)*Mathf.Clamp01((titleLife-titleAge)*2); big.alpha=small.alpha=a; big.rectTransform.localScale=Vector3.one*(1+.10f*Mathf.Exp(-titleAge*7)); board.color=new Color(Dark.r,Dark.g,Dark.b,Dark.a*a);
        for(int i=0;i<7;i++) { pop[i]=Mathf.Max(0,pop[i]-dt*1.6f); icon[i].rectTransform.localScale=Vector3.one*(1+.8f*pop[i]*Mathf.Abs(Mathf.Sin(pop[i]*9))); } pressPop=Mathf.Max(0,pressPop-dt*1.6f); count.rectTransform.localScale=Vector3.one*(1+.6f*pressPop);
    }
    internal bool Titling => titleAge<titleLife;

    // ---------------------------------------------------------------- 測試用
    static Rect Area(RectTransform r) { var c=new Vector3[4]; r.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y); }
    /// 標題時間到了，底板還留在畫面上嗎？
    internal bool TitleStuck => titleAge>titleLife+.1f && board.color.a>.02f;
    /// 文字有沒有超出自己的框、超出畫面、或和別的底板疊在一起。
    internal List<string> Overflow()
    {
        var bad=new List<string>(); var screen=new Rect(0,0,Screen.width,Screen.height);
        foreach(var t in GetComponentsInChildren<TMP_Text>()) { if(string.IsNullOrEmpty(t.text) || t.alpha<.05f) continue; var s=t.GetPreferredValues(t.text,4000,400); if(s.x>t.rectTransform.rect.width+1) bad.Add("寬 "+t.text); t.ForceMeshUpdate(); var b=t.textBounds; if(b.size.x<1 || b.size.x>5000) continue; Vector2 lo=t.transform.TransformPoint(b.min), hi=t.transform.TransformPoint(b.max); if(lo.x<screen.xMin-1 || hi.x>screen.xMax+1 || lo.y<screen.yMin-1 || hi.y>screen.yMax+1) bad.Add("出畫面 "+t.text); }
        var plates=new List<(string,Rect)>(); foreach(var (n,i) in new[]{("花瓣",card),("押花",side),("操作",strip),("提示",hud.TipCard),("標題",board)}) if(i.gameObject.activeInHierarchy && i.color.a>.1f) { var r=Area(i.rectTransform); if(r.xMin<-1 || r.yMin<-1 || r.xMax>Screen.width+1 || r.yMax>Screen.height+1) bad.Add(n+" 底板出畫面"); foreach(var (m,q) in plates) if(q.Overlaps(r)) bad.Add(n+" 蓋到 "+m); plates.Add((n,r)); }
        return bad;
    }
}
}
