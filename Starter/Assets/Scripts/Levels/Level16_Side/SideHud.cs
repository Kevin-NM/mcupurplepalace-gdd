using System.Collections.Generic;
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
    internal StageHud hud; Image card, badge, flat, deep, key, star, bar, plate; readonly Image[] cranes=new Image[3]; TMP_Text count, big, small, keys, tab;
    float titleAge=99, titleLife, starPop, keyPop, badgePop; readonly float[] cranePop=new float[3]; int stars=-1; bool hasKey; readonly bool[] has=new bool[3];

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Cream,Ink,controls); foreach(var t in GetComponentsInChildren<TMP_Text>(true)) { if(t.text==controls) keys=t; else if(Mathf.Approximately(t.fontSize,22)) t.fontStyle=FontStyles.Bold; }
        bar=hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(keys.GetPreferredValues(controls,4000,40).x+44,28),new Color(.11f,.15f,.33f,.90f)); bar.transform.SetSiblingIndex(keys.transform.GetSiblingIndex()); keys.color=Color.white;
        Vector2 mid=Vector2.one*.5f;
        card=hud.Picture("LibCard",null,new(0,1),new(186,-44),new(328,58),Cream);
        star=hud.Picture("LibStar",card.transform,mid,new(-134,0),new(38,38),new(.96f,.66f,.10f)); count=hud.Text("0",card.transform,mid,new(-84,0),new(70,44),25,Ink); count.fontStyle=FontStyles.Bold;
        for(int i=0;i<3;i++) cranes[i]=hud.Picture("LibFoldCrane",card.transform,mid,new(-22+46*i,0),new(42,42),Empty);
        key=hud.Picture("LibFoldKey",card.transform,mid,new(130,0),new(46,46),Empty);
        badge=hud.Picture("LibCard",null,new(1,1),new(-112,-50),new(180,70),Cream); flat=hud.Picture("LibFoldFlat",badge.transform,mid,new(-52,0),new(58,58),Color.white); deep=hud.Picture("LibFoldDeep",badge.transform,mid,new(-52,0),new(58,58),Color.white);
        tab=hud.Text("Tab 翻頁",badge.transform,mid,new(32,0),new(104,40),21,Ink); tab.fontStyle=FontStyles.Bold;
        plate=hud.Picture("LibCard",null,new(.5f,1),new(0,-128),new(400,120),new Color(.11f,.15f,.33f,.93f));
        big=hud.Text("",plate.transform,mid,new(0,22),new(1100,70),50,Cream); big.fontStyle=FontStyles.Bold; small=hud.Text("",plate.transform,mid,new(0,-30),new(1100,40),26,Gold); Show(false);
    }
    internal void Show(bool on) { card.gameObject.SetActive(on); badge.gameObject.SetActive(on); keys.gameObject.SetActive(on); bar.gameObject.SetActive(on); }
    /// 深藍底板配淺字，不論後面是哪一種顏色的紙都讀得到。只有小字時底板縮成一行。
    internal void Title(string a,string b,float seconds)
    {
        big.text=a; small.text=b; titleAge=0; titleLife=seconds; bool one=a.Length==0; float w=Mathf.Max(one?0:big.GetPreferredValues(a,4000,80).x,small.GetPreferredValues(b,4000,50).x);
        plate.rectTransform.sizeDelta=new(w+72,one?52:118); plate.pixelsPerUnitMultiplier=1; plate.rectTransform.anchoredPosition=new(0,one?-104:-92); small.rectTransform.anchoredPosition=new(0,one?0:-30); small.color=one?Cream:Gold;
    }
    internal void Stars(int n) { if(stars==n) return; starPop=stars<0?0:1; stars=n; count.text=n.ToString(); }
    internal void Crane(int i) { has[i]=true; cranePop[i]=1; cranes[i].color=Color.white; }
    internal void Key(bool on) { if(hasKey==on) return; hasKey=on; keyPop=1; key.color=on?Color.white:Empty; }
    internal void Page(bool sheet) { if(flat.gameObject.activeSelf!=sheet) badgePop=1; flat.gameObject.SetActive(sheet); deep.gameObject.SetActive(!sheet); }
    static void Pop(Graphic g,ref float k,float dt) { k=Mathf.Max(0,k-dt*2.4f); g.rectTransform.localScale=Vector3.one*(1+.55f*k*Mathf.Abs(Mathf.Sin(k*7))); }
    internal void Tick(float dt)
    {
        hud.Tick(dt); titleAge+=dt; float a=Mathf.Clamp01(titleAge*4)*Mathf.Clamp01((titleLife-titleAge)*3); big.alpha=small.alpha=a; plate.color=new Color(.11f,.15f,.33f,.93f*a); plate.rectTransform.localScale=new Vector3(1,1+.35f*Mathf.Exp(-titleAge*9)*Mathf.Cos(titleAge*16),1);
        Pop(star,ref starPop,dt); Pop(key,ref keyPop,dt); for(int i=0;i<3;i++) Pop(cranes[i],ref cranePop[i],dt); badgePop=Mathf.Max(0,badgePop-dt*4); badge.rectTransform.localScale=new Vector3(1-.10f*Mathf.Sin(badgePop*Mathf.PI),1+.08f*Mathf.Sin(badgePop*Mathf.PI),1);
    }
    /// 測試用：文字有沒有超出自己的框。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var t in GetComponentsInChildren<TMP_Text>()) { if(string.IsNullOrEmpty(t.text) || t.alpha<.05f) continue; var s=t.GetPreferredValues(t.text,4000,400); if(s.x>t.rectTransform.rect.width+1) bad.Add(t.text); }
        return bad;
    }
}
}
