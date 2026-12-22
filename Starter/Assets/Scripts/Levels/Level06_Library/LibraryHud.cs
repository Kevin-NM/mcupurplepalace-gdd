using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 館長臉孔兼分貝圈、三本藏書、提示條與淡入淡出。
internal sealed class LibraryHud : MonoBehaviour
{
    internal Canvas canvas;
    readonly Image[] ticks=new Image[20], slots=new Image[3], ring=new Image[16];
    readonly Texture2D[] faces=new Texture2D[3];
    RawImage face;
    Image card, veil, plate;
    TMP_Text tip, shout, title, keys, last;
    Image dot;
    Sprite round, book;
    float shake, shoutTime, titleTime, fade=1, fadeTarget;
    string current;

    static readonly Color cream=new(1,.93f,.76f), ink=new(.09f,.05f,.16f);

    T Add<T>(string name,Transform parent,Vector2 anchor,Vector2 p,Vector2 size) where T:Graphic
    {
        var g=new GameObject(name,typeof(RectTransform)).AddComponent<T>();
        var r=g.rectTransform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=anchor;
        r.anchoredPosition=p;
        r.sizeDelta=size;
        g.raycastTarget=false;
        return g;
    }

    TMP_Text Text(string name,Transform parent,Vector2 anchor,Vector2 p,Vector2 size,float points,Color color)
    {
        var t=Add<TextMeshProUGUI>(name,parent,anchor,p,size);
        t.font=CampusZoneRegistry.Instance.Font;
        t.fontSize=points;
        t.color=color;
        t.alignment=TextAlignmentOptions.Center;
        return t;
    }

    internal void Build()
    {
        canvas=gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=500;
        var s=gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution=new(1280,720);
        s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var tex=Resources.Load<Texture2D>("LibCard");
        round=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(27,27,27,27));
        tex=Resources.Load<Texture2D>("LibBookIcon");
        book=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f);

        var corner=new GameObject("Meter",typeof(RectTransform)).GetComponent<RectTransform>();
        corner.SetParent(transform,false);
        corner.anchorMin=corner.anchorMax=new(0,1);
        corner.anchoredPosition=new(92,-92);
        for(int i=0;i<ticks.Length;i++)
        {
            float a=(225-270f*i/(ticks.Length-1))*Mathf.Deg2Rad;
            ticks[i]=Add<Image>("Tick",corner,Vector2.one*.5f,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*62,new(9,17));
            ticks[i].sprite=round;
            ticks[i].type=Image.Type.Sliced;
            ticks[i].pixelsPerUnitMultiplier=6;
            ticks[i].rectTransform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
        }
        face=Add<RawImage>("Librarian",corner,Vector2.one*.5f,Vector2.zero,new(92,92));
        for(int i=0;i<3;i++) faces[i]=Resources.Load<Texture2D>("LibOwl"+i);

        for(int i=0;i<3;i++)
        {
            slots[i]=Add<Image>("Book",transform,Vector2.one,new(-152+i*52,-54),new(52,52));
            slots[i].sprite=book;
            slots[i].rectTransform.localRotation=Quaternion.Euler(0,0,(i-1)*-6);
        }
        for(int i=0;i<ring.Length;i++)
        {
            float a=(90-360f*i/ring.Length)*Mathf.Deg2Rad;
            ring[i]=Add<Image>("Progress",transform,Vector2.one*.5f,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*25,new(4,8));
            ring[i].rectTransform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
        }
        dot=Add<Image>("Aim",transform,Vector2.one*.5f,Vector2.zero,new(7,7));
        dot.sprite=round;
        card=Add<Image>("Tip card",transform,new(.5f,0),new(0,64),new(520,46));
        card.sprite=round;
        card.type=Image.Type.Sliced;
        card.color=new(ink.r,ink.g,ink.b,.78f);
        tip=Text("Tip",card.transform,Vector2.one*.5f,new(0,1),new(900,44),22,cream);
        keys=Text("Keys",transform,new(.5f,0),new(0,24),new(1100,26),15,new(.86f,.89f,1,.72f));
        keys.text="WASD 移動　Shift 踮腳　按住左鍵 / 空白鍵 聚光　E 拿取、歸還　R 重來　Esc 暫停";
        shout=Text("Shout",transform,Vector2.one*.5f,new(0,130),new(1200,180),96,new(1,.86f,.50f));
        shout.fontStyle=FontStyles.Bold;
        title=Text("Title",transform,Vector2.one*.5f,new(0,-165),new(1200,200),52,cream);
        // 過關字放在書桌前緣的底板上，不擋館長和歸位的三本書。
        plate=Add<Image>("Ending",transform,new(.5f,0),new(0,84),new(470,122));
        plate.sprite=round;
        plate.type=Image.Type.Sliced;
        plate.color=new(ink.r,ink.g,ink.b,.86f);
        last=Text("Ending text",plate.transform,Vector2.one*.5f,new(0,1),new(440,112),46,cream);
        plate.gameObject.AddComponent<CanvasGroup>().alpha=0;
        veil=Add<Image>("Veil",transform,Vector2.one*.5f,Vector2.zero,new(6000,6000));
        veil.color=new(.02f,.015f,.06f,1);
        title.transform.SetAsLastSibling();
        shout.transform.SetAsLastSibling();
        Say("");
        foreach(var t in new[]{tip,shout,title,keys,last}) t.gameObject.AddComponent<Shadow>().effectDistance=new(2,-2);
    }

    internal void Title(string text,float seconds) { title.text=text; titleTime=seconds; }
    internal void Ending(string text,string line) { last.text=text+"\n<size=24>"+line+"</size>"; endAge=0; keys.gameObject.SetActive(false); }
    float endAge=-1;
    internal void Shout(string text,float seconds) { shout.text=text; shoutTime=seconds; shake=1; }
    internal void Fade(bool dark) => fadeTarget=dark?1:0;
    internal bool Dark => fade>.98f;

    internal void Say(string text)
    {
        if(current==text) return;
        current=text;
        tip.text=text;
        card.gameObject.SetActive(text.Length>0);
        card.rectTransform.sizeDelta=new(tip.GetPreferredValues(text,1100,44).x+58,46);
        card.rectTransform.localScale=Vector3.one*1.08f;
    }

    internal void Show(float noise,int mood,bool[] home,int carrying,float progress,bool target,float dt)
    {
        int full=Mathf.CeilToInt(noise/100*ticks.Length);
        for(int i=0;i<ticks.Length;i++)
        {
            float k=i/(ticks.Length-1f);
            var c=k<.45f?new Color(.45f,.95f,.78f):k<.75f?new Color(1,.80f,.34f):new Color(1,.38f,.34f);
            ticks[i].color=i<full?c:new Color(.30f,.28f,.48f,.55f);
        }
        face.texture=faces[mood];
        shake=Mathf.MoveTowards(shake,mood==2?.45f:0,dt*2);
        face.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(Time.time*47),Mathf.Cos(Time.time*39))*shake*5;
        Color[] tint={new(.45f,.62f,1),new(.28f,.88f,.80f),new(1,.48f,.36f)};
        for(int i=0;i<3;i++)
        {
            slots[i].color=home[i]?tint[i]:carrying==i?Color.Lerp(tint[i],Color.white,.35f+.35f*Mathf.Sin(Time.time*6)):new Color(.46f,.44f,.72f,.62f);
            slots[i].rectTransform.localScale=Vector3.Lerp(slots[i].rectTransform.localScale,Vector3.one*(home[i]||carrying==i?1.1f:.92f),1-Mathf.Exp(-9*dt));
        }
        for(int i=0;i<ring.Length;i++)
        {
            ring[i].enabled=progress>0;
            ring[i].color=i<progress*ring.Length?new Color(1,.84f,.42f):new Color(1,1,1,.18f);
        }
        dot.color=target?new Color(1,.84f,.42f):new Color(1,1,1,.55f);
        card.rectTransform.localScale=Vector3.Lerp(card.rectTransform.localScale,Vector3.one,1-Mathf.Exp(-12*dt));
        shoutTime-=dt; titleTime-=dt;
        shout.alpha=Mathf.Clamp01(shoutTime*3);
        shout.rectTransform.localScale=Vector3.one*(1+.25f*Mathf.Clamp01(shoutTime-.8f));
        shout.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(Time.time*60)*5*Mathf.Clamp01(shoutTime),130);
        title.alpha=Mathf.Clamp01(titleTime*1.5f);
        if(endAge>=0)
        {
            // 鏡頭先退到看得見整隻館長，字才浮上來。
            endAge+=dt;
            plate.GetComponent<CanvasGroup>().alpha=Mathf.Clamp01((endAge-1.1f)*2.5f);
            plate.rectTransform.anchoredPosition=new(0,84-14*(1-Mathf.SmoothStep(0,1,(endAge-1.1f)*2)));
        }
        fade=Mathf.MoveTowards(fade,fadeTarget,dt*(fadeTarget>0?3:1.1f));
        veil.color=new(.02f,.015f,.06f,fade);
    }

    void OnDestroy() { Destroy(round); Destroy(book); }
}
