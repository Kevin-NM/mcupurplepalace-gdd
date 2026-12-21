using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level11_Teaching
{
/// 午後的 EE-008 階梯教室：模型、光、同學與教授，以及 15 個可以開關的異常。
/// Normal() 把所有異常會動到的東西放回原狀，每一節開始前都會先呼叫。
internal sealed class ExamHall : PaintedStage
{
    internal static readonly V Spawn=new(0,2.1f,1.25f), BoxAt=new(-.45f,1.055f,11.85f), DoorAt=new(0,3.15f,.05f), ClockAt=new(2.85f,4.25f,14.56f),
        ProfAt=new(2.3f,0,12.9f), FloatAt=new(-2.6f,3.05f,8.6f), EyeAt=new(-9.2f,3.7f,10.4f), FanSwirl=new(2.8f,0,8.2f), ShadeAt=new(5.05f,2.35f,14.585f);
    internal const float Front=14.6f, SunPower=4200;
    internal const int Clock=0, Flip=1, Banana=2, Endless=3, Eye=4, Float=5, Stare=6, BigBox=7, Magenta=8, Peek=9, Sign=10, Boxes=11, Fan=12, Shadow=13, Hot=14, Count=15;
    internal static readonly string[] names={"時鐘倒轉","教授倒立","筆變香蕉","9999 分鐘","窗外紫眼","課桌飄浮","同學盯人","超大交卷箱","洋紅閃燈","偷看答案","快點翹課","全班紙箱","考卷龍捲風","紫霧影子","離譜氣溫"};
    internal static readonly string[] reveal={
        "牆上的時鐘倒著狂轉","教授倒立在講台旁邊監考","大家手上的筆都變成了香蕉","黑板寫著「期末考 9999 分鐘」","窗外有一顆巨大的紫色眼睛在看你",
        "一張課桌飄在半空中自轉","貓同學轉過頭來一直盯著你","交卷箱變得比教授還大","日光燈一直閃洋紅色","黑板多了一行「你後面有人在偷看答案」",
        "黑板上方的標語變成「快點翹課」","全班同學都變成了紙箱","吊扇狂轉，考卷在空中打轉","教授的影子是一隻紫霧怪","黑板上的氣溫寫著 {0}"};
    internal const string MainText="期末考　60 分鐘", SignText="誠 實 作 答", PeekText="你後面有人在偷看答案";
    static readonly (string kind,int row,float x)[] seats={("Rabbit",0,-3.3f),("Cat",1,1.8f),("Dog",1,-4.8f),("Penguin",2,-1.8f),("Frog",2,4.8f),("Panda",3,3.3f),("Hamster",3,-3.3f)};
    internal const int Starer=1;
    static readonly Color TempInk=new(.98f,.94f,.66f), Chalk=new(.95f,.96f,.92f), Pink=new(1,.70f,.80f), Tube=new(.95f,.98f,1), Pinkish=new(1,.12f,.78f);

    internal Camera view;
    internal int odd=-1;
    internal readonly ExamStandee[] kids=new ExamStandee[7];
    internal ExamStandee prof;
    readonly Transform[] pencils=new Transform[7], bananas=new Transform[7], boxes=new Transform[7];
    internal readonly V[] tips=new V[7];
    internal Transform box, door, bell, floatDesk, shade;
    Transform hour, minute, second, eyeIris;
    readonly List<Transform> blades=new(), swirl=new();
    internal readonly List<Transform> planes=new();
    GameObject sky, eyeSky, eyeWhite, goo, beyond;
    internal TMP_Text boardMain, boardPeriod, boardPeek, boardTemp, boardHint, boardDuty, sign;
    readonly List<Light> tubes=new();
    Light sun;
    Material lampGlow, mistGlow, doorGlow;
    readonly List<(Transform t,V home,float seed)> mist=new();
    internal ParticleSystem sparkle, confetti, dust;
    TMP_FontAsset chalkFont;
    float age, clockSpin;
    V irisHome;
    internal float fog=1, glory, doorOpen, ring, flash;
    internal string tempText="", hotText="";
    internal bool HasTemp => tempText.Length>0;

    internal TMP_Text Text3(Transform parent,V p,Vector2 size,float points,Color color,Quaternion turn,bool chalk=false)
    {
        var t=new GameObject("Print").AddComponent<TextMeshPro>();
        t.transform.SetParent(parent,false);
        t.transform.localPosition=p;
        t.transform.localRotation=turn;
        t.rectTransform.sizeDelta=size;
        t.font=chalk && chalkFont?chalkFont:CampusZoneRegistry.Instance.Font;
        t.fontSize=points;
        t.alignment=TextAlignmentOptions.Center;
        t.color=color;
        t.enableWordWrapping=false;
        return t;
    }

    internal void Build(float temperature)
    {
        Load("Exam");
        var cls=Load("Class");
        foreach(Transform t in cls) t.gameObject.SetActive(false);
        foreach(var n in new[]{"Sky","Eye_Sky","Eye_White","Eye_Iris","Lamps","Exit","Goo_Door"}) Shadows(Find(n),false);
        Slime();
        view=View("Exam eye",62,60,"ExamGrade");
        view.nearClipPlane=.03f;
        Lights();
        Props();
        Cast();
        Writing(temperature);
        Mist();
        sparkle=Puffs("Sparkle",new Color(1.4f,1.25f,.8f),1.0f,.10f,.6f,-.05f,"LibStar");
        dust=Puffs("Dust",new Color(.55f,.50f,.40f),6f,.03f,.05f,-.004f);
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.12f,6,.35f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.85f,.40f),new Color(.50f,.80f,1));
        Normal();
        Tick(0,Spawn+V.up*1.5f);
    }

    void Slime()
    {
        var mat=Keep(new Material(Resources.Load<Shader>("LibraryGoo")));
        mat.SetFloat("_Level",.85f);
        foreach(var r in GetComponentsInChildren<Renderer>(true))
        {
            var s=r.sharedMaterials; bool any=false;
            for(int i=0;i<s.Length;i++) if(s[i]==Paint("LibGoo")) { s[i]=mat; any=true; }
            if(any) r.sharedMaterials=s;
        }
        goo=Find("Goo_Door").gameObject;
    }

    void Lights()
    {
        // 午後的太陽從左邊窗外斜斜照進來，窗框的影子落在桌上與走道。
        sun=Lamp("Sun",LightType.Spot,new(-19,15,12.5f),new Color(1,.86f,.62f),SunPower,70);
        sun.transform.localRotation=Quaternion.LookRotation(new V(-2.2f,.8f,8.6f)-sun.transform.localPosition);
        sun.spotAngle=34; sun.innerSpotAngle=24; // 窄一點，光只從窗戶落在左半邊的桌面與走道，不會漏到天花板和右牆
        Sharp(sun);
        foreach(float z in new[]{3.6f,6.8f,10.0f,13.0f})
            foreach(float x in new[]{-3.6f,3.6f}) tubes.Add(Lamp("Tube",LightType.Point,new(x,5.45f,z),Tube,3.4f,8));
        tubes.Add(Lamp("Board light",LightType.Point,new(0,4.6f,12.6f),Tube,3.2f,7));
        lampGlow=Skin(Find("Lamps"),"LibGlow");
        Paint("LibDaySky"); Paint("LibEyeSky"); Paint("LibExitSign");
        doorGlow=Glow(0,new Color(.30f,.08f,.45f),soft);
        beyond=Card("Beyond",Square(3.2f),doorGlow);
        beyond.transform.localPosition=new V(0,3.2f,-.5f);
    }

    void Props()
    {
        var face=Take("Clock_Body"); face.localPosition=ClockAt;
        hour=Take("Clock_Hour"); minute=Take("Clock_Minute"); second=Take("Clock_Second");
        foreach(var h in new[]{face,hour,minute,second}) { h.localPosition=ClockAt; h.localScale=V.one*1.45f; } // 大時鐘，從最後面也看得到指針
        box=Take("Box"); box.localPosition=BoxAt;
        Fit(Text3(box,new(0,.17f,-.178f),new(.30f,.12f),.95f,new Color(.12f,.10f,.10f),Quaternion.identity)).text="交卷處";
        foreach(float x in new[]{-2.8f,2.8f})
        {
            Copy("Fan_Body",transform).localPosition=new(x,5.8f,8.2f);
            var b=Copy("Fan_Blades",transform); b.localPosition=new(x,5.18f,8.2f); blades.Add(b);
        }
        Hide("Fan_Body","Fan_Blades");
        floatDesk=Take("Float_Desk"); floatDesk.localPosition=FloatAt; floatDesk.localScale=V.one*1.35f;
        sky=Find("Sky").gameObject; eyeSky=Find("Eye_Sky").gameObject; eyeWhite=Find("Eye_White").gameObject; eyeIris=Take("Eye_Iris"); irisHome=eyeIris.localPosition;
        door=Take("Door_Leaf");
        bell=Take("Bell");
        for(int i=0;i<24;i++) { var p=Copy("Plane",transform); p.gameObject.SetActive(false); planes.Add(p); }
        Hide("Plane");
        // 教授的影子：印在前牆上的墨色剪影，只有異常時出現。
        var ink=Keep(new Material(Resources.Load<Shader>("LibraryInk")));
        ink.SetFloat("_Mode",0); ink.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibShade")); ink.SetColor("_Color",new Color(.30f,.22f,.40f,.88f));
        shade=Card("Shade",Square(2.8f),ink).transform; shade.localPosition=ShadeAt;
        // 吊扇底下打轉的考卷
        var paper=Sheet(new(-.15f,-.21f,0),new(.15f,-.21f,0),new(.15f,.21f,0),new(-.15f,.21f,0));
        paper.uv=new[]{new Vector2(0,.5f),new(.5f,.5f),new(.5f,1),new(0,1)};
        for(int i=0;i<26;i++) { var f=Card("Flying paper",paper,Paint("LibExam")).transform; f.localScale=V.one*1.5f; swirl.Add(f); }
    }

    internal static (V seat,V tip) Seat(int row,float x)
    {
        float y0=2.4f+2*row, h=2.1f-.45f*(row+1);
        return (new V(x,h+.47f,y0+.98f),new V(x+.07f,h+.765f,y0+1.60f));
    }

    void Cast()
    {
        for(int i=0;i<seats.Length;i++)
        {
            var (kind,row,x)=seats[i];
            var k=new GameObject(kind).AddComponent<ExamStandee>();
            k.transform.SetParent(transform,false);
            k.Build(this,kind,3,false);
            var (seat,tip)=Seat(row,x);
            k.transform.localPosition=seat; k.baseYaw=180;
            kids[i]=k; tips[i]=tip;
            pencils[i]=Copy("Pencil",transform); pencils[i].localPosition=tip;
            bananas[i]=Copy("Banana",transform); bananas[i].localPosition=tip; bananas[i].localScale=V.one*1.8f;
            boxes[i]=Copy("Kid_Box",transform); boxes[i].localPosition=seat-V.up*.02f; boxes[i].localScale=V.one*1.15f;
        }
        Hide("Pencil","Banana","Kid_Box");
        prof=new GameObject("Professor").AddComponent<ExamStandee>();
        prof.transform.SetParent(transform,false);
        prof.Build(this,"Prof",2,true);
        prof.transform.localPosition=ProfAt; prof.transform.localScale=V.one*1.22f; prof.proctor=true; prof.height=1.96f; prof.baseYaw=-8;
    }

    void Writing(float temperature)
    {
        chalkFont=TMP_FontAsset.CreateFontAsset("DFKai-SB","Regular",90);
        if(chalkFont) Keep(chalkFont);
        var flat=Quaternion.identity;
        float z=Front-.035f;
        // 黑板分成互不重疊的框（左上節數、右上值日生與氣溫、中間標題、下方兩行），框內自動縮字，永遠不會蓋到別段或超出黑板。
        boardPeriod=Slot(new(-2.62f,2.98f),new(1.5f,.42f),3.0f,Chalk);
        boardMain=Slot(new(-.15f,2.30f),new(4.5f,.56f),4.6f,Chalk);
        boardHint=Slot(new(-1.0f,1.76f),new(3.0f,.32f),2.5f,new Color(.90f,.92f,.86f)); boardHint.text="寫完的人請把考卷交到講台";
        boardPeek=Slot(new(-1.0f,1.32f),new(3.4f,.34f),3.0f,Pink); boardPeek.text=PeekText;
        bool known=!float.IsNaN(temperature);
        tempText=known?$"今日氣溫 {temperature:0}°C":"";
        hotText=known?(temperature>=15?"-99°C":"88°C"):"";
        boardDuty=Slot(new(2.62f,3.12f),new(1.5f,.24f),1.9f,new Color(.88f,.92f,.84f)); boardDuty.text="值日生　小熊";
        boardTemp=Slot(new(2.62f,2.82f),new(1.5f,.30f),2.2f,TempInk);
        sign=Fit(Text3(transform,new(0,4.25f,Front-.072f),new(3.22f,.64f),5.8f,new Color(.62f,.10f,.10f),flat));
        Fit(Text3(transform,new(0,.62f,11.682f),new(1.05f,.28f),1.7f,new Color(.20f,.30f,.55f),flat)).text="電機系　EE";
        Fit(Text3(transform,new(-1.7f,3.65f,.064f),new(.54f,.24f),1.35f,new Color(.18f,.20f,.26f),Quaternion.Euler(0,180,0))).text="考場　第 8 號";
        Period(1);
    }

    static TMP_Text Fit(TMP_Text t) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.4f; t.overflowMode=TextOverflowModes.Overflow; return t; }

    TMP_Text Slot(Vector2 at,Vector2 size,float points,Color color) => Fit(Text3(transform,new V(at.x,at.y,Front-.035f),size,points,color,Quaternion.identity,true));

    /// 黑板可寫的範圍（框內留 5 公分）。
    internal static readonly Rect BoardArea=new(-3.55f,1.05f,7.1f,2.30f);

    /// 每段黑板字實際畫出來的範圍，測試用來確認互不重疊、也不超出黑板。
    internal List<(string name,Rect box)> BoardRects()
    {
        var list=new List<(string,Rect)>();
        foreach(var (n,t) in new[]{("節數",boardPeriod),("標題",boardMain),("交卷",boardHint),("偷看",boardPeek),("值日生",boardDuty),("氣溫",boardTemp)})
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue;
            t.ForceMeshUpdate();
            var b=t.textBounds; var c=t.transform.localPosition+b.center;
            list.Add((n,new Rect(c.x-b.size.x/2,c.y-b.size.y/2,b.size.x,b.size.y)));
        }
        return list;
    }

    internal void Period(int n) => boardPeriod.text=$"第 {n} 節";

    void Mist()
    {
        // 後門附近和角落淡淡的紫霧，連對五節才會散。
        mistGlow=Glow(7,Color.black,soft);
        var quad=Square(1);
        V[] spots={new(-1.3f,2.6f,.4f),new(1.3f,2.7f,.4f),new(0,4.4f,.3f),new(-5.6f,2.8f,.6f),new(5.6f,2.8f,.6f),new(-5.8f,5.2f,3f),new(5.8f,5.2f,3f),new(-5.8f,.8f,14.2f),new(5.9f,.6f,14.0f),new(0,5.5f,14.2f)};
        for(int i=0;i<spots.Length;i++) mist.Add((Card("Mist",quad,mistGlow).transform,spots[i],i*1.7f));
    }

    // ---------------------------------------------------------------- anomalies
    internal void Normal()
    {
        odd=-1; clockSpin=0; flash=0;
        prof.flipped=false; prof.Normal();
        for(int i=0;i<kids.Length;i++)
        {
            kids[i].gameObject.SetActive(true); kids[i].Normal();
            pencils[i].gameObject.SetActive(true); bananas[i].gameObject.SetActive(false); boxes[i].gameObject.SetActive(false);
        }
        floatDesk.gameObject.SetActive(false);
        sky.SetActive(true); eyeSky.SetActive(false); eyeWhite.SetActive(false); eyeIris.gameObject.SetActive(false);
        box.localScale=V.one;
        boardMain.text=MainText;
        boardPeek.gameObject.SetActive(false);
        sign.text=SignText;
        boardTemp.text=tempText; boardTemp.fontSizeMax=2.2f; boardTemp.color=TempInk;
        shade.gameObject.SetActive(false);
        foreach(var s in swirl) s.gameObject.SetActive(false);
        foreach(var l in tubes) l.color=Tube;
        lampGlow.SetColor("_Tint",Color.white);
    }

    internal void Apply(int id)
    {
        Normal();
        odd=id;
        switch(id)
        {
            case Flip: prof.flipped=true; break;
            case Banana: for(int i=0;i<7;i++) { pencils[i].gameObject.SetActive(false); bananas[i].gameObject.SetActive(true); } break;
            case Endless: boardMain.text="期末考　9999 分鐘"; break;
            case Eye: sky.SetActive(false); eyeSky.SetActive(true); eyeWhite.SetActive(true); eyeIris.gameObject.SetActive(true); break;
            case Float: floatDesk.gameObject.SetActive(true); break;
            case Stare: kids[Starer].staring=true; kids[Starer].Face(1); break;
            case BigBox: box.localScale=V.one*3.6f; break;
            case Peek: boardPeek.gameObject.SetActive(true); break;
            case Sign: sign.text="快 點 翹 課"; break;
            case Boxes: for(int i=0;i<7;i++) { kids[i].gameObject.SetActive(false); pencils[i].gameObject.SetActive(false); boxes[i].gameObject.SetActive(true); } break;
            case Fan: foreach(var s in swirl) s.gameObject.SetActive(true); break;
            case Shadow: shade.gameObject.SetActive(true); break;
            case Hot: boardTemp.text=$"今日氣溫 {hotText}"; boardTemp.fontSizeMax=2.9f; boardTemp.color=hotText.StartsWith("-")?new Color(.62f,.86f,1):new Color(1,.56f,.46f); break;
        }
    }

    internal string Reveal(int id) => id==Hot?string.Format(reveal[id],hotText):reveal[id];

    /// 異常會動到的所有狀態，測試用來確認關掉之後完全還原。
    internal string State()
    {
        var s=new System.Text.StringBuilder();
        s.Append(prof.flipped).Append(prof.CurrentFace);
        for(int i=0;i<7;i++) s.Append(kids[i].gameObject.activeSelf?1:0).Append(kids[i].staring?1:0).Append(kids[i].CurrentFace).Append(pencils[i].gameObject.activeSelf?1:0).Append(bananas[i].gameObject.activeSelf?1:0).Append(boxes[i].gameObject.activeSelf?1:0);
        s.Append('|').Append(floatDesk.gameObject.activeSelf).Append(sky.activeSelf).Append(eyeSky.activeSelf).Append(eyeWhite.activeSelf).Append(eyeIris.gameObject.activeSelf);
        s.Append('|').Append(box.localScale.ToString("F2")).Append(boardMain.text).Append(boardPeek.gameObject.activeSelf).Append(sign.text).Append(boardTemp.text).Append(boardTemp.fontSizeMax).Append(boardTemp.color);
        s.Append('|').Append(shade.gameObject.activeSelf).Append(swirl[0].gameObject.activeSelf).Append(tubes[0].color).Append(lampGlow.GetColor("_Tint")).Append(odd);
        return s.ToString();
    }

    /// 異常的焦點，測試用來確認從出生點看得到。
    internal V Focus(int id) => id switch
    {
        Clock => ClockAt, Flip => ProfAt+V.up*1.0f, Banana => tips[3]+V.up*.25f, Endless => boardMain.transform.localPosition, Eye => EyeAt, Float => FloatAt,
        Stare => kids[Starer].transform.localPosition+V.up*.86f, BigBox => BoxAt+V.up*.6f, Magenta => new V(0,5.4f,10), Peek => boardPeek.transform.localPosition,
        Sign => sign.transform.localPosition, Boxes => kids[Starer].transform.localPosition+V.up*.3f, Fan => FanSwirl+V.up*3, Shadow => ShadeAt, _ => boardTemp.transform.localPosition
    };

    // ---------------------------------------------------------------- walking
    static readonly Rect[] walk={new(-5.8f,.45f,11.6f,1.88f),new(-.66f,2.2f,1.32f,8.8f),new(-5.8f,10.9f,11.6f,3.25f)};
    static readonly Rect[] solids={new(-1.08f,11.5f,2.16f,1.06f),new(1.9f,12.6f,.8f,.6f),new(-1.95f,13.05f,.7f,.7f),new(5.2f,13.8f,.8f,.8f)};

    internal static float Ground(V p)
    {
        if(p.z<2.4f) return 2.1f;
        if(p.z<10.4f)
        {
            int r=Mathf.Clamp((int)((p.z-2.4f)/2),0,3); float h=2.1f-.45f*(r+1);
            return p.z-2.4f-2*r<1?h+.225f:h;
        }
        return p.z<10.9f?.15f:0;
    }

    static bool Free(V p)
    {
        var q=new Vector2(p.x,p.z); bool inside=false;
        foreach(var r in walk) inside|=r.Contains(q);
        if(!inside) return false;
        foreach(var s in solids) if(s.Contains(q)) return false;
        return true;
    }

    internal static V Collide(V from,V to)
    {
        if(Free(to)) return to;
        var a=new V(to.x,to.y,from.z); if(Free(a)) return a;
        var b=new V(from.x,to.y,to.z); if(Free(b)) return b;
        return from;
    }

    // ---------------------------------------------------------------- every frame
    internal void Tick(float dt,V eye)
    {
        age+=dt;
        // 時鐘永遠停在兩點四十，只有秒針在走；異常時整組倒著狂轉。
        if(odd==Clock) clockSpin+=dt*620;
        float sec=Mathf.Floor(age)%60;
        hour.localRotation=Quaternion.Euler(0,0,-80+clockSpin/12);
        minute.localRotation=Quaternion.Euler(0,0,-240+clockSpin);
        second.localRotation=Quaternion.Euler(0,0,-6*sec+clockSpin*3);
        float spin=odd==Fan?1500:110;
        for(int i=0;i<blades.Count;i++) blades[i].localRotation=Quaternion.Euler(0,(age*spin+i*40)%360,0);
        if(odd==Fan)
            for(int i=0;i<swirl.Count;i++)
            {
                float a=age*3.0f+i*.53f, rise=(age*.36f+i*.0961f)%1, r=.7f+.9f*rise;
                swirl[i].localPosition=FanSwirl+new V(Mathf.Cos(a)*r,1.4f+rise*3.6f,Mathf.Sin(a)*r);
                swirl[i].localRotation=Quaternion.Euler(age*200+i*30,a*57,age*130+i*50);
            }
        for(int i=0;i<7;i++)
        {
            var wig=Quaternion.Euler(-34+5*Mathf.Sin(age*8.5f+i*1.3f),i*25,7*Mathf.Sin(age*6.1f+i));
            pencils[i].localRotation=wig;
            bananas[i].localRotation=Quaternion.Euler(-22+9*Mathf.Sin(age*5+i),i*25,12*Mathf.Sin(age*4+i));
        }
        if(odd==Float)
        {
            floatDesk.localPosition=FloatAt+V.up*.14f*Mathf.Sin(age*1.6f);
            floatDesk.localRotation=Quaternion.Euler(8*Mathf.Sin(age*1.1f),age*75,6*Mathf.Cos(age*1.3f));
        }
        if(odd==Eye)
        {
            var d=transform.InverseTransformPoint(eye)-EyeAt;
            eyeIris.localPosition=irisHome+new V(0,Mathf.Clamp(d.y*.10f,-.42f,.42f),Mathf.Clamp(d.z*.07f,-.62f,.62f));
        }
        if(odd==Shadow)
        {
            shade.localScale=new V(1+.05f*Mathf.Sin(age*3.1f),1+.06f*Mathf.Sin(age*2.3f),1);
            shade.localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(age*1.7f));
        }
        // 洋紅閃燈：每 1.5 秒閃一次。
        flash=odd==Magenta?Mathf.Clamp01(1.6f-(age%1.5f)/.45f):0;
        foreach(var l in tubes) { l.color=Color.Lerp(Tube,Pinkish,flash); l.intensity=(l.name=="Tube"?3.4f:3.2f)*(1+5f*flash); }
        lampGlow.SetColor("_Tint",Color.Lerp(Color.white,new Color(1.6f,.2f,1.3f),flash));
        foreach(var k in kids) if(k.gameObject.activeSelf) k.Tick(dt,eye);
        prof.Tick(dt,eye);
        mistGlow.SetColor("_Color",new Color(.10f,.03f,.15f)*fog);
        foreach(var (t,home,seed) in mist)
        {
            t.localPosition=home+new V(.3f*Mathf.Sin(age*.3f+seed),.15f*Mathf.Sin(age*.5f+seed*2),0);
            t.localScale=V.one*(2.4f+.4f*Mathf.Sin(age*.7f+seed));
            t.rotation=Quaternion.LookRotation(t.position-eye);
            t.gameObject.SetActive(fog>.01f);
        }
        goo.SetActive(fog>.35f);
        door.localRotation=Quaternion.Euler(0,doorOpen*100,0);
        beyond.SetActive(doorOpen>.01f);
        bell.localRotation=Quaternion.Euler(0,0,ring*7*Mathf.Sin(age*70));
        sun.intensity=SunPower*(1+.4f*glory);
        Air(Color.Lerp(new Color(.88f,.90f,.92f),new Color(1.3f,.25f,1.0f),flash),Color.Lerp(new Color(.74f,.68f,.60f),new Color(.9f,.2f,.7f),flash),new Color(.94f,.94f,.92f),.0015f,new Color(.12f,.11f,.10f),0);
    }
}
}
