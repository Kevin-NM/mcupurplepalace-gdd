using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level16_Side
{
/// 左上是撿到的東西，右上是現在這一頁的樣子，其餘畫面都留給街道。
internal sealed class SideHud : MonoBehaviour
{
    internal static readonly Color Ink=new(.11f,.15f,.33f), Cream=new(1,.97f,.89f,.97f), Coral=new(.93f,.36f,.27f), Gold=new(1,.80f,.25f);
    static readonly Color Empty=new(.11f,.15f,.33f,.20f);
    internal StageHud hud; Image card, badge, flat, deep, key, star, crane, bar, plate, side, chase, fill; TMP_Text count, birds, big, small, keys, tab, meters; int starsAll, cranesAll, birdsNow=-1; bool shown; float gapNow=-1;
    float titleAge=99, titleLife, starPop, keyPop, badgePop, cranePop; int stars=-1; bool hasKey;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Cream,Ink,controls); foreach(var t in GetComponentsInChildren<TMP_Text>(true)) { if(t.text==controls) keys=t; else if(Mathf.Approximately(t.fontSize,22)) t.fontStyle=FontStyles.Bold; }
        bar=hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(keys.GetPreferredValues(controls,4000,40).x+44,28),new Color(.11f,.15f,.33f,.90f)); bar.transform.SetSiblingIndex(keys.transform.GetSiblingIndex()); keys.color=Color.white;
        Vector2 mid=Vector2.one*.5f;
        card=hud.Picture("LibCard",null,new(0,1),new(204,-44),new(364,58),Cream);
        star=hud.Picture("LibStar",card.transform,mid,new(-154,0),new(38,38),new(.96f,.66f,.10f)); count=hud.Text("0",card.transform,mid,new(-86,0),new(92,44),24,Ink); count.fontStyle=FontStyles.Bold;
        crane=hud.Picture("LibFoldCrane",card.transform,mid,new(-8,0),new(42,42),Color.white); birds=hud.Text("0",card.transform,mid,new(48,0),new(66,44),24,Ink); birds.fontStyle=FontStyles.Bold;
        key=hud.Picture("LibFoldKey",card.transform,mid,new(134,0),new(46,46),Empty);
        badge=hud.Picture("LibCard",null,new(1,1),new(-112,-50),new(180,70),Cream); flat=hud.Picture("LibFoldFlat",badge.transform,mid,new(-52,0),new(58,58),Color.white); deep=hud.Picture("LibFoldDeep",badge.transform,mid,new(-52,0),new(58,58),Color.white);
        tab=hud.Text("Tab 翻頁",badge.transform,mid,new(32,0),new(104,40),21,Ink); tab.fontStyle=FontStyles.Bold;
        side=hud.Picture("LibCard",null,new(1,1),new(-112,-118),new(180,52),Cream); var q=hud.Text("Q 側面壓",side.transform,mid,Vector2.zero,new(164,40),21,Ink); q.fontStyle=FontStyles.Bold;
        chase=hud.Picture("LibCard",null,new(.5f,1),new(0,-44),new(470,50),new Color(.36f,.17f,.60f,.95f)); fill=hud.Picture("LibCard",chase.transform,mid,new(86,0),new(260,18),Gold); fill.type=Image.Type.Filled; fill.fillMethod=Image.FillMethod.Horizontal; meters=hud.Text("",chase.transform,mid,new(-140,0),new(170,40),21,Cream); meters.fontStyle=FontStyles.Bold; chase.gameObject.SetActive(false); side.gameObject.SetActive(false);
        plate=hud.Picture("LibCard",null,new(.5f,1),new(0,-128),new(400,120),new Color(.11f,.15f,.33f,.93f));
        big=hud.Text("",plate.transform,mid,new(0,22),new(1100,70),50,Cream); big.fontStyle=FontStyles.Bold; small=hud.Text("",plate.transform,mid,new(0,-30),new(1100,40),26,Gold);
        if(Thumbs.On) { shift=Thumbs.Edge.x+100; hud.TipCard.rectTransform.anchoredPosition=new(-34,48); chase.rectTransform.anchoredPosition=new(56,-44); }      // 左上讓給暫停鍵，右上的翻頁牌子不用，鍵上就寫了
        Show(false);
    }
    float shift; internal void Show(bool on) { shown=on; side.gameObject.SetActive(on && sideways && !Thumbs.On); if(!on) chase.gameObject.SetActive(false); card.gameObject.SetActive(on); badge.gameObject.SetActive(on && !Thumbs.On); keys.gameObject.SetActive(on && !Thumbs.On); bar.gameObject.SetActive(on && !Thumbs.On); }
    bool sideways; internal void Side(bool on) { sideways=on; side.gameObject.SetActive(on && shown && !Thumbs.On); }
    internal void Total(int s,int c) { starsAll=s; cranesAll=c; }
    /// 只有第一頁用得到鑰匙，別的頁不佔位置。
    internal void Lock(bool used,bool held) { key.gameObject.SetActive(used); card.rectTransform.sizeDelta=new(used?364:296,58); card.rectTransform.anchoredPosition=new((used?204:170)+shift,-44); float move=used?0:34; star.rectTransform.anchoredPosition=new(-154+move,0); count.rectTransform.anchoredPosition=new(-86+move,0); crane.rectTransform.anchoredPosition=new(-8+move,0); birds.rectTransform.anchoredPosition=new(48+move,0); Key(held); }
    /// 捲紙的霧離多遠，-1 是沒有在追。
    internal void Chase(float gap) { bool on=gap>=0 && shown; if(chase.gameObject.activeSelf!=on) chase.gameObject.SetActive(on); if(!on) return; fill.fillAmount=Mathf.Clamp01(gap/14); fill.color=gap<4?Coral:Gold; if(Mathf.RoundToInt(gap)!=Mathf.RoundToInt(gapNow)) { gapNow=gap; meters.text=$"霧在 {Mathf.RoundToInt(gap)} 公尺"; } }
    /// 深藍底板配淺字，不論後面是哪一種顏色的紙都讀得到。只有小字時底板縮成一行。
    internal void Title(string a,string b,float seconds)
    {
        big.text=a; small.text=b; titleAge=0; titleLife=seconds; bool one=a.Length==0; float w=Mathf.Max(one?0:big.GetPreferredValues(a,4000,80).x,small.GetPreferredValues(b,4000,50).x);
        plate.rectTransform.sizeDelta=new(w+72,one?52:118); plate.pixelsPerUnitMultiplier=1; plate.rectTransform.anchoredPosition=new(0,one?-104:-92); small.rectTransform.anchoredPosition=new(0,one?0:-30); small.color=one?Cream:Gold;
    }
    internal void Stars(int n) { if(stars==n) return; starPop=stars<0?0:1; stars=n; count.text=$"{n}/{starsAll}"; }
    internal void Cranes(int n) { if(birdsNow==n) return; cranePop=birdsNow<0?0:1; birdsNow=n; birds.text=$"{n}/{cranesAll}"; }
    internal void Key(bool on) { if(hasKey==on) return; hasKey=on; keyPop=1; key.color=on?Color.white:Empty; }
    internal void Page(bool sheet,bool aside) { tab.text=sheet?"Tab 撐開":"Tab 翻頁";  if(flat.gameObject.activeSelf!=sheet) badgePop=1; flat.gameObject.SetActive(sheet); deep.gameObject.SetActive(!sheet); }
    static void Pop(Graphic g,ref float k,float dt) { k=Mathf.Max(0,k-dt*2.4f); g.rectTransform.localScale=Vector3.one*(1+.55f*k*Mathf.Abs(Mathf.Sin(k*7))); }
    internal void Tick(float dt)
    {
        hud.Tick(dt); titleAge+=dt; { var p=plate.rectTransform; p.anchoredPosition=new(0,(big.text.Length==0?-104:-92)-(chase.gameObject.activeSelf?56:0)); } float a=Mathf.Clamp01(titleAge*4)*Mathf.Clamp01((titleLife-titleAge)*3); big.alpha=small.alpha=a; plate.color=new Color(.11f,.15f,.33f,.93f*a); plate.rectTransform.localScale=new Vector3(1,1+.35f*Mathf.Exp(-titleAge*9)*Mathf.Cos(titleAge*16),1);
        Pop(star,ref starPop,dt); Pop(key,ref keyPop,dt); Pop(crane,ref cranePop,dt); badgePop=Mathf.Max(0,badgePop-dt*4); badge.rectTransform.localScale=new Vector3(1-.10f*Mathf.Sin(badgePop*Mathf.PI),1+.08f*Mathf.Sin(badgePop*Mathf.PI),1);
    }
    /// 測試用：文字有沒有超出自己的框。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var t in GetComponentsInChildren<TMP_Text>()) { if(string.IsNullOrEmpty(t.text) || t.alpha<.05f) continue; var s=t.GetPreferredValues(t.text,4000,400); if(s.x>t.rectTransform.rect.width+1 || t.textInfo.lineCount>1) bad.Add(t.text); }
        return bad;
    }
}
}
