using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 04 與 05 共用的介面：圓角底板、提示條、彈出大字與淡入淡出。
internal sealed class StageHud : MonoBehaviour
{
    internal Canvas canvas;
    readonly Dictionary<string,Sprite> sprites=new();
    Image tipCard, veil, flash;
    TMP_Text tip, shout, keys;
    float shoutAge=9, shoutLife=1, fade=1;
    string current;
    Color plate;
    internal bool dark;
    internal float shoutHeight=96, shoutSide;
    internal bool tipTop;      // 下面排滿東西的關卡把提示放到畫面最上面
    internal Image TipCard => tipCard;

    internal Sprite Icon(string name)
    {
        if(sprites.TryGetValue(name,out var s)) return s;
        var t=Resources.Load<Texture2D>(name);
        bool card=name=="LibCard";
        return sprites[name]=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,card?new Vector4(27,27,27,27):Vector4.zero);
    }

    internal Image Picture(string name,Transform parent,Vector2 anchor,Vector2 p,Vector2 size,Color color,float tilt=0)
    {
        var i=new GameObject(name,typeof(RectTransform)).AddComponent<Image>();
        var r=i.rectTransform;
        r.SetParent(parent?parent:transform,false);
        r.anchorMin=r.anchorMax=anchor;
        r.anchoredPosition=p;
        r.sizeDelta=size;
        r.localRotation=Quaternion.Euler(0,0,tilt);
        i.sprite=Icon(name);
        if(name=="LibCard") { i.type=Image.Type.Sliced; i.pixelsPerUnitMultiplier=Mathf.Max(1,54/Mathf.Max(8,size.y)); }
        i.color=color;
        i.raycastTarget=false;
        return i;
    }

    internal TMP_Text Text(string text,Transform parent,Vector2 anchor,Vector2 p,Vector2 size,float points,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=new GameObject("Text",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        var r=t.rectTransform;
        r.SetParent(parent?parent:transform,false);
        r.anchorMin=r.anchorMax=anchor;
        r.anchoredPosition=p;
        r.sizeDelta=size;
        t.font=CampusZoneRegistry.Instance.Font;
        t.fontSize=points;
        t.color=color;
        t.alignment=align;
        t.raycastTarget=false;
        t.text=text;
        return t;
    }

    internal void Build(Color card,Color ink,string controls)
    {
        plate=card;
        canvas=gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=500;
        var s=gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution=new(1280,720);
        s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        flash=Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(6000,6000),Color.clear);
        tipCard=Picture("LibCard",null,new(.5f,0),new(0,62),new(500,46),plate);
        tip=Text("",tipCard.transform,Vector2.one*.5f,new(0,1),new(1100,44),22,ink);
        keys=Text(controls,null,new(.5f,0),new(0,20),new(1200,26),15,new Color(1,1,1,.85f));
        Drop(keys,2);
        shout=Text("",null,Vector2.one*.5f,new(0,96),new(1240,190),92,Color.white);
        shout.fontStyle=FontStyles.Bold|FontStyles.Italic;
        Drop(shout,5);
        veil=Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(6000,6000),Color.black);
        Say("");
    }

    internal static void Drop(Graphic g,float d)
    {
        var s=g.gameObject.AddComponent<Shadow>();
        s.effectDistance=new(d*.5f,-d);
        s.effectColor=new Color(.04f,.02f,.12f,.85f);
    }

    internal void Say(string text)
    {
        if(current==text) return;
        bool grow=string.IsNullOrEmpty(current) || text.Length!=current.Length;
        current=text;
        tip.text=text;
        tipCard.gameObject.SetActive(text.Length>0);
        tipCard.rectTransform.sizeDelta=new(tip.GetPreferredValues(text,1150,44).x+60,46);
        if(grow) tipCard.rectTransform.localScale=Vector3.one*1.07f;
    }

    internal void Shout(string text,Color color,float seconds=1) { shout.text=text; shout.color=color; shoutAge=0; shoutLife=seconds; }
    internal void Flash(Color color) => flash.color=color;

    internal void Tick(float dt)
    {
        shoutAge+=dt;
        float pop=shoutAge<.12f?Mathf.Lerp(1.9f,.94f,shoutAge/.12f):Mathf.Lerp(.94f,1,(shoutAge-.12f)*10);
        shout.rectTransform.localScale=Vector3.one*pop;
        shout.rectTransform.anchoredPosition=new(shoutSide,shoutHeight);
        shout.alpha=Mathf.Clamp01((shoutLife-shoutAge)*5);
        shout.rectTransform.localRotation=Quaternion.Euler(0,0,3);
        var c=flash.color; c.a=Mathf.MoveTowards(c.a,0,dt*3.2f); flash.color=c;
        if(tipTop) { tipCard.rectTransform.anchorMin=tipCard.rectTransform.anchorMax=new(.5f,1); tipCard.rectTransform.anchoredPosition=new(0,-34); }
        tipCard.rectTransform.localScale=Vector3.Lerp(tipCard.rectTransform.localScale,Vector3.one,1-Mathf.Exp(-12*dt));
        fade=Mathf.MoveTowards(fade,dark?1:0,dt*1.8f);
        veil.color=new Color(.03f,.02f,.08f,fade);
    }

    void OnDestroy() { foreach(var s in sprites.Values) Destroy(s); }
}

/// 程式合成短音效。
internal static class StageSound
{
    const int Rate=24000;
    internal static AudioClip Make(string name,float seconds,Func<float,float,float> wave)
    {
        var data=new float[(int)(seconds*Rate)];
        var random=new System.Random(name.Length*7+name[0]);
        float low=0;
        for(int i=0;i<data.Length;i++)
        {
            low+=((float)random.NextDouble()*2-1-low)*.32f;
            data[i]=Mathf.Clamp(wave(i/(float)Rate,low),-1,1)*Mathf.Min(1,(data.Length-i)/300f);
        }
        var c=AudioClip.Create(name,data.Length,1,Rate,false);
        c.SetData(data,0);
        return c;
    }
    internal static float Sine(float f,float t) => Mathf.Sin(2*Mathf.PI*f*t);
    internal static float Pluck(float t,float start,float f,float decay) => t<start?0:(Sine(f,t-start)+.25f*Sine(f*2,t-start))*Mathf.Exp(-(t-start)*decay)*Mathf.Min(1,(t-start)*300);
    /// 音高由 a 滑到 b。
    internal static float Slide(float t,float a,float b,float seconds) => Mathf.Sin(2*Mathf.PI*(a*t+(b-a)*t*t/(2*seconds)));
}
