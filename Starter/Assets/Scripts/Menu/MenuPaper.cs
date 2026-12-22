using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 選單共用的紙張零件：手帳頁、紙條按鈕、膠帶、文字。全部用不受暫停影響的時間。
internal sealed class MenuPaper
{
    internal static readonly Color Ink=new Color32(58,38,88,255),Cream=new Color32(255,248,228,255),Kraft=new Color32(243,226,190,255),
        Plum=new Color32(104,62,168,255),Mint=new Color32(34,138,92,255),Gold=new Color32(255,200,84,255),Rose=new Color32(214,66,62,255),Teal=new Color32(26,104,108,255);
    internal readonly RectTransform root;
    readonly Dictionary<string,Sprite> sprites=new();
    readonly List<TextMeshProUGUI> words=new();

    /// 可以選的東西。鍵盤、滑鼠共用同一個焦點。
    internal sealed class Pick
    {
        internal RectTransform area; internal Action press; internal Action<bool> look; internal float warm; internal bool off;
    }

    internal MenuPaper(string name,int order)
    {
        root=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        var canvas=root.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=order;
        var s=root.gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution=new(1280,720);
        s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
    }

    internal static TMP_FontAsset Font => CampusZoneRegistry.Instance?CampusZoneRegistry.Instance.Font:null;

    internal Sprite Icon(string name)
    {
        if(sprites.TryGetValue(name,out var s) && s) return s;
        var t=Resources.Load<Texture2D>(name);
        return sprites[name]=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,name=="LibCard"?new Vector4(27,27,27,27):Vector4.zero);
    }

    internal RectTransform Group(Transform parent,string name,Vector2 at=default,Vector2 size=default)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent?parent:root,false); r.anchoredPosition=at; r.sizeDelta=size;
        return r;
    }

    internal Image Box(Transform parent,Vector2 at,Vector2 size,Color color,string icon="LibCard",float tilt=0)
    {
        var i=Group(parent,icon,at,size).gameObject.AddComponent<Image>();
        i.sprite=Icon(icon); i.color=color; i.raycastTarget=false; i.rectTransform.localRotation=Quaternion.Euler(0,0,tilt);
        if(icon=="LibCard") { i.type=Image.Type.Sliced; i.pixelsPerUnitMultiplier=Mathf.Max(1,54/Mathf.Max(8,Mathf.Min(size.x,size.y))); }
        return i;
    }

    internal Image Veil(Transform parent,Color color)
    {
        var i=Group(parent,"Veil").gameObject.AddComponent<Image>();
        i.color=color; i.raycastTarget=false; Fill(i.rectTransform,40);
        return i;
    }
    internal static void Fill(RectTransform r,float extra=0) { r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.anchoredPosition=Vector2.zero; r.sizeDelta=Vector2.one*extra; }

    internal RawImage Photo(Transform parent,Vector2 at,Vector2 size,Texture t)
    {
        var i=Group(parent,"Photo",at,size).gameObject.AddComponent<RawImage>();
        i.texture=t; i.raycastTarget=false;
        return i;
    }

    internal TextMeshProUGUI Text(Transform parent,string value,Vector2 at,Vector2 size,float points,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center,bool wrap=false)
    {
        var t=Group(parent,"Text",at,size).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=Font; t.fontStyle=FontStyles.Bold; t.fontSize=points; t.color=color; t.alignment=align; t.raycastTarget=false;
        t.textWrappingMode=wrap?TextWrappingModes.Normal:TextWrappingModes.NoWrap; t.text=value;
        words.Add(t);
        return t;
    }

    /// 紙條按鈕：左邊圖示、中間文字，選到時變成金色並往外抽一點。
    internal (Pick pick,TextMeshProUGUI label) Tag(Transform parent,Vector2 at,Vector2 size,string text,string icon,Action press,float points=22,float slide=-16,Color? sheet=null)
    {
        var holder=Group(parent,text,at,size);
        var shade=Box(holder,new(3,-6),size,new Color(.10f,.04f,.20f,.38f),"LibMenuTag");
        var plain=sheet??Cream; var face=Box(holder,Vector2.zero,size,plain,"LibMenuTag");
        float left=icon==null?0:size.y*.92f;
        Image mark=icon==null?null:Box(face.transform,new(-size.x/2+size.y*.62f,0),Vector2.one*size.y*.50f,Plum,"LibMenu"+icon);
        var label=Text(face.transform,text,new(left/2-size.x*.02f,1),new(size.x*.92f-left-14,size.y-6),points,Ink,icon==null?TextAlignmentOptions.Center:TextAlignmentOptions.Left);
        var p=new Pick{area=holder,press=press};
        p.look=on =>
        {
            p.warm=Mathf.MoveTowards(p.warm,on?1:0,Time.unscaledDeltaTime*9);
            float k=Mathf.SmoothStep(0,1,p.warm);
            face.color=Color.Lerp(plain,Gold,k); if(p.off) face.color=new Color(.86f,.82f,.80f);
            face.rectTransform.anchoredPosition=new(slide*k,2*k); shade.rectTransform.anchoredPosition=new(3+slide*k,-6-2*k);
            face.rectTransform.localScale=Vector3.one*(1+.025f*k);
            if(mark) mark.color=Color.Lerp(Plum,Rose,k);
        };
        return (p,label);
    }

    /// 測試用：字超出自己的格子就列出來。
    internal List<string> Faults()
    {
        var bad=new List<string>();
        words.RemoveAll(w=>!w);
        foreach(var t in words)
        {
            if(!t.isActiveAndEnabled || t.text.Length==0) continue;
            var size=t.rectTransform.rect.size;
            var need=t.textWrappingMode==TextWrappingModes.Normal?t.GetPreferredValues(t.text,size.x,900):t.GetPreferredValues(t.text);
            if(need.x>size.x+3 || need.y>size.y+5) bad.Add($"「{t.text}」{need.x:0}x{need.y:0} in {size.x:0}x{size.y:0}");
        }
        return bad;
    }

    internal void Release() { foreach(var s in sprites.Values) if(s) UnityEngine.Object.Destroy(s); if(root) UnityEngine.Object.Destroy(root.gameObject); }
}
