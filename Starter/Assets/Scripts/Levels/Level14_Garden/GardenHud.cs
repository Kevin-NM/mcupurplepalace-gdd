using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level14_Garden
{
/// 畫面只留四片花瓣、準星與一行提示，其他都從庭園本身看得出來。
internal sealed class GardenHud : MonoBehaviour
{
    internal static readonly Color Ink=new(.20f,.16f,.30f), Cream=new(1,.98f,.92f,.95f);
    internal static readonly Color[] Tone={new(1,.42f,.60f),new(.22f,.68f,.36f),new(.95f,.46f,.14f),new(.30f,.60f,.96f)};
    internal StageHud hud; Image card, aim, blue; readonly Image[] icon=new Image[4], ring=new Image[4]; readonly float[] pop=new float[4]; readonly int[] state=new int[4];
    TMP_Text big, small, keys; float titleAge=99, titleLife; bool shown;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Cream,Ink,controls); foreach(var t in GetComponentsInChildren<TMP_Text>(true)) if(t.text==controls) keys=t;
        card=hud.Picture("LibCard",null,new(0,1),new(136,-44),new(224,58),Cream);
        for(int i=0;i<4;i++) { ring[i]=hud.Picture("LibCard",card.transform,Vector2.one*.5f,new(-78+52*i,0),new(44,44),new Color(.20f,.16f,.30f,.10f)); icon[i]=hud.Picture("LibSeason"+i,card.transform,Vector2.one*.5f,new(-78+52*i,0),new(36,36),new Color(.35f,.32f,.42f,.40f)); }
        aim=hud.Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(7,7),new Color(1,1,1,.85f)); StageHud.Drop(aim,1.5f);
        big=hud.Text("",null,new(.5f,1),new(0,-104),new(1100,96),64,Color.white); big.fontStyle=FontStyles.Bold; StageHud.Drop(big,4);
        small=hud.Text("",null,new(.5f,1),new(0,-166),new(1100,44),27,Color.white); StageHud.Drop(small,3);
        blue=hud.Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(6000,6000),Color.clear); blue.transform.SetSiblingIndex(0); Show(false);
    }
    internal void Show(bool on) { shown=on; card.gameObject.SetActive(on); aim.gameObject.SetActive(on); keys.gameObject.SetActive(on); }
    internal void Title(string a,string b,float seconds) { big.text=a; small.text=b; titleAge=0; titleLife=seconds; }
    /// 0 還沒找到、1 帶在身上、2 已插回樹上。
    internal void Petal(int k,int now) { if(state[k]==now) return; state[k]=now; pop[k]=1; icon[k].color=now==0?new Color(.35f,.32f,.42f,.40f):Tone[k]; ring[k].color=now==2?new Color(Tone[k].r,Tone[k].g,Tone[k].b,.28f):new Color(.20f,.16f,.30f,.10f); }
    internal void Under(float k) => blue.color=new Color(.30f,.74f,.84f,k*.72f);
    internal void Tick(float dt)
    {
        hud.Tick(dt); titleAge+=dt; float a=Mathf.Clamp01(titleAge*3)*Mathf.Clamp01((titleLife-titleAge)*2); big.alpha=small.alpha=a; big.rectTransform.localScale=Vector3.one*(1+.10f*Mathf.Exp(-titleAge*7));
        for(int i=0;i<4;i++) { pop[i]=Mathf.Max(0,pop[i]-dt*1.6f); icon[i].rectTransform.localScale=Vector3.one*(1+.8f*pop[i]*Mathf.Abs(Mathf.Sin(pop[i]*9))); }
    }
    internal bool Titling => titleAge<titleLife;
    /// 測試用：文字有沒有超出自己的框。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var t in GetComponentsInChildren<TMP_Text>()) { if(string.IsNullOrEmpty(t.text) || t.alpha<.05f) continue; var s=t.GetPreferredValues(t.text,4000,400); if(s.x>t.rectTransform.rect.width+1) bad.Add(t.text); }
        return bad;
    }
}
}
