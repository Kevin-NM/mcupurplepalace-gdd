using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 練習與正式之間的轉場：兩片鋸齒邊的紙幕從左右合起來，換好關卡再拉開。合著的時候兩份關卡交接，看不到校園。
internal sealed class DrillWipe : MonoBehaviour
{
    static DrillWipe me;
    /// 紙幕合起來到完全拉開之間。這段時間不能暫停。
    internal static bool Busy => me;
    const float Shut=.32f, Hold=.62f, Wide=.42f;

    MenuPaper paper; readonly RectTransform[] halves=new RectTransform[2]; RectTransform plate; Image bear, band; CanvasGroup word; readonly List<Image> scraps=new(); Texture2D saw; Sprite teeth; Action then; bool open;

    /// 合上，完全蓋住的那一刻做 then。接著要有人呼叫 Open。
    internal static void Cover(string text,Action then)
    {
        if(me) return; me=new GameObject("Drill wipe").AddComponent<DrillWipe>(); me.then=then; me.Build(text); me.StartCoroutine(me.Run());
    }
    internal static void Open() { if(me) me.open=true; }

    void Build(string text)
    {
        paper=new MenuPaper("Drill wipe",930);
        // 一顆鋸齒：右邊透明，三層是墨紫、奶油、金
        const int n=52; saw=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Repeat}; var c=new Color32[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++) { float reach=n*.42f*(1-Mathf.Abs((y+.5f)/n*2-1)); float d=x-reach; c[y*n+x]=d<0?new Color32(58,38,88,255):d<10?new Color32(255,200,84,255):d<20?new Color32(255,248,228,255):new Color32(255,248,228,(byte)(255*Mathf.Clamp01(21-d))); }
        saw.SetPixels32(c); saw.Apply(false,true); teeth=Sprite.Create(saw,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        for(int i=0;i<2;i++)
        {
            var h=halves[i]=paper.Group(null,i==0?"Left":"Right"); h.anchorMin=new(i==0?0:1,0); h.anchorMax=new(i==0?0:1,1); h.pivot=new(i,.5f); h.localScale=new(1,1,1); var body=paper.Group(h,"Paper").gameObject.AddComponent<Image>(); body.color=MenuPaper.Ink; body.raycastTarget=false; MenuPaper.Fill(body.rectTransform);
            var e=paper.Group(h,"Edge").gameObject.AddComponent<Image>(); e.sprite=teeth; e.type=Image.Type.Tiled; e.pixelsPerUnitMultiplier=1; e.raycastTarget=false; var r=e.rectTransform; r.anchorMin=new(1-i,0); r.anchorMax=new(1-i,1); r.pivot=new(0,.5f); r.sizeDelta=new(52,0); r.anchoredPosition=Vector2.zero; if(i==1) r.localScale=new(-1,1,1);
        }
        for(int i=0;i<16;i++) { var s=paper.Box(null,Vector2.zero,i%3==0?new(20,20):new(26,13),new[]{MenuPaper.Gold,MenuPaper.Rose,MenuPaper.Mint,MenuPaper.Cream}[i%4]); s.gameObject.SetActive(false); scraps.Add(s); }
        plate=paper.Group(null,"Word"); word=plate.gameObject.AddComponent<CanvasGroup>(); word.alpha=0; float w=Mathf.Max(420,text.Length*96+150);
        band=paper.Box(plate,new(0,-8),new(w+26,136),MenuPaper.Rose,"LibCard",-2.2f); paper.Box(plate,Vector2.zero,new(w,124),MenuPaper.Ink); paper.Box(plate,Vector2.zero,new(w-12,112),MenuPaper.Cream); paper.Text(plate,text,new(0,2),new(w-40,104),70,MenuPaper.Ink);
        bear=paper.Box(plate,new(0,132),new(186,186),Color.white,"LibDrillCoachHappy"); bear.rectTransform.pivot=new(.5f,.15f); Place(0);
    }

    /// 0 全開、1 剛好在中間合起來。
    void Place(float a) { float half=paper.root.rect.width*.5f; if(half<10) half=640; for(int i=0;i<2;i++) { halves[i].sizeDelta=new(half+4,0); halves[i].anchoredPosition=new((i==0?-1:1)*(1-a)*(half+70),0); } }

    IEnumerator Run()
    {
        DisplaySettingsMenu.Cue("close"); for(float t=0;t<Shut;t+=Dt) { float a=t/Shut; Place(a*a*a); yield return null; } Place(1);
        yield return null; then?.Invoke(); float held=0, age=0; foreach(var s in scraps) s.gameObject.SetActive(true);
        while(held<Hold || !open && held<8) { held+=Dt; Dance(age+=Dt); yield return null; }
        DisplaySettingsMenu.Cue("open"); for(float t=0;t<Wide;t+=Dt) { float a=t/Wide; Place(Mathf.Pow(1-a,3)); word.alpha=1-a*1.6f; Dance(age+=Dt); yield return null; }
        Destroy(gameObject);
    }
    void Dance(float t)
    {
        if(t<.24f) word.alpha=Mathf.Clamp01(t/.06f); float k=Mathf.Clamp01(t/.24f)-1, pop=1+2.7f*k*k*k+1.7f*k*k; plate.localScale=new Vector3(Mathf.LerpUnclamped(.3f,1,pop),Mathf.LerpUnclamped(1.3f,1,pop),1)*(1+.02f*Mathf.Sin(t*9)); plate.localRotation=Quaternion.Euler(0,0,-6*(1-Mathf.Clamp01(t/.24f))); plate.anchoredPosition=new(0,-40);
        bear.rectTransform.anchoredPosition=new(0,58+20*Mathf.Abs(Mathf.Sin(t*7))); bear.rectTransform.localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(t*7));
        for(int i=0;i<scraps.Count;i++) { float a=t/.9f, side=i%2==0?-1:1; var r=scraps[i].rectTransform; r.anchoredPosition=new(side*(210+(180+i*13)*(1-Mathf.Exp(-4*a))),-40+(150+i%5*34)*a-420*a*a); r.localRotation=Quaternion.Euler(0,0,side*(i*40+260*a)); scraps[i].color=new(scraps[i].color.r,scraps[i].color.g,scraps[i].color.b,Mathf.Clamp01(2-1.8f*a)*word.alpha); }
    }
    /// 換關的那一格可能很長，別讓它把動畫整段吃掉。
    static float Dt => Mathf.Min(Time.unscaledDeltaTime,.04f);
    void OnDestroy() { if(me==this) me=null; paper?.Release(); if(teeth) Destroy(teeth); if(saw) Destroy(saw); }
}
