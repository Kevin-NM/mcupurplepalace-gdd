using System.Collections.Generic;
using MingChuan.CampusCore;
using MingChuan.Level06_Library;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 左上是「誰快聽見了」，右上是六本書、紙團和藏書票，中間上方是館長說的話與掩護聲，下面是提示。
internal sealed class LibraryHud : MonoBehaviour
{
    internal Canvas canvas;
    readonly Image[] ticks=new Image[20], slots=new Image[LibrarySim.Books], ring=new Image[16];
    readonly Dictionary<string,Texture2D[]> faces=new();
    readonly List<(RectTransform t,Image ear,Image back,Image fill,CanvasGroup g)> marks=new();
    RawImage face; Image card, veil, plate, speech, cover, coverBar, note, noteMark, under;
    TMP_Text tip, shout, title, keys, last, says, who, step, coverText, noteText, paperText, plateText; CanvasGroup speechFade, coverFade, noteFade;
    Image dot, paperIcon; RawImage talker; readonly List<Object> made=new();
    Sprite round, book, earSprite, ringSprite; readonly Sprite[] signs=new Sprite[3];
    float shake, shoutTime, titleTime, fade=1, fadeTarget, speechTime, plateBump, paperBump; int plateSeen, paperSeen;
    string current;

    static readonly Color cream=new(1,.93f,.76f), ink=new(.09f,.05f,.16f), calm=new(.45f,.95f,.78f), warm=new(1,.80f,.34f), hot=new(1,.38f,.34f);
    static readonly Color[] tint={new(.45f,.62f,1),new(.28f,.88f,.80f),new(.50f,.86f,.40f),new(.68f,.54f,1),new(1,.62f,.86f),new(1,.48f,.36f)};

    T Add<T>(string name,Transform parent,Vector2 anchor,Vector2 p,Vector2 size) where T:Graphic
    {
        var g=new GameObject(name,typeof(RectTransform)).AddComponent<T>(); var r=g.rectTransform;
        r.SetParent(parent,false); r.anchorMin=r.anchorMax=anchor; r.anchoredPosition=p; r.sizeDelta=size; g.raycastTarget=false; return g;
    }
    TMP_Text Text(string name,Transform parent,Vector2 anchor,Vector2 p,Vector2 size,float points,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=Add<TextMeshProUGUI>(name,parent,anchor,p,size); t.font=CampusZoneRegistry.Instance.Font; t.fontSize=points; t.color=color; t.alignment=align; t.gameObject.AddComponent<Shadow>().effectDistance=new(2,-2); return t;
    }
    Image Box(string name,Transform parent,Vector2 anchor,Vector2 p,Vector2 size,float alpha) { var i=Add<Image>(name,parent,anchor,p,size); i.sprite=round; i.type=Image.Type.Sliced; i.color=new(ink.r,ink.g,ink.b,alpha); return i; }
    Sprite Cut(string name,Rect? part=null) { var t=Resources.Load<Texture2D>(name); var s=Sprite.Create(t,part??new Rect(0,0,t.width,t.height),Vector2.one*.5f); made.Add(s); return s; }

    Sprite disc; Sprite Disc() { if(disc) return disc; const int n=64; var t=new Texture2D(n,n,TextureFormat.RGBA32,false); var c=new Color32[n*n]; for(int i=0;i<c.Length;i++) { float x=i%n-31.5f,y=i/n-31.5f; c[i]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(31-Mathf.Sqrt(x*x+y*y)))); } t.SetPixels32(c); t.Apply(false,true); made.Add(t); disc=Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f); made.Add(disc); return disc; }
    internal void Build(int listeners)
    {
        canvas=gameObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=500;
        var s=gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution=new(1280,720); s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var tex=Resources.Load<Texture2D>("LibCard"); round=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(27,27,27,27)); made.Add(round);
        book=Cut("LibBookIcon"); earSprite=Cut("LibWingEar"); ringSprite=Cut("LibWingRing"); for(int i=0;i<3;i++) signs[i]=Cut("LibWingPrint",new Rect(549+i*156,1024-481,146,146));
        foreach(var (k,n) in new[]{("owl","LibOwl"),("guard","LibWingGuard"),("worm","LibWingWorm")}) { var f=new Texture2D[3]; for(int i=0;i<3;i++) f[i]=Resources.Load<Texture2D>(n+i); faces[k]=f; }

        // 每個聽得到的人頭上一個耳朵。
        for(int i=0;i<listeners;i++)
        {
            var g=new GameObject("Ear",typeof(RectTransform),typeof(CanvasGroup)); var r=(RectTransform)g.transform; r.SetParent(transform,false); r.anchorMin=r.anchorMax=Vector2.zero; r.sizeDelta=new(44,44);
            var back=Add<Image>("Back",r,Vector2.one*.5f,Vector2.zero,new(50,50)); back.sprite=Disc(); back.color=new(ink.r,ink.g,ink.b,.80f); var fill=Add<Image>("Fill",r,Vector2.one*.5f,Vector2.zero,new(56,56)); fill.sprite=ringSprite; fill.type=Image.Type.Filled; fill.fillMethod=Image.FillMethod.Radial360; fill.fillOrigin=(int)Image.Origin360.Top; var ear=Add<Image>("Ear icon",r,Vector2.one*.5f,Vector2.zero,new(36,36)); ear.sprite=earSprite; marks.Add((r,ear,back,fill,g.GetComponent<CanvasGroup>()));
        }

        var corner=new GameObject("Meter",typeof(RectTransform)).GetComponent<RectTransform>(); corner.SetParent(transform,false); corner.anchorMin=corner.anchorMax=new(0,1); corner.anchoredPosition=new(92,-92);
        for(int i=0;i<ticks.Length;i++)
        {
            float a=(225-270f*i/(ticks.Length-1))*Mathf.Deg2Rad; ticks[i]=Add<Image>("Tick",corner,Vector2.one*.5f,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*62,new(9,17)); ticks[i].sprite=round; ticks[i].type=Image.Type.Sliced; ticks[i].pixelsPerUnitMultiplier=6; ticks[i].rectTransform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
        }
        face=Add<RawImage>("Listener",corner,Vector2.one*.5f,Vector2.zero,new(92,92));
        under=Box("Underfoot",transform,new(0,1),new(92,-184),new(156,50),.72f); who=Text("Who",under.transform,Vector2.one*.5f,new(0,10),new(150,22),15,cream); step=Text("Step",under.transform,Vector2.one*.5f,new(0,-10),new(150,22),14,calm);

        for(int i=0;i<slots.Length;i++) { slots[i]=Add<Image>("Book",transform,Vector2.one,new(-272+i*46,-48),new(46,46)); slots[i].sprite=book; slots[i].rectTransform.localRotation=Quaternion.Euler(0,0,(i-2.5f)*-3); }
        paperIcon=Add<Image>("Paper",transform,Vector2.one,new(-186,-98),new(30,30)); paperIcon.sprite=Cut("LibWingPaper"); paperText=Text("Papers",transform,Vector2.one,new(-146,-98),new(52,28),18,cream,TextAlignmentOptions.Left);
        var stamp=plateIcon=Add<Image>("Plate",transform,Vector2.one,new(-96,-98),new(30,30)); stamp.sprite=Cut("LibWingPlate"); plateText=Text("Plates",transform,Vector2.one,new(-48,-98),new(66,28),18,cream,TextAlignmentOptions.Left);

        speech=Box("Speech",transform,new(.5f,1),new(0,-62),new(620,66),.84f); speechFade=speech.gameObject.AddComponent<CanvasGroup>(); speechFade.alpha=0; talker=Add<RawImage>("Talker",speech.transform,new(0,.5f),new(2,0),new(74,74)); says=Text("Says",speech.transform,Vector2.one*.5f,new(18,0),new(560,60),22,cream);
        cover=Box("Cover",transform,new(.5f,1),new(0,-128),new(250,42),.82f); coverFade=cover.gameObject.AddComponent<CanvasGroup>(); coverFade.alpha=0; coverText=Text("Cover text",cover.transform,Vector2.one*.5f,new(0,5),new(240,26),18,warm); coverBar=Add<Image>("Cover bar",cover.transform,new(.5f,0),new(0,8),new(210,5)); coverBar.color=warm;
        note=Box("Card",transform,new(1,.5f),new(-136,60),new(236,116),1); note.color=new(.98f,.92f,.76f,.96f); noteFade=note.gameObject.AddComponent<CanvasGroup>(); noteFade.alpha=0; noteMark=Add<Image>("Mark",note.transform,new(0,.5f),new(48,-10),new(68,68)); noteText=Text("Card text",note.transform,Vector2.one*.5f,new(42,-10),new(140,80),21,new(.30f,.14f,.22f)); noteText.GetComponent<Shadow>().enabled=false; var head=cardHead=Text("Card head",note.transform,new(.5f,1),new(0,-17),new(200,24),15,new(.55f,.16f,.24f)); head.GetComponent<Shadow>().enabled=false; head.text="索　書　號";

        for(int i=0;i<ring.Length;i++) { float a=(90-360f*i/ring.Length)*Mathf.Deg2Rad; ring[i]=Add<Image>("Progress",transform,Vector2.one*.5f,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*25,new(4,8)); ring[i].rectTransform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90); }
        dot=Add<Image>("Aim",transform,Vector2.one*.5f,Vector2.zero,new(7,7)); dot.sprite=round;
        card=Box("Tip card",transform,new(.5f,0),new(0,64),new(520,46),.78f); tip=Text("Tip",card.transform,Vector2.one*.5f,new(0,1),new(1100,44),22,cream);
        keys=Text("Keys",transform,new(.5f,0),new(0,24),new(1200,26),15,new(.86f,.89f,1,.72f)); keys.text=Thumbs.On || Drill.On?"":"WASD 移動　Shift 踮腳　按住左鍵 / 空白鍵 聚光　E 拿取　F 丟紙團　R 回到這一區入口　Esc 暫停";
        shout=Text("Shout",transform,Vector2.one*.5f,new(0,130),new(1200,180),96,new(1,.86f,.50f)); shout.fontStyle=FontStyles.Bold;
        title=Text("Title",transform,Vector2.one*.5f,new(0,-165),new(1200,200),52,cream);
        // 過關字放在書桌前緣的底板上，不擋館長和歸位的書。
        plate=Box("Ending",transform,new(.5f,0),new(0,96),new(600,142),.88f); last=Text("Ending text",plate.transform,Vector2.one*.5f,new(0,1),new(580,134),44,cream); plate.gameObject.AddComponent<CanvasGroup>().alpha=0;
        veil=Add<Image>("Veil",transform,Vector2.one*.5f,Vector2.zero,new(6000,6000)); veil.color=new(.02f,.015f,.06f,1); title.transform.SetAsLastSibling(); shout.transform.SetAsLastSibling(); Say("");
        if(Thumbs.On) Roomy(corner);
    }
    /// 觸控：左上角讓給暫停鍵，字放大，瀏海避開，提示讓出右下的鍵。
    void Roomy(RectTransform corner)
    {
        var e=Thumbs.Edge; corner.anchoredPosition=new(e.x+226,-92); under.rectTransform.anchoredPosition=new(e.x+226,-190); under.rectTransform.sizeDelta=new(232,62); who.rectTransform.sizeDelta=step.rectTransform.sizeDelta=new(228,28); who.fontSize=20; step.fontSize=18; who.rectTransform.anchoredPosition=new(0,13); step.rectTransform.anchoredPosition=new(0,-13);
        foreach(var g in new Graphic[]{slots[0],slots[1],slots[2],slots[3],slots[4],slots[5],paperIcon,paperText,plateIcon,plateText,note}) g.rectTransform.anchoredPosition+=new Vector2(-e.z,0); paperText.fontSize=plateText.fontSize=22; paperText.rectTransform.sizeDelta=new(60,30); plateText.rectTransform.sizeDelta=new(76,30);
        coverText.fontSize=22; coverText.rectTransform.sizeDelta=new(290,30); cover.rectTransform.sizeDelta=new(300,48); says.fontSize=24; tip.fontSize=24; tip.textWrappingMode=TextWrappingModes.Normal;
        note.rectTransform.anchoredPosition+=new Vector2(-14,46); note.rectTransform.sizeDelta=new(264,124); cardHead.fontSize=18; noteText.rectTransform.sizeDelta=new(170,84);
    }
    Image plateIcon; TMP_Text cardHead;

    internal void Title(string text,float seconds) { title.text=text; titleTime=seconds; }
    internal void Ending(string text,string line) { last.text=text+"\n<size=23>"+line+"</size>"; endAge=0; }
    /// 收場時只留下館長的話。
    internal void Bare() { keys.gameObject.SetActive(false); under.gameObject.SetActive(false); face.transform.parent.gameObject.SetActive(false); paperIcon.gameObject.SetActive(false); paperText.gameObject.SetActive(false); dot.gameObject.SetActive(false); speechTime=0; }
    float endAge=-1; int stepShown=-1;
    internal void Shout(string text,float seconds) { shout.text=text; shoutTime=seconds; shake=1; }
    internal void Fade(bool dark) => fadeTarget=dark?1:0;
    internal void Speak(string text,float seconds) { says.text=text; speechTime=seconds; speech.rectTransform.sizeDelta=new(Mathf.Clamp(says.GetPreferredValues(text,900,60).x+130,360,960),66); says.rectTransform.sizeDelta=new(speech.rectTransform.sizeDelta.x-96,60); }
    internal bool Speaking => speechTime>0;

    internal void Say(string text)
    {
        if(current==text) return; current=text; tip.text=text; card.gameObject.SetActive(text.Length>0); float wide=tip.GetPreferredValues(text,1100,44).x; card.rectTransform.sizeDelta=new(wide+58,46); if(Thumbs.On) { bool two=wide>540; wide=two?Mathf.Max(300,wide*.5f+44):wide; tip.rectTransform.sizeDelta=new(wide+8,two?70:44); card.rectTransform.sizeDelta=new(wide+54,two?78:50); card.rectTransform.anchoredPosition=new(-22,two?66:52); } card.rectTransform.localScale=Vector3.one*1.08f;
    }

    static string Kind(Listener e) => e==null || e.kind==EarKind.Owl?"owl":e.kind==EarKind.Worm?"worm":"guard";
    static string Name(Listener e) => e==null?"沒有人在聽":e.kind switch { EarKind.Owl=>"館長", EarKind.Worm=>"書蟲", EarKind.Walker=>"夢遊警衛", _=>"打瞌睡的警衛" };
    static readonly string[] floors={"地毯","木地板","會叫的木板","磁磚","石板","紙階"};

    internal void Show(LibrarySim sim,Camera eye,Vector3 origin,float progress,bool target,float dt)
    {
        // 臉和刻度永遠是「現在最警覺的那一個」；都很安靜的時候，顯示最近的耳朵。
        Listener top=null; float best=-1; foreach(var e in sim.ears) { if(e.room!=sim.Room) continue; float k=e.alert*10+1/(1+LibMath.Flat(e.pos,sim.pos)); if(k>best) { best=k; top=e; } } if(sim.scold>0) top=sim.caughtBy;
        float level=sim.scold>0?100:top?.alert??0; int mood=level>70?2:level>30?1:0, full=Mathf.CeilToInt(level/100*ticks.Length);
        for(int i=0;i<ticks.Length;i++) { float k=i/(ticks.Length-1f); ticks[i].color=i<Mathf.Max(1,full)?(k<.45f?calm:k<.75f?warm:hot):new Color(.30f,.28f,.48f,.55f); }
        face.texture=faces[Kind(top)][mood]; shake=Mathf.MoveTowards(shake,mood==2?.45f:0,dt*2); face.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(Time.time*47),Mathf.Cos(Time.time*39))*shake*5;
        who.text=Name(top); var g=sim.Under(sim.pos); var (walk,soft)=LibrarySim.Loud(g); float r=sim.sneaking?soft:walk; int ground=(int)g*2+(sim.sneaking?1:0); if(ground!=stepShown) { stepShown=ground; step.text=$"{floors[(int)g]}　傳 {r:0.#} 公尺"; } step.color=sim.Masked?warm:r<2?calm:r<7?warm:hot;

        for(int i=0;i<marks.Count;i++)
        {
            var (t,ear,back,fill,fadeOut)=marks[i]; var e=sim.ears[i]; bool on=e.room==sim.Room && !sim.finished && sim.scold<=0 && LibMath.Flat(e.pos,sim.pos)<15; float a=0;
            if(on)
            {
                var v=eye.WorldToViewportPoint(origin+LibraryFolk.Head(e)+Vector3.up*(e.kind==EarKind.Worm?.62f:.72f)); bool ahead=v.z>0 && v.x>.02f && v.x<.98f && v.y>.02f && v.y<.98f; var size=((RectTransform)transform).rect.size; Vector2 p;
                if(ahead) p=new(v.x*size.x,Mathf.Clamp(v.y*size.y,40,size.y-(Mathf.Abs(v.x-.5f)<.36f && speechFade.alpha>.05f?126:40))); else { Vector3 d=eye.transform.InverseTransformPoint(origin+LibraryFolk.Head(e)); var q=new Vector2(d.x,d.z>0?d.y:-1).normalized; p=size/2+new Vector2(q.x*size.x*.40f,q.y*size.y*.34f); }
                t.anchoredPosition=p; float near=Mathf.Clamp01(1.2f-LibMath.Flat(e.pos,sim.pos)/14); a=ahead?Mathf.Max(.62f*near+.30f,e.alert/60):e.alert/45; t.localScale=Vector3.one*(.86f+.30f*Mathf.Clamp01(e.alert/80)+(e.calm>.4f?.12f:0));
            }
            fadeOut.alpha=Mathf.MoveTowards(fadeOut.alpha,Mathf.Clamp01(a),dt*5); fill.fillAmount=Mathf.Max(.04f,e.alert/100); var c=e.alert<30?calm:e.alert<70?warm:hot; fill.color=c; ear.color=sim.Masked?new Color(1,1,1,.30f):Color.Lerp(cream,c,Mathf.Clamp01(e.alert/40));
        }

        for(int i=0;i<slots.Length;i++)
        {
            bool home=sim.returned[i],mine=sim.carrying==i; slots[i].color=home?tint[i]:mine?Color.Lerp(tint[i],Color.white,.35f+.35f*Mathf.Sin(Time.time*6)):new Color(.46f,.44f,.72f,.62f); slots[i].rectTransform.localScale=Vector3.Lerp(slots[i].rectTransform.localScale,Vector3.one*(home||mine?1.08f:.90f),1-Mathf.Exp(-9*dt));
        }
        int n=0; foreach(bool b in sim.plates) if(b) n++; if(n!=plateSeen) { plateSeen=n; plateBump=1; } if(sim.papers!=paperSeen) { paperSeen=sim.papers; paperBump=1; } plateBump=Mathf.MoveTowards(plateBump,0,dt*2); paperBump=Mathf.MoveTowards(paperBump,0,dt*3);
        if(string.IsNullOrEmpty(plateText.text) || plateBump>0) plateText.text=$"{n}/{sim.plates.Length}"; plateText.rectTransform.localScale=Vector3.one*(1+.5f*plateBump); if(string.IsNullOrEmpty(paperText.text) || paperBump>0) paperText.text="×"+sim.papers; paperText.rectTransform.localScale=Vector3.one*(1+.4f*paperBump); paperIcon.color=new Color(1,1,1,sim.papers>0?1:.4f);

        bool covered=sim.Masked && sim.scold<=0; coverFade.alpha=Mathf.MoveTowards(coverFade.alpha,covered?1:0,dt*6); if(covered) { coverText.text=sim.chase?"天快亮了，可以跑！":sim.Room==Hall.Maze?"書架在滑，可以跑":"雷聲蓋過去了，快走"; coverBar.rectTransform.sizeDelta=new(210*(sim.chase?1:sim.Room==Hall.Maze?sim.SlideLeft:sim.ThunderPart),5); }
        cover.rectTransform.anchoredPosition=new(0,speechFade.alpha>.05f?-128:-52);
        bool cards=sim.cardRead && sim.Room==Hall.Maze && sim.carrying!=(int)Tome.Index && !sim.returned[(int)Tome.Index]; noteFade.alpha=Mathf.MoveTowards(noteFade.alpha,cards?1:0,dt*4); if(cards) { var f=sim.map.finds[sim.answer]; noteMark.sprite=signs[f.mark]; noteText.text=$"第{"一二三四"[f.row]}排\n<size={Thumbs.Pick(17,19)}>{(f.side>0?"靠大廳那一面":"靠裡面那一面")}</size>"; noteText.fontSize=24; note.rectTransform.localScale=Vector3.one*(1+.25f*Mathf.Clamp01(sim.cardShow-5)); }

        for(int i=0;i<ring.Length;i++) { ring[i].enabled=progress>0; ring[i].color=i<progress*ring.Length?new Color(1,.84f,.42f):new Color(1,1,1,.18f); }
        dot.color=target?new Color(1,.84f,.42f):new Color(1,1,1,.55f); card.rectTransform.localScale=Vector3.Lerp(card.rectTransform.localScale,Vector3.one,1-Mathf.Exp(-12*dt));
        speechTime-=dt; speechFade.alpha=Mathf.MoveTowards(speechFade.alpha,speechTime>0?1:0,dt*5); talker.texture=faces["owl"][sim.Count>=3?1:0];
        shoutTime-=dt; titleTime-=dt; shout.alpha=Mathf.Clamp01(shoutTime*3); shout.rectTransform.localScale=Vector3.one*(1+.25f*Mathf.Clamp01(shoutTime-.8f)); shout.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(Time.time*60)*5*Mathf.Clamp01(shoutTime),130); title.alpha=Mathf.Clamp01(titleTime*1.5f);
        if(endAge>=0) { endAge+=dt; plate.GetComponent<CanvasGroup>().alpha=Mathf.Clamp01(endAge*2.5f); plate.rectTransform.anchoredPosition=new(0,96-14*(1-Mathf.SmoothStep(0,1,endAge*2))); }
        fade=Mathf.MoveTowards(fade,fadeTarget,dt*(fadeTarget>0?3:1.1f)); veil.color=new(.02f,.015f,.06f,fade);
    }

    void OnDestroy() { foreach(var o in made) Destroy(o); }
}
