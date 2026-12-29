using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level17_FinalBoss
{
/// 上緣是巨獸的血條與牠說的話，左上愛心，右上這一階段的重點。中間留給巨獸。
internal sealed class GateHud : MonoBehaviour
{
    internal static readonly Color Ink=new(.07f,.06f,.11f,.93f), Cream=new(1,.96f,.86f), Gold=new(1,.80f,.30f), Rose=new(1,.36f,.42f), Mint=new(.50f,1,.76f), Dim=new(.42f,.38f,.50f,.85f);
    internal StageHud hud; Image bossPlate, fill, ghost, sayPlate, phasePlate, icon, keyBar, titlePlate, aim, gauge, gaugeFill, arrow, skip, folds, foldBack; readonly Image[] hearts=new Image[4], locks=new Image[7], ticks=new Image[2];
    RectTransform tipRect; float keysAge; bool showKeys; internal bool aside; TMP_Text boss, say, phase, keys, big, small, gaugeText, arrowText, skipText; RectTransform area; float shown=1, chip=1, sayAge=9, sayLife, titleAge=9, titleLife, pop, shake; int lives=-1; readonly bool[] was=new bool[7];
    static readonly Vector2 Mid=Vector2.one*.5f;
    internal Vector2 Half => area.rect.size*.5f;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Ink,Cream,controls); area=(RectTransform)hud.canvas.transform; hud.shoutHeight=-52; hud.shoutSide=318;
        foreach(var t in GetComponentsInChildren<TMP_Text>(true)) { if(t.text==controls) keys=t; else if(Mathf.Approximately(t.fontSize,92)) t.fontSize=60; else if(Mathf.Approximately(t.fontSize,22)) { t.fontStyle=FontStyles.Bold; tipRect=(RectTransform)t.transform.parent; } }
        keyBar=hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(keys.GetPreferredValues(controls,4000,40).x+44,28),Ink); keyBar.transform.SetSiblingIndex(keys.transform.GetSiblingIndex()); keys.color=Cream;
        var left=hud.Picture("LibCard",null,new(0,1),new(124,-42),new(212,54),Ink); for(int i=0;i<4;i++) hearts[i]=hud.Picture("LibHeart",left.transform,Mid,new((i-1.5f)*46,0),new(38,38),Rose);
        bossPlate=hud.Picture("LibCard",null,new(.5f,1),new(0,-38),new(560,58),Ink); boss=hud.Text("期中期末巨獸",bossPlate.transform,Mid,new(0,13),new(520,28),19,Cream); boss.fontStyle=FontStyles.Bold;
        var back=hud.Picture("LibCard",bossPlate.transform,Mid,new(0,-13),new(520,16),new Color(.24f,.20f,.30f)); ghost=hud.Picture("LibCard",back.transform,new(0,.5f),new(2,0),new(516,12),new Color(1,.92f,.74f)); fill=hud.Picture("LibCard",back.transform,new(0,.5f),new(2,0),new(516,12),Rose); ghost.rectTransform.pivot=fill.rectTransform.pivot=new(0,.5f);
        for(int i=0;i<2;i++) ticks[i]=hud.Picture("LibCard",back.transform,new((i+1)/3f,.5f),Vector2.zero,new(4,18),Ink);
        sayPlate=hud.Picture("LibCard",null,new(.5f,1),new(0,-90),new(300,36),new Color(.98f,.93f,.82f,.97f)); say=hud.Text("",sayPlate.transform,Mid,new(0,0),new(1000,34),20,new Color(.32f,.06f,.16f)); say.fontStyle=FontStyles.Bold;
        phasePlate=hud.Picture("LibCard",null,new(1,1),new(-130,-42),new(224,54),Ink); icon=hud.Picture("LibPenIcon",phasePlate.transform,Mid,new(-84,0),new(40,40),Color.white); phase=hud.Text("",phasePlate.transform,Mid,new(20,0),new(160,46),19,Cream); phase.fontStyle=FontStyles.Bold;
        foldBack=hud.Picture("LibCard",phasePlate.transform,Mid,new(0,-38),new(212,16),Ink); folds=hud.Picture("LibCard",foldBack.transform,new(0,.5f),new(6,0),new(200,8),Gold); folds.rectTransform.pivot=new(0,.5f);
        for(int i=0;i<7;i++) { locks[i]=hud.Picture("LibLockOn",null,Mid,Vector2.zero,new(64,64),Gold); locks[i].gameObject.SetActive(false); }
        aim=hud.Picture("LibFocusDot",null,Mid,Vector2.zero,new(54,54),Cream);
        gauge=hud.Picture("LibCard",null,Mid,Vector2.zero,new(196,20),Ink); gaugeFill=hud.Picture("LibCard",gauge.transform,new(0,.5f),new(4,0),new(188,12),Gold); gaugeFill.rectTransform.pivot=new(0,.5f); gaugeText=hud.Text("",gauge.transform,Mid,new(0,21),new(240,24),17,Cream); gaugeText.fontStyle=FontStyles.Bold; StageHud.Drop(gaugeText,2); gauge.gameObject.SetActive(false);
        arrow=hud.Picture("LibCard",null,Mid,Vector2.zero,new(150,40),new Color(.98f,.74f,.22f,.97f)); arrowText=hud.Text("",arrow.transform,Mid,Vector2.zero,new(148,34),18,new Color(.14f,.07f,.12f)); arrowText.fontStyle=FontStyles.Bold; arrow.gameObject.SetActive(false);
        titlePlate=hud.Picture("LibCard",null,new(.5f,0),new(0,186),new(500,112),Ink); big=hud.Text("",titlePlate.transform,Mid,new(0,18),new(1100,64),44,Cream); big.fontStyle=FontStyles.Bold; small=hud.Text("",titlePlate.transform,Mid,new(0,-29),new(1100,36),22,Gold);
        skip=hud.Picture("LibCard",null,new(1,0),new(-94,60),new(160,34),Ink); skipText=hud.Text(Thumbs.Say("空白鍵　跳過","點一下　跳過"),skip.transform,Mid,Vector2.zero,new(150,30),17,Cream); skip.gameObject.SetActive(false);
        if(Thumbs.On) Roomy(); Show(false); Fade(0);
    }
    /// 觸控：左上讓給暫停鍵，血條縮短一點往右讓，提示排在最下面兩手之間，不擋巨獸的臉，操作列不要。
    void Roomy()
    {
        var e=Thumbs.Edge; keyBar.enabled=false; hearts[0].transform.parent.GetComponent<RectTransform>().anchoredPosition=new(e.x+206,-44); phasePlate.rectTransform.anchoredPosition=new(-e.z-130,-44); phase.fontSize=21; boss.fontSize=22; say.fontSize=22; small.fontSize=24; skip.rectTransform.localScale=Vector3.one*1.3f; skip.rectTransform.anchoredPosition=new(-e.z-130,60); gauge.rectTransform.localScale=Vector3.one*1.3f; arrow.rectTransform.sizeDelta=new(170,46); arrowText.fontSize=22; bossPlate.rectTransform.localScale=new(.92f,.92f,1);
    }
    /// 演出時只留字卡。
    internal void Show(bool on) { aside=on; if(on) Seat();    /* 血條出現時，還沒說完的話讓到旁邊 */ bossPlate.gameObject.SetActive(on); hearts[0].transform.parent.gameObject.SetActive(on); phasePlate.gameObject.SetActive(on); showKeys=on; keysAge=0; aim.gameObject.SetActive(on); if(!on) { gauge.gameObject.SetActive(false); arrow.gameObject.SetActive(false); foreach(var l in locks) l.gameObject.SetActive(false); } }
    /// 練習：只留準星。
    internal void Bare() { bossPlate.gameObject.SetActive(false); hearts[0].transform.parent.gameObject.SetActive(false); phasePlate.gameObject.SetActive(false); showKeys=false; }
    internal void Skip(bool on) => skip.gameObject.SetActive(on);
    internal void Keys(string text) { keysAge=0; if(keys.text==text) return; keys.text=text; keyBar.rectTransform.sizeDelta=new(keys.GetPreferredValues(text,4000,40).x+44,28); }
    internal void Phase(string text,string picture) { phase.text=text; icon.sprite=hud.Icon(picture); }
    internal void Lives(int n) { if(n==lives) return; if(lives>n) shake=1; lives=n; for(int i=0;i<4;i++) { hearts[i].color=i<n?Rose:Dim; hearts[i].rectTransform.localScale=Vector3.one*(i<n?1:.8f); } }
    internal void Health(float k) { if(k<chip-.001f) pop=1; chip=k; }
    internal void Speak(string text,float seconds) { Say(text,seconds); Seat(); }     // 演出時沒有血條，話放到最上面才不會碰到臉
    void Seat() { var q=sayPlate.rectTransform; q.anchorMin=q.anchorMax=new(.5f,1); q.anchoredPosition=new(aside?-176-q.sizeDelta.x*.5f:0,aside?-90:-38); }
    /// 朋友進場說的話放在上方角落，挑巨獸的臉不在的那一邊。
    internal void Friend(string text,float seconds,bool left) { float w=Say(text,seconds); sayPlate.rectTransform.anchorMin=sayPlate.rectTransform.anchorMax=new(left?0:1,1); sayPlate.rectTransform.anchoredPosition=new((left?1:-1)*(w*.5f+26),-42); }
    float Say(string text,float seconds) { say.text=text; sayAge=0; sayLife=seconds; float w=say.GetPreferredValues(text,4000,40).x+44; sayPlate.rectTransform.sizeDelta=new(w,36); return w; }
    internal void Quiet() { sayAge=99; titleAge=99; titleLife=0; Fade(0); }      // 重考的牌子設了 999 秒，只把時間撥到 99 收不掉
    internal void Title(string a,string b,float seconds) { big.text=a; small.text=b; titleAge=0; titleLife=seconds; float w=Mathf.Max(big.GetPreferredValues(a,4000,80).x,small.GetPreferredValues(b,4000,50).x); bool one=b.Length==0; titlePlate.rectTransform.sizeDelta=new(w+80,one?72:112); big.rectTransform.anchoredPosition=new(0,one?0:18); }
    internal void Top(bool on) { var r=titlePlate.rectTransform; r.anchorMin=r.anchorMax=new(.5f,on?1:0); r.anchoredPosition=new(0,on?-150:186); }
    internal string BigText => titleAge<titleLife?big.text:"";
    void Fade(float a) { big.alpha=small.alpha=a; var c=Ink; c.a*=a; titlePlate.color=c; }
    internal void Aim(Vector2 at,Color c,float size) { aim.rectTransform.anchoredPosition=at; aim.color=c; aim.rectTransform.sizeDelta=Vector2.one*Mathf.Lerp(aim.rectTransform.sizeDelta.x,size,.35f); }
    internal void AimOn(bool on) { if(aim.gameObject.activeSelf!=on) aim.gameObject.SetActive(on); }
    internal void Gauge(bool on,Vector2 at=default,float k=0,string text="",bool hot=false) { if(gauge.gameObject.activeSelf!=on) gauge.gameObject.SetActive(on); if(!on) return; gauge.rectTransform.anchoredPosition=at; gaugeFill.rectTransform.sizeDelta=new(188*Mathf.Clamp01(k),12); gaugeFill.color=hot?Color.Lerp(Gold,Color.white,.5f+.5f*Mathf.Sin(Time.time*22)):Gold; gaugeText.text=text; }
    internal void Arrow(bool on,Vector2 at=default,string text="") { if(arrow.gameObject.activeSelf!=on) arrow.gameObject.SetActive(on); if(!on) return; arrow.rectTransform.anchoredPosition=at; arrowText.text=text; arrow.rectTransform.localScale=Vector3.one*(1+.06f*Mathf.Sin(Time.time*8)); arrow.rectTransform.sizeDelta=new(arrowText.GetPreferredValues(text,1000,40).x+34,38); }
    internal void Lock(int i,bool on,Vector2 at=default,bool taken=false) { var l=locks[i]; if(l.gameObject.activeSelf!=on) l.gameObject.SetActive(on); if(!on) return; l.rectTransform.anchoredPosition=at; l.color=taken?Gold:new Color(1,.62f,1,.75f); if(taken && !was[i]) l.rectTransform.localScale=Vector3.one*2; was[i]=taken; l.rectTransform.localRotation=Quaternion.Euler(0,0,taken?45:Time.time*40); }
    internal void Fold(float k,bool on) { foldBack.gameObject.SetActive(on); folds.rectTransform.sizeDelta=new(200*Mathf.Clamp01(k),8); folds.color=k>=1?Mint:Gold; }

    internal void Tick(float dt,float whole)
    {
        hud.Tick(dt); keysAge+=dt; bool k0=showKeys && keysAge<13; if(keys.gameObject.activeSelf!=k0) { keys.gameObject.SetActive(k0); keyBar.gameObject.SetActive(k0); } if(Thumbs.On) tipRect.anchoredPosition=new(-62,34); else tipRect.anchoredPosition=Vector2.Lerp(tipRect.anchoredPosition,new(0,k0?62:34),1-Mathf.Exp(-20*dt)); shown=Mathf.Lerp(shown,whole,1-Mathf.Exp(-22*dt)); if(chip<0) chip=whole; float g=ghost.rectTransform.sizeDelta.x/516; g=whole>g?whole:Mathf.MoveTowards(g,whole,dt*.16f); fill.rectTransform.sizeDelta=new(516*Mathf.Clamp01(shown),12); ghost.rectTransform.sizeDelta=new(516*Mathf.Clamp01(g),12);
        pop=Mathf.MoveTowards(pop,0,dt*4); bossPlate.rectTransform.anchoredPosition=new(Mathf.Sin(Time.time*70)*6*pop,-38); fill.color=Color.Lerp(Rose,Color.white,pop*.6f);
        shake=Mathf.MoveTowards(shake,0,dt*2); hearts[0].transform.parent.localRotation=Quaternion.Euler(0,0,7*shake*Mathf.Sin(shake*30));
        sayAge+=dt; float a=Mathf.Clamp01(sayAge*8)*Mathf.Clamp01((sayLife-sayAge)*5); sayPlate.color=new Color(.98f,.93f,.82f,.97f*a); say.alpha=a; sayPlate.rectTransform.localScale=Vector3.one*(1+.12f*Mathf.Exp(-sayAge*12));
        titleAge+=dt; Fade(Mathf.Clamp01(titleAge*5)*Mathf.Clamp01((titleLife-titleAge)*4)); titlePlate.rectTransform.localScale=new Vector3(1,1+.3f*Mathf.Exp(-titleAge*9)*Mathf.Cos(titleAge*16),1);
        foreach(var l in locks) l.rectTransform.localScale=Vector3.Lerp(l.rectTransform.localScale,Vector3.one,1-Mathf.Exp(-12*dt));
    }
    /// 測試用：文字有沒有超出自己的框，或跑出畫面。
    internal List<string> Overflow()
    {
        var bad=new List<string>(); foreach(var t in GetComponentsInChildren<TMP_Text>()) { if(string.IsNullOrEmpty(t.text) || t.alpha<.05f) continue; if(t.GetPreferredValues(t.text,4000,400).x>t.rectTransform.rect.width+1) bad.Add(t.text); }
        return bad;
    }
}
}
