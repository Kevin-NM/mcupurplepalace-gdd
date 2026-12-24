using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level11_Teaching
{
/// 從午後到入夜的 EE-008 階梯教室：模型、光、天氣、同學與教授，以及 32 個可以開關的異常。
/// Normal() 把所有異常會動到的東西放回原狀，每一節開始前都會先呼叫。每節正常會變的（天色、教授站位、打瞌睡的人）由 Hour() 與 Mood() 決定。
internal sealed class ExamHall : PaintedStage
{
    internal static readonly V Spawn=new(0,2.1f,1.25f), BoxAt=new(-.45f,1.055f,11.85f), DoorAt=new(0,3.15f,.05f), ClockAt=new(2.85f,4.25f,14.56f),
        ProfAt=new(2.3f,0,12.9f), FloatAt=new(-2.6f,3.05f,8.6f), EyeAt=new(-9.2f,3.7f,12.4f), FanSwirl=new(2.8f,0,8.2f), ShadeAt=new(5.05f,2.35f,14.585f), TableAt=new(-5,2.35f,14.56f), LuckAt=new(6.14f,2.88f,6.58f),
        ExitAt=new(0,4.66f,.1f), BobaAt=new(2,2.6f,.3f), AirAt=new(5.9f,4.6f,8), CeilingAt=new(0,5.78f,8.4f), SillAt=new(-6.08f,2.4f,8.1f);
    internal const float Front=14.6f, Fov=62;
    internal const int Clock=0, Flip=1, Banana=2, Endless=3, Eye=4, Float=5, Stare=6, BigBox=7, Magenta=8, Peek=9, Sign=10, Boxes=11, Fan=12, Shadow=13, Hot=14,
        Sea=15, BigCat=16, Quit=17, Nap=18, Boba=19, Tongue=20, Chalky=21, Ceiling=22, Twin=23, Typo=24, Thirteen=25, Horns=26, Swap=27, Table=28, Strips=29, Creep=30, Guest=31, Count=32;
    internal static readonly string[] names={"時鐘倒轉","教授倒立","筆變香蕉","9999 分鐘","窗外紫眼","課桌飄浮","同學盯人","超大交卷箱","洋紅閃燈","偷看答案","快點翹課","全班紙箱","考卷龍捲風","紫霧影子","離譜氣溫",
        "窗外海底","窗外巨貓","海報放棄","安全門睡著","滅火珍奶","冷氣吐舌","粉筆求救","天花板同學","兩隻貓","期末烤","十三點","沒有羊角","換位子","全是期末考","紫色樓梯","教授靠近","多一個同學"};
    internal static readonly int[] tier=ExamRun.tier;
    internal static readonly string[] reveal={
        "牆上的時鐘倒著狂轉","教授倒立在講台旁邊監考","大家手上的筆都變成了香蕉","黑板寫著「期末考 9999 分鐘」","窗外有一顆巨大的紫色眼睛在看你",
        "一張課桌飄在半空中自轉","貓同學轉過頭來一直盯著你","交卷箱變得比教授還大","日光燈一直閃洋紅色","黑板多了一行「你後面有人在偷看答案」",
        "黑板上方的標語變成「快點翹課」","全班同學都變成了紙箱","吊扇狂轉，考卷在空中打轉","教授的影子是一隻紫霧怪","黑板上的氣溫寫著 {0}",
        "三樓的窗外變成海底，還有鯨魚游過去","窗外有一隻大樓那麼高的橘貓在散步","右牆的「期末考加油！」變成「期末考放棄！」","後門上安全門的小人躺下來睡著了","後門旁邊的滅火器變成一大杯滅火珍奶",
        "冷氣長出眼睛，還吐著舌頭","粉筆自己在黑板上寫「救命，我寫不完」","有一位同學倒坐在天花板上考試","教室裡有兩隻一模一樣的貓同學","黑板寫的是「期末烤」，多了一把火",
        "時鐘的數字多了一個 13","教授頭上的羊角不見了","兔子和企鵝同學換了位子","左邊的課表每一格都是「期末考」","樓梯的黃線變成了紫線","燈一閃，教授就走近一步","{0}"};
    internal static readonly string[] guestReveal={"前排多了一位沒點過名的紫色同學","那位紫色同學坐到中間，正在跟你揮手","紫色同學上台監考，教授坐在下面考試"};
    internal const string MainText="期末考　60 分鐘", SignText="誠 實 作 答", PeekText="你後面有人在偷看答案", HelpText="救命，我寫不完";
    static readonly (string kind,int row,float x)[] seats={("Rabbit",0,-3.3f),("Cat",1,1.8f),("Dog",1,-4.8f),("Penguin",2,-1.8f),("Frog",2,4.8f),("Panda",3,3.3f),("Hamster",3,-3.3f)};
    internal const int Starer=1;
    static readonly Color TempInk=new(.98f,.94f,.66f), Chalk=new(.95f,.96f,.92f), Pink=new(1,.70f,.80f), Pinkish=new(1,.12f,.78f);

    /// 一節課的時間與天氣。0 到 4 是午後到入夜，5 是走廊，6 停電，7 樓梯間，8 最後一節，9 最後一節停電。
    internal sealed class Day { internal string name, sky; internal int hour, minute; internal float emit, power, angle, tube, rain; internal V sunAt, sunTo; internal Color sun, up, down, lamp; }
    internal static readonly Day[] days={
        new(){name="午後",sky="LibDaySky",hour=14,minute=40,emit=.10f,sunAt=new(-19,15,12.5f),sunTo=new(-2.2f,.8f,8.6f),sun=new(1,.86f,.62f),power=5200,angle=34,up=new(.62f,.63f,.64f),down=new(.52f,.47f,.41f),lamp=new(.95f,.98f,1),tube=1.7f},
        new(){name="轉陰",sky="LibExamSky1",hour=15,minute=50,emit=.16f,sunAt=new(-19,14,10.5f),sunTo=new(-2.0f,.8f,8.4f),sun=new(.86f,.92f,1),power=1500,angle=36,up=new(.54f,.58f,.62f),down=new(.42f,.42f,.42f),lamp=new(.95f,.98f,1),tube=1.7f},
        new(){name="下雨",sky="LibExamSky2",hour=16,minute=50,emit=.26f,sunAt=new(-19,14,10.5f),sunTo=new(-2.0f,.8f,8.4f),sun=new(.70f,.82f,1),power=420,angle=38,up=new(.36f,.42f,.50f),down=new(.27f,.29f,.33f),lamp=new(1,.97f,.88f),tube=2.6f,rain=1},
        new(){name="黃昏",sky="LibExamSky3",hour=17,minute=50,emit=.62f,sunAt=new(-21,8.6f,10.2f),sunTo=new(4.5f,.6f,8.8f),sun=new(1,.64f,.38f),power=2500,angle=36,up=new(.42f,.33f,.40f),down=new(.38f,.26f,.22f),lamp=new(1,.88f,.70f),tube=1.1f},
        new(){name="入夜",sky="LibExamSky4",hour=19,minute=10,emit=.80f,sunAt=new(-19,14,10.5f),sunTo=new(-2.0f,.8f,8.4f),sun=new(.42f,.56f,1),power=420,angle=38,up=new(.19f,.21f,.34f),down=new(.15f,.15f,.23f),lamp=new(1,.93f,.78f),tube=3.0f},
        new(){name="走廊",sky="LibExamSky3",hour=17,minute=10,emit=.80f,sunAt=V.up,sunTo=V.zero,sun=Color.black,power=0,angle=30,up=new(.44f,.35f,.42f),down=new(.38f,.28f,.26f),lamp=new(1,.92f,.80f),tube=0},
        new(){name="停電",sky="LibExamSky4",hour=18,minute=30,emit=.22f,sunAt=new(-19,13,11.5f),sunTo=new(0,.8f,8.6f),sun=new(.80f,.88f,1),power=2100,angle=58,up=new(.046f,.052f,.095f),down=new(.030f,.030f,.055f),lamp=new(.03f,.03f,.05f),tube=0,rain=1},
        new(){name="樓梯間",sky="LibExamSky4",hour=18,minute=50,emit=.80f,sunAt=V.up,sunTo=V.zero,sun=Color.black,power=0,angle=30,up=new(.40f,.40f,.48f),down=new(.30f,.28f,.32f),lamp=new(1,.95f,.86f),tube=0},
        new(){name="深夜",sky="LibExamSky4",hour=19,minute=55,emit=.80f,sunAt=new(-19,14,10.5f),sunTo=new(-2.0f,.8f,8.4f),sun=new(.62f,.42f,1),power=700,angle=38,up=new(.23f,.20f,.36f),down=new(.17f,.14f,.24f),lamp=new(1,.92f,.80f),tube=2.9f},
        new(){name="深夜",sky="LibExamSky4",hour=19,minute=55,emit=.20f,sunAt=new(-19,13,11.5f),sunTo=new(0,.8f,8.6f),sun=new(.80f,.74f,1),power=1900,angle=58,up=new(.056f,.050f,.110f),down=new(.036f,.033f,.068f),lamp=new(.03f,.03f,.05f),tube=0},
    };
    /// 每一步是哪個時間。
    internal static int HourOf(Step s) => s switch { Step.Learn => 0, Step.Easy => 1, Step.Plain => 2, Step.Hall => 5, Step.Roll => 3, Step.Dark => 6, Step.Stair => 7, Step.Hard => 4, Step.Eyes => 9, _ => 8 };

    internal Camera view;
    internal int odd=-1, guestStage;
    internal readonly ExamStandee[] kids=new ExamStandee[7];
    internal ExamStandee prof, guest, twin, ceilingKid;
    readonly Transform[] pencils=new Transform[7], bananas=new Transform[7], boxes=new Transform[7];
    internal readonly V[] tips=new V[7];
    internal Transform box, door, bell, floatDesk, shade;
    internal TMP_Text boxLabel;
    Transform hour, minute, second, eyeIris, eyeWhite, face13, faceNormal, ceilingSeat, chalkStick, airFace, sillCat, pile, guestPencil, bigCat, bigHead, whale;
    readonly Transform[] legs=new Transform[4];
    readonly List<Transform> blades=new(), swirl=new(), fish=new();
    internal readonly List<Transform> planes=new();
    GameObject sky, eyeSky, goo, beyond, exitRun, exitNap, tableOk, tableOdd, luckOk, luckOdd, extinguisher, boba, stripsOk, stripsOdd, umbrellas;
    internal TMP_Text boardMain, boardPeriod, boardPeek, boardTemp, boardHint, boardDuty, sign, zzz;
    readonly List<Light> tubes=new();
    Light sun;
    Material lampGlow, mistGlow, doorGlow, skyMat;
    readonly List<(Transform t,V home,float seed)> mist=new();
    internal ParticleSystem sparkle, confetti, dust, rain, smoke;
    TMP_FontAsset chalkFont;
    float age, clockSpin, creepWait, blackout;
    V irisHome, whiteHome;
    internal float fog=1, glory, doorOpen, ring, flash;
    internal string tempText="", hotText="";
    internal bool HasTemp => tempText.Length>0;
    internal Day day=days[0];
    internal V profHome=ProfAt; internal int sleeper=-1, stretcher=-1; internal bool catOnSill;
    internal int creepStep;
    internal bool Blackout => blackout>0;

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
        foreach(var n in new[]{"Sky","Eye_Sky","Eye_White","Eye_Iris","Lamps","Exit","Exit_Nap","Goo_Door","Big_Cat","Big_Cat_Head","Big_Cat_Leg0","Big_Cat_Leg1","Big_Cat_Leg2","Big_Cat_Leg3","Whale","Fish0","Fish1","Fish2"}) Shadows(Find(n),false);
        Slime();
        view=View("Exam eye",Fov,60,"ExamGrade");
        view.nearClipPlane=SystemInfo.usesReversedZBuffer?.03f:.08f;     // OpenGL ES 的深度精度差
        Lights();
        Props();
        Cast();
        Writing(temperature);
        Mist();
        sparkle=Puffs("Sparkle",new Color(1.4f,1.25f,.8f),1.0f,.10f,.6f,-.05f,"LibStar");
        smoke=Puffs("Smoke",new Color(.50f,.22f,.80f),1.1f,.42f,1.1f,-.10f);
        dust=Puffs("Dust",new Color(.55f,.50f,.40f),6f,.03f,.05f,-.004f);
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.12f,6,.35f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.85f,.40f),new Color(.50f,.80f,1));
        rain=Puffs("Rain",new Color(.34f,.40f,.50f),1.0f,.05f,0,0);
        var rm=rain.main; rm.loop=true; rm.startLifetime=1.0f; rm.startSpeed=0; rm.startRotation=0; rm.startSize=new ParticleSystem.MinMaxCurve(.022f,.04f); rm.maxParticles=900;
        var rs=rain.shape; rs.shapeType=ParticleSystemShapeType.Box; rs.scale=new V(1.6f,.2f,13); rain.transform.localPosition=new V(-7.6f,7.6f,10.5f);
        var rv=rain.velocityOverLifetime; rv.enabled=true; rv.space=ParticleSystemSimulationSpace.World; rv.x=new ParticleSystem.MinMaxCurve(.2f); rv.y=new ParticleSystem.MinMaxCurve(-11f); rv.z=new ParticleSystem.MinMaxCurve(-1.2f);
        var re=rain.emission; re.rateOverTime=520; var rr=rain.GetComponent<ParticleSystemRenderer>(); rr.renderMode=ParticleSystemRenderMode.Stretch; rr.velocityScale=.045f; rr.lengthScale=1;
        Hour(0); Mood(0,true);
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
        // 太陽從左邊窗外照進來，窗框的影子落在桌上與走道；位置、顏色每節不同，由 Hour() 設定。
        sun=Lamp("Sun",LightType.Spot,days[0].sunAt,days[0].sun,days[0].power,70);
        Sharp(sun);
        foreach(float z in new[]{3.6f,6.8f,10.0f,13.0f})
            foreach(float x in new[]{-3.6f,3.6f}) tubes.Add(Lamp("Tube",LightType.Point,new(x,5.45f,z),days[0].lamp,3.4f,8));
        tubes.Add(Lamp("Board light",LightType.Point,new(0,4.6f,12.6f),days[0].lamp,3.2f,7));
        desk=Lamp("Desk torch",LightType.Point,new(-.45f,1.9f,11.3f),new Color(1,.80f,.50f),0,3.6f);   // 停電時講台上的手電筒，才找得到交卷箱
        skyMat=Skin(Find("Sky"),"LibDaySky");
        lampGlow=Skin(Find("Lamps"),"LibGlow"); Skin(Find("Exit"),"LibExitSign").SetFloat("_Emit",.55f); Skin(Find("Exit_Nap"),"LibExamPrint").SetFloat("_Emit",.55f);
        
        doorGlow=Glow(0,new Color(.30f,.08f,.45f),soft);
        beyond=Card("Beyond",Square(3.2f),doorGlow);
        beyond.transform.localPosition=new V(0,3.2f,-.5f);
    }

    void Props()
    {
        var face=Take("Clock_Body"); faceNormal=face; face13=Take("Clock_13");
        hour=Take("Clock_Hour"); minute=Take("Clock_Minute"); second=Take("Clock_Second");
        foreach(var h in new[]{face,face13,hour,minute,second}) { h.localPosition=ClockAt; h.localScale=V.one*1.45f; } // 大時鐘，從最後面也看得到指針
        box=Take("Box"); box.localPosition=BoxAt;
        boxLabel=BoxLabel(box);
        for(int i=0;i<2;i++) { boxes3[i]=Copy("Box",transform); labels3[i]=BoxLabel(boxes3[i]); }
        foreach(float x in new[]{-2.8f,2.8f})
        {
            Copy("Fan_Body",transform).localPosition=new(x,5.8f,8.2f);
            var b=Copy("Fan_Blades",transform); b.localPosition=new(x,5.18f,8.2f); blades.Add(b);
        }
        Hide("Fan_Body","Fan_Blades");
        floatDesk=Take("Float_Desk"); floatDesk.localPosition=FloatAt; floatDesk.localScale=V.one*1.35f;
        sky=Find("Sky").gameObject; eyeSky=Find("Eye_Sky").gameObject; eyeWhite=Take("Eye_White"); eyeIris=Take("Eye_Iris");
        whiteHome=eyeWhite.localPosition+V.forward*(EyeAt.z-10.4f); irisHome=eyeIris.localPosition+V.forward*(EyeAt.z-10.4f); eyeWhite.localPosition=whiteHome; eyeIris.localPosition=irisHome; // 往前挪，16:10 的螢幕從座位也看得到
        GameObject G(string n) => Find(n).gameObject;
        exitRun=G("Exit"); exitNap=G("Exit_Nap"); tableOk=G("Table"); tableOdd=G("Table_Odd"); luckOk=G("Luck"); luckOdd=G("Luck_Odd"); roster=G("Roster"); rosterFull=G("Roster_Full"); extinguisher=G("Extinguisher"); boba=G("Boba"); stripsOk=G("Strips"); stripsOdd=G("Strips_Odd"); umbrellas=G("Umbrellas");
        airFace=Take("Air_Face"); chalkStick=Take("Chalk"); sillCat=Take("Cat_Nap"); sillCat.localPosition=SillAt; sillCat.localScale=V.one*1.35f; pile=Take("Paper_Pile"); pile.localPosition=new V(.70f,1.055f,11.84f);
        // 窗外的大東西：紙片畫在 xy 平面，轉成面向教室
        bigCat=Group("Big cat",V.zero); foreach(var n in new[]{"Big_Cat_Leg1","Big_Cat_Leg3","Big_Cat","Big_Cat_Leg0","Big_Cat_Leg2","Big_Cat_Head"}) { var p=Take(n,bigCat); if(n=="Big_Cat_Head") bigHead=p; else if(n.Contains("Leg")) legs[n[^1]-'0']=p; }
        whale=Take("Whale"); for(int i=0;i<7;i++) fish.Add(Copy("Fish"+i%3,transform)); Hide("Fish0","Fish1","Fish2");
        door=Take("Door_Leaf");
        bell=Take("Bell");
        handIn=Card("Last paper",Sheet(new(-.105f,-.145f,0),new(.105f,-.145f,0),new(.105f,.145f,0),new(-.105f,.145f,0)),Paint("LibExam")).transform; handIn.GetComponent<MeshFilter>().sharedMesh.uv=new[]{new Vector2(.5f,.5f),new(1,.5f),new(1,1),new(.5f,1)};
        for(int i=0;i<24;i++) { var p=Copy("Plane",transform); p.gameObject.SetActive(false); planes.Add(p); }
        Hide("Plane");
        // 教授的影子：印在前牆上的墨色剪影，只有異常時出現。
        var ink=Keep(new Material(Resources.Load<Shader>("LibraryInk")));
        ink.SetFloat("_Mode",0); ink.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibShade")); ink.SetColor("_Color",new Color(.30f,.22f,.40f,.88f));
        shade=Card("Shade",Square(2.8f),ink).transform; shade.localPosition=ShadeAt;
        // 吊扇底下打轉的考卷
        var paper=Sheet(new(-.15f,-.21f,0),new(.15f,-.21f,0),new(.15f,.21f,0),new(-.15f,.21f,0));
        paper.uv=new[]{new Vector2(0,.5f),new(.5f,.5f),new(.5f,1),new(0,1)};
        for(int i=0;i<26;i++) { var f=Card("Flying paper",paper,Paint("LibExam")).transform; f.localScale=V.one*1.9f; swirl.Add(f); }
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
                guest=new GameObject("Guest").AddComponent<ExamStandee>(); guest.transform.SetParent(transform,false); guest.Build(this,"Guest",3,true);
        guestPencil=Copy("Pencil",transform);
        twin=kids[Starer].Twin(transform); twin.transform.localPosition=Seat(2,-4.8f).seat; twin.baseYaw=180;
        ceilingSeat=Group("Ceiling seat",CeilingAt); ceilingSeat.localRotation=Quaternion.Euler(0,0,180);
        var upDesk=Copy("Float_Desk",ceilingSeat); upDesk.localPosition=V.up*.4f; ceilingKid=kids[6].Twin(ceilingSeat); ceilingKid.transform.localPosition=new V(0,.46f,-.42f); ceilingKid.baseYaw=180;
        zzz=Text3(transform,V.zero,new(.7f,.3f),1.7f,new Color(.35f,.45f,.75f),Quaternion.identity); zzz.text="Z z z";
        prof=new GameObject("Professor").AddComponent<ExamStandee>();
        prof.transform.SetParent(transform,false);
        prof.Build(this,"Prof",2,true);
        prof.transform.localPosition=ProfAt; prof.transform.localScale=V.one*1.22f; prof.proctor=true; prof.height=1.96f; prof.baseYaw=-8;
        Hide("Pencil","Banana","Kid_Box");
        Disguises();
    }

    // ---------------------------------------------------------------- 紫霧的偽裝：冒充同學、冒充教授、冒充交卷箱
    internal static readonly string[] kidNames={"兔子","貓","狗","企鵝","青蛙","熊貓","倉鼠"};
    internal static readonly string[] tellNames={"頭上冒出一縷紫煙","椅子旁邊露出紫色尾巴","手上的鉛筆是紫色的","桌上的考卷是紫色的","戴著紫色面具，眼睛會發亮"};
    internal static readonly string[] faultNames={"頭上沒有羊角","領帶是紫色的","露出一條紫色尾巴","眼睛會發黃光","頭上冒出一縷紫煙"};
    /// 三位教授的位置：左、中、右。中間那位站在講台前面。
    internal static readonly V[] profSpots={new(-3.3f,0,12.3f),new(0,0,11.25f),new(3.3f,0,12.3f)};
    internal static V BoxSpot(int i) => new(-.68f+.68f*i,1.055f,11.85f);
    readonly Transform[] boxes3=new Transform[2]; readonly TMP_Text[] labels3=new TMP_Text[2]; internal readonly ExamStandee[] rogues=new ExamStandee[2];
    readonly Transform[] tells=new Transform[5], faults=new Transform[5]; Transform handIn; GameObject roster, rosterFull; Material eyeGlow; Transform eyeHalo;
    readonly ExamStandee[] profAt=new ExamStandee[3]; readonly Transform[] boxAt=new Transform[3]; internal int liar=-1, liarTell=-1; int trio; internal int bite=-1; internal float biting;
    internal Transform HandIn => handIn;

    TMP_Text BoxLabel(Transform b) { var t=Fit(Text3(b,new(0,.17f,-.178f),new(.31f,.13f),1.05f,new Color(.12f,.10f,.10f),Quaternion.identity)); t.text=ExamRun.TrueLabel; return t; }

    void Disguises()
    {
        tells[0]=Copy("Fake_Curl",transform); tells[1]=Copy("Fake_Tail",transform); tells[4]=Copy("Fake_Eyes",transform);
        tells[2]=Copy("Pencil",transform); tells[2].localScale=V.one*2.3f; var m=Skin(tells[2],"LibPlain"); m.SetColor("_Tint",new Color(.62f,.22f,1.5f)); m.SetFloat("_Emit",.25f);
        var sheet=Sheet(new(-.13f,0,-.18f),new(.13f,0,-.18f),new(.13f,0,.18f),new(-.13f,0,.18f)); sheet.uv=new[]{new Vector2(.5f,.5f),new(1,.5f),new(1,1),new(.5f,1)};
        tells[3]=Card("Fake paper",sheet,Paint("LibExam")).transform; var pm=Skin(tells[3],"LibExam"); pm.SetColor("_Tint",new Color(.66f,.32f,1.0f)); pm.SetFloat("_Emit",.30f);
        faults[1]=Copy("Fake_PTie",transform); faults[2]=Copy("Fake_PTail",transform); faults[3]=Copy("Fake_PEyes",transform); faults[4]=Copy("Fake_PCurl",transform);
        eyeGlow=Skin(tells[4],"LibGlow"); eyeHalo=Halo(tells[4],new Color(.60f,.46f,.14f)); eyeHalo.localPosition=new V(0,.26f,-.09f);
        Hide("Fake_Curl","Fake_Tail","Fake_Eyes","Fake_PTie","Fake_PTail","Fake_PEyes","Fake_PCurl");
        for(int i=0;i<2;i++) { rogues[i]=prof.Twin(transform); rogues[i].proctor=true; }
        // 夕陽會把紫色照成粉紅：偽裝和紫色同學自己帶一點亮度，任何時間看都是紫色
        var bright=new Dictionary<Material,Material>(); foreach(var t in tells) if(t!=tells[2] && t!=tells[3] && t!=tells[4]) Lift(this,t,.34f,bright); foreach(var t in faults) if(t) Lift(this,t,.26f,bright); Lift(this,guest.transform,.20f,new());
        Undress();
    }
    internal static void Lift(PaintedStage stage,Transform t,float emit,Dictionary<Material,Material> made)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>(true))
        {
            var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) { if(!m[i].HasProperty("_Emit") || made.ContainsValue(m[i])) continue; if(!made.TryGetValue(m[i],out var own)) { own=stage.Own(m[i]); own.SetFloat("_Emit",Mathf.Max(emit,m[i].GetFloat("_Emit"))); made[m[i]]=own; } m[i]=own; }
            r.sharedMaterials=m;
        }
    }

    static void Pin(Transform part,Transform parent) { part.SetParent(parent,false); part.localPosition=V.zero; part.localRotation=Quaternion.identity; part.gameObject.SetActive(true); }

    void Undress()
    {
        liar=liarTell=-1; trio=0; bite=-1; biting=0;
        foreach(var t in tells) t.gameObject.SetActive(false);
        foreach(var f in faults) if(f) f.gameObject.SetActive(false);
        for(int i=0;i<2;i++) { rogues[i].gameObject.SetActive(false); boxes3[i].gameObject.SetActive(false); }
        box.localPosition=BoxAt; box.localRotation=Quaternion.identity; boxLabel.text=ExamRun.TrueLabel; handIn.gameObject.SetActive(false);
        roster.SetActive(true); rosterFull.SetActive(false);
        blocks.Clear(); blocks.Add(new Rect(profHome.x-.4f,profHome.z-.3f,.8f,.6f));
    }

    /// 第 kid 位同學是冒充的，露出 tell 這個破綻。
    internal void Disguise(int kid,int tell)
    {
        liar=kid; liarTell=tell; var k=kids[kid]; var t=tells[tell]; k.asleep=k.stretching=false; if(sleeper==kid) zzz.gameObject.SetActive(false);
        if(tell is 0 or 4) Pin(t,k.head); else if(tell==1) { Pin(t,k.sheet); t.localScale=new V(k.transform.localPosition.x<0?-1:1,1,1); } // 尾巴露在靠走道那一側

        else { t.gameObject.SetActive(true); t.localPosition=tell==2?tips[kid]:tips[kid]+new V(-.07f,.004f,.0f); if(tell==2) pencils[kid].gameObject.SetActive(false); else { pencils[kid].gameObject.SetActive(true); } }
        if(tell==2) t.localPosition+=V.up*.01f;
    }

    /// 三位教授：-1 是真的，其他是破綻編號。
    internal void Lineup(int[] fault)
    {
        trio=1; blocks.Clear(); int next=0;
        for(int i=0;i<3;i++)
        {
            var p=fault[i]<0?prof:rogues[next++]; profAt[i]=p; p.gameObject.SetActive(true); p.Normal(); p.proctor=true; p.transform.localPosition=profSpots[i]; p.baseYaw=new[]{16f,0,-16f}[i];
            blocks.Add(new Rect(profSpots[i].x-.42f,profSpots[i].z-.28f,.84f,.56f));
            if(fault[i]==0) p.horns.gameObject.SetActive(false); else if(fault[i]>0) Pin(faults[fault[i]],fault[i]>=3?p.head:p.sheet);
        }
    }

    internal void BoxTrio(string[] text)
    {
        trio=2; pile.gameObject.SetActive(false); int next=0;
        for(int i=0;i<3;i++) { bool real=text[i]==ExamRun.TrueLabel; var b=real?box:boxes3[next]; var l=real?boxLabel:labels3[next++]; b.gameObject.SetActive(true); b.localPosition=BoxSpot(i); b.localRotation=Quaternion.identity; l.text=text[i]; boxAt[i]=b; }
    }

    internal V KidFocus(int i) => liar!=i || liarTell<0 || liarTell==4?kids[i].transform.localPosition+V.up*.72f:liarTell==0?kids[i].transform.localPosition+V.up*.98f:liarTell==1?kids[i].transform.localPosition+new V(-.42f*Mathf.Sign(kids[i].transform.localPosition.x),.34f,0):tips[i]+V.up*.06f;
    /// 從走道上看得到那位同學的位置；眼睛要從教室前面看。
    internal V KidFrom(int i) { if(liarTell==4) return new V(0,0,11.0f); var k=kids[i].transform.localPosition; var p=new V(Mathf.Sign(k.x)*.35f,0,liarTell is 2 or 3?k.z-.1f:k.z-1.1f); p.y=Ground(p); return p; }
    internal V ProfFocus(int i,int fault) => profSpots[i]+(fault switch{0=>new V(0,2.15f,0),1=>new V(0,1.45f,0),2=>new V(.45f,.62f,0),3=>new V(0,1.98f,0),4=>new V(.15f,2.3f,0),_=>new V(0,1.75f,0)});

    /// 拆穿：偽裝掉下來，紫色同學站在原地。
    internal void Unmask(V at,float yaw,float size)
    {
        guest.gameObject.SetActive(true); guest.Normal(); guest.proctor=false; guest.transform.localPosition=at; guest.transform.localScale=V.one*size; guest.baseYaw=yaw; guest.staring=true; guest.Face(1);
    }
    internal void HideKid(int i) { kids[i].gameObject.SetActive(false); pencils[i].gameObject.SetActive(false); foreach(var t in tells) t.gameObject.SetActive(false); }
    internal void HideProf(int i) => profAt[i].gameObject.SetActive(false);
    internal void Register(bool full) { roster.SetActive(!full); rosterFull.SetActive(full); }
    internal void Seat8() { var s=Seat(1,-1.8f); guest.transform.localPosition=s.seat; guest.transform.localScale=V.one; guest.baseYaw=180; }

    void Writing(float temperature)
    {
        chalkFont=SystemFont.Create("DFKai-SB","Regular",90);
        if(chalkFont) Keep(chalkFont);
        var flat=Quaternion.identity;
        float z=Front-.035f;
        // 黑板分成互不重疊的框（左上節數、右上值日生與氣溫、中間標題、下方兩行），框內自動縮字，永遠不會蓋到別段或超出黑板。
        boardPeriod=Slot(new(-2.62f,2.98f),new(1.5f,.42f),3.0f,Chalk);
        boardMain=Slot(new(-.15f,2.30f),new(4.5f,.56f),4.6f,Chalk);
        boardHint=CampusCore.Thumbs.On?Slot(new(-.60f,1.72f),new(3.8f,.44f),3.7f,new Color(.96f,.97f,.90f)):Slot(new(-1.0f,1.76f),new(3.0f,.32f),2.5f,new Color(.90f,.92f,.86f)); boardHint.text=HintText;
        boardPeek=Slot(PeekAt,PeekSize,3.0f,Pink); boardPeek.text=PeekText;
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

    /// 偷看的那行小字，和粉筆求救的大字：求救時交卷提示被擦掉，字才夠大，從座位也讀得到。
    static readonly Vector2 PeekAt=new(-1.0f,1.32f), PeekSize=new(3.4f,.34f), HelpAt=new(-.25f,1.55f), HelpSize=new(4.3f,.62f);
    void Note(Vector2 at,Vector2 size,float points) { boardPeek.transform.localPosition=new V(at.x,at.y,Front-.035f); boardPeek.rectTransform.sizeDelta=size; boardPeek.fontSizeMax=points; boardPeek.fontSizeMin=points*.4f; }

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

    /// 規則不同的一節，黑板的標題與第二行換成這一節的規則。
    internal void Board(Step s)
    {
        Period(Mathf.Max(1,ExamRun.PeriodOf(s)));
        (string main,string hint)=s switch { Step.Roll => ("點名　有人冒充","他身上會露出一點紫色"), Step.Dark => ("停電","等閃電亮了再看"), Step.Profs => ("誰是教授？","指出真的那一位"), Step.Eyes => ("他躲起來了","回頭找發亮的眼睛"), Step.Boxes => ("",""), Step.Won => ("下課！","考卷都收齊了，路上小心"), _ => (null,null) }; // 找箱子時黑板擦乾淨，字才不會和規則牌疊在一起
        if(main!=null) boardMain.text=main; boardHint.text=hint??HintText;
    }
    const string HintText="寫完的人請把考卷交到講台";

    // ---------------------------------------------------------------- 每節正常會變的東西
    /// 換時間：天色、陽光、日光燈、雨和時鐘。i 是 days 的編號。
    internal void Hour(int i)
    {
        day=days[i];
        skyMat.SetTexture("_BaseMap",Resources.Load<Texture2D>(day.sky)); skyMat.SetFloat("_Emit",day.emit);
        sun.transform.localPosition=day.sunAt; sun.transform.localRotation=Quaternion.LookRotation(day.sunTo-day.sunAt); sun.color=day.sun; sun.spotAngle=day.angle; sun.innerSpotAngle=day.angle*.7f; sun.enabled=day.power>0;
        if(day.rain>0) { if(!rain.isPlaying) { var e=rain.emission; e.enabled=true; rain.Play(); rain.Simulate(1.2f,true,false); rain.Play(); } } else { rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); }
        umbrellas.SetActive(day.rain>0 || i==3); dark=i is 6 or 9; bolt=0; boltAge=9; boltWait=1.6f;
    }

    static readonly (V at,float yaw)[] stands={(ProfAt,-8),(new V(-2.75f,0,12.8f),9),(new V(3.55f,0,12.9f),-12)};
    static readonly string[] duty={"小熊","阿橘","兔子","企鵝","青蛙"};
    /// 每節的日常：教授站的位置、誰在打瞌睡或伸懶腰、窗台的貓、講台上的考卷。plain 為真時教授站原位（要看清楚教授的異常用）。
    internal void Mood(int n,bool plain)
    {
        var s=stands[n==0 || plain?0:Random.Range(0,stands.Length)]; profHome=s.at; profYaw=s.yaw; 
        sleeper=n>0 && Random.value<.6f?Random.Range(4,7):-1; stretcher=n>0 && Random.value<.5f?(sleeper==5?2:5):-1;
        catOnSill=n>0 && Random.value<.5f; sillCat.gameObject.SetActive(catOnSill);
        pile.gameObject.SetActive(n>0); pile.localScale=new V(1,Mathf.Clamp(n,1,5),1);
        boardDuty.text="值日生　"+duty[n%duty.Length];
    }
    float profYaw=-8;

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
        odd=-1; clockSpin=0; flash=0; blackout=0; creepStep=0; creepWait=0;
        prof.gameObject.SetActive(true); prof.Normal(); prof.proctor=true; prof.transform.localPosition=profHome; prof.baseYaw=profYaw;
        for(int i=0;i<kids.Length;i++)
        {
            kids[i].gameObject.SetActive(true); kids[i].Normal(); kids[i].asleep=i==sleeper; kids[i].stretching=i==stretcher; kids[i].transform.localPosition=Seat(seats[i].row,seats[i].x).seat;
            pencils[i].gameObject.SetActive(i!=sleeper); bananas[i].gameObject.SetActive(false); boxes[i].gameObject.SetActive(false);
        }
        zzz.gameObject.SetActive(sleeper>=0); boardHint.text=HintText; if(rogues[0]) Undress();
        guest.gameObject.SetActive(false); guestPencil.gameObject.SetActive(false); twin.gameObject.SetActive(false); ceilingSeat.gameObject.SetActive(false);
        floatDesk.gameObject.SetActive(false);
        sky.SetActive(true); eyeSky.SetActive(false); eyeWhite.gameObject.SetActive(false); eyeIris.gameObject.SetActive(false);
        skyMat.SetTexture("_BaseMap",Resources.Load<Texture2D>(day.sky)); skyMat.SetFloat("_Emit",day.emit);
        bigCat.gameObject.SetActive(false); whale.gameObject.SetActive(false); foreach(var f in fish) f.gameObject.SetActive(false);
        exitRun.SetActive(true); exitNap.SetActive(false); tableOk.SetActive(true); tableOdd.SetActive(false); luckOk.SetActive(true); luckOdd.SetActive(false); stripsOk.SetActive(true); stripsOdd.SetActive(false);
        extinguisher.SetActive(true); boba.SetActive(false); airFace.gameObject.SetActive(false); chalkStick.gameObject.SetActive(false); face13.gameObject.SetActive(false);
        box.localScale=V.one;
        boardMain.text=MainText;
        Note(PeekAt,PeekSize,3.0f); boardHint.gameObject.SetActive(true);
        boardPeek.gameObject.SetActive(false); boardPeek.text=PeekText; boardPeek.color=Pink; boardPeek.maxVisibleCharacters=99;
        sign.text=SignText;
        boardTemp.text=tempText; boardTemp.fontSizeMax=2.2f; boardTemp.color=TempInk;
        shade.gameObject.SetActive(false);
        foreach(var s in swirl) s.gameObject.SetActive(false);
        lampGlow.SetColor("_Tint",day.lamp);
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
            case Eye: sky.SetActive(false); eyeSky.SetActive(true); eyeWhite.gameObject.SetActive(true); eyeIris.gameObject.SetActive(true); break;
            case Float: floatDesk.gameObject.SetActive(true); break;
            case Stare: kids[Starer].staring=true; kids[Starer].Face(1); break;
            case BigBox: box.localScale=V.one*3.6f; break;
            case Peek: boardPeek.gameObject.SetActive(true); break;
            case Sign: sign.text="快 點 翹 課"; break;
            case Boxes: for(int i=0;i<7;i++) { kids[i].gameObject.SetActive(false); pencils[i].gameObject.SetActive(false); boxes[i].gameObject.SetActive(true); } zzz.gameObject.SetActive(false); break;
            case Fan: foreach(var s in swirl) s.gameObject.SetActive(true); break;
            case Shadow: shade.gameObject.SetActive(true); break;
            case Hot: boardTemp.text=$"今日氣溫 {hotText}"; boardTemp.fontSizeMax=2.9f; boardTemp.color=hotText.StartsWith("-")?new Color(.62f,.86f,1):new Color(1,.56f,.46f); break;
            case Sea: skyMat.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibExamSea")); skyMat.SetFloat("_Emit",.7f); whale.gameObject.SetActive(true); foreach(var f in fish) f.gameObject.SetActive(true); break;
            case BigCat: bigCat.gameObject.SetActive(true); break;
            case Quit: luckOk.SetActive(false); luckOdd.SetActive(true); break;
            case Nap: exitRun.SetActive(false); exitNap.SetActive(true); break;
            case Boba: extinguisher.SetActive(false); boba.SetActive(true); break;
            case Tongue: airFace.gameObject.SetActive(true); break;
            case Chalky: Note(HelpAt,HelpSize,5.4f); boardHint.gameObject.SetActive(false); boardPeek.gameObject.SetActive(true); boardPeek.text=HelpText; boardPeek.color=Chalk; chalkStick.gameObject.SetActive(true); break;
            case Ceiling: ceilingSeat.gameObject.SetActive(true); break;
            case Twin: twin.gameObject.SetActive(true); twin.Normal(); break;
            case Typo: boardMain.text="期末烤　60 分鐘"; break;
            case Thirteen: face13.gameObject.SetActive(true); break;
            case Horns: prof.horns.gameObject.SetActive(false); break;
            case Swap: (kids[0].transform.localPosition,kids[3].transform.localPosition)=(kids[3].transform.localPosition,kids[0].transform.localPosition); break;
            case Table: tableOk.SetActive(false); tableOdd.SetActive(true); break;
            case Strips: stripsOk.SetActive(false); stripsOdd.SetActive(true); break;
            case Creep: prof.staring=true; creepWait=2.2f; break;
            case Guest: Visit(); break;
        }
    }

    /// 多一個同學：第一次混在前排寫考卷，第二次坐近還揮手，第三次上台監考，教授坐到台下考試。
    void Visit()
    {
        guest.gameObject.SetActive(true); guest.Normal(); guest.transform.localScale=V.one; guest.proctor=false;
        if(guestStage==0) { var s=Seat(3,1.8f); guest.transform.localPosition=s.seat; guest.baseYaw=180; guestPencil.gameObject.SetActive(true); guestPencil.localPosition=s.tip; }
        else if(guestStage==1) { guest.transform.localPosition=Seat(1,-1.8f).seat; guest.baseYaw=180; guest.staring=guest.waving=true; guest.Face(1); }
        else
        {
            guest.transform.localPosition=ProfAt; guest.transform.localScale=V.one*1.75f; guest.baseYaw=-8; guest.waving=true; guest.staring=true; guest.Face(1);
            var s=Seat(1,-1.8f); prof.transform.localPosition=s.seat-V.up*.95f; prof.baseYaw=180; prof.proctor=true; guestPencil.gameObject.SetActive(true); guestPencil.localPosition=s.tip+V.right*.18f;
        }
    }

    internal string Reveal(int id) => id==Hot?string.Format(reveal[id],hotText):id==Guest?guestReveal[Mathf.Clamp(guestStage,0,2)]:reveal[id];
    internal int Tier(int id) => id==Guest?2-Mathf.Clamp(guestStage,0,2):tier[id];

    /// 異常會動到的所有狀態，測試用來確認關掉之後完全還原。
    internal string State()
    {
        var s=new System.Text.StringBuilder();
        void On(params GameObject[] g) { foreach(var x in g) s.Append(x.activeSelf?1:0); }
        s.Append(prof.Pose).Append(prof.transform.localPosition.ToString("F2")).Append(prof.baseYaw);
        for(int i=0;i<7;i++) { On(kids[i].gameObject,pencils[i].gameObject,bananas[i].gameObject,boxes[i].gameObject); s.Append(kids[i].Pose).Append(kids[i].transform.localPosition.ToString("F1")); }
        s.Append('|'); On(floatDesk.gameObject,sky,eyeSky,eyeWhite.gameObject,eyeIris.gameObject,guest.gameObject,guestPencil.gameObject,twin.gameObject,ceilingSeat.gameObject,bigCat.gameObject,whale.gameObject,fish[0].gameObject,exitRun,exitNap,tableOk,tableOdd,luckOk,luckOdd,stripsOk,stripsOdd,extinguisher,boba,airFace.gameObject,chalkStick.gameObject,face13.gameObject,zzz.gameObject,boardPeek.gameObject,shade.gameObject,swirl[0].gameObject);
        s.Append('|').Append(box.localScale.ToString("F2")).Append(boardMain.text).Append(boardHint.gameObject.activeSelf).Append(boardPeek.transform.localPosition.ToString("F2")).Append(boardPeek.text).Append(sign.text).Append(boardTemp.text).Append(boardTemp.fontSizeMax).Append(boardTemp.color);
        s.Append('|').Append(skyMat.GetTexture("_BaseMap").name).Append(skyMat.GetFloat("_Emit")).Append(lampGlow.GetColor("_Tint")).Append(odd).Append(blackout>0).Append(liar).Append(trio).Append(boxLabel.text).Append(boardHint.text).Append(roster.activeSelf).Append(rogues[0].gameObject.activeSelf); foreach(var t in tells) On(t.gameObject);
        return s.ToString();
    }

    /// 異常的焦點：測試與「剛才漏看的是這個」的回放都看這裡。
    internal V Focus(int id) => id switch
    {
        Clock or Thirteen => ClockAt, Flip => ProfAt+V.up*1.0f, Banana => tips[3]+V.up*.25f, Endless => boardMain.transform.localPosition, Typo => boardMain.transform.localPosition+V.left*.42f, Eye => EyeAt, Float => FloatAt,
        Stare => kids[Starer].transform.localPosition+V.up*.86f, BigBox => BoxAt+V.up*.6f, Magenta => new V(0,5.4f,10), Peek or Chalky => boardPeek.transform.localPosition,
        Sign => sign.transform.localPosition, Boxes => kids[Starer].transform.localPosition+V.up*.3f, Fan => FanSwirl+V.up*3, Shadow => ShadeAt, Hot => boardTemp.transform.localPosition,
        Sea or BigCat => new V(-8.9f,3.7f,13.2f), Quit => LuckAt, Nap => ExitAt, Boba => BobaAt, Tongue => AirAt, Ceiling => CeilingAt-V.up*.95f, Twin => twin.transform.localPosition+V.up*.8f,
        Horns => prof.transform.localPosition+V.up*2.15f, Swap => Seat(0,-3.3f).seat+V.up*.9f, Table => TableAt, Strips => new V(0,1.45f,5.4f), Creep => prof.transform.localPosition+V.up*1.6f,
        Guest => guest.transform.localPosition+V.up*(guestStage==2?1.5f:.85f), _ => ClockAt
    };
    /// 從哪裡看得到。大部分在座位就看得到，後門上的牌子要走下兩階回頭看，後門旁的轉頭就看得到。
    internal V From(int id) => id==Nap?new V(0,Ground(new V(0,0,4.3f)),4.3f):Spawn;
    /// 回放時鏡頭拉近的程度（垂直視角）。
    internal float Zoom(int id) => id switch { Magenta or Fan or Boxes or Sea or BigCat or Eye => 50, Banana or Swap or Strips or Float or Ceiling or Creep => 34, Clock or Thirteen or Hot or Horns => 17, Typo or Endless or Sign or Peek or Chalky or Table or Tongue => 24, Guest => guestStage==0?18:30, _ => 27 };

    // ---------------------------------------------------------------- walking
    static readonly Rect[] walk={new(-5.8f,.45f,11.6f,1.88f),new(-.66f,2.2f,1.32f,8.8f),new(-5.8f,10.9f,11.6f,3.25f)};
    static readonly List<Rect> blocks=new();
    static readonly Rect[] solids={new(-1.08f,11.5f,2.16f,1.06f),new(-1.95f,13.05f,.7f,.7f),new(5.2f,13.8f,.8f,.8f)};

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
        foreach(var b in blocks) if(b.Contains(q)) return false;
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
        float tall=Mathf.Tan(Fov*.5f*Mathf.Deg2Rad); if(view.aspect<16/9f) tall*=16/9f/view.aspect;      // 比 16:9 窄的螢幕把上下看多一點，左右看到的範圍不變
        if(!hold) view.fieldOfView=2*Mathf.Atan(tall)*Mathf.Rad2Deg;
        // 時鐘停在這一節的時間，只有秒針在走；異常時整組倒著狂轉。
        if(odd==Clock) clockSpin+=dt*620;
        float sec=Mathf.Floor(age)%60;
        hour.localRotation=Quaternion.Euler(0,0,-(day.hour%12+day.minute/60f)*30+clockSpin/12);
        minute.localRotation=Quaternion.Euler(0,0,-day.minute*6+clockSpin);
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
        Outside();
        if(odd==Tongue) { airFace.localScale=new V(1,1+.10f*Mathf.Sin(age*2.2f),1); airFace.localRotation=Quaternion.Euler(3*Mathf.Sin(age*1.3f),0,0); }
        if(odd==Chalky)
        {
            // 一筆一筆寫出來，寫完停久一點，擦到剩兩個字再接著寫；任何時候抬頭都看得到字
            float t=age%7.5f; int n=Mathf.Clamp(2+(int)(t/.42f),2,HelpText.Length); writing=n<HelpText.Length; boardPeek.maxVisibleCharacters=n; boardPeek.ForceMeshUpdate();
            float x=boardPeek.textBounds.max.x;
            chalkStick.localPosition=boardPeek.transform.localPosition+new V(x+.05f+.03f*Mathf.Sin(age*17),.05f*Mathf.Sin(age*23)*(writing?1:0),-.04f); chalkStick.localRotation=Quaternion.Euler(0,0,-24+8*Mathf.Sin(age*17));
        }
        if(odd==Creep) CreepUp(dt,eye); else blackout=0;
        if(zzz.gameObject.activeSelf && sleeper>=0) { var at=kids[sleeper].transform.localPosition; zzz.transform.localPosition=at+new V(.25f,1.12f+.06f*Mathf.Sin(age*1.5f),0); zzz.transform.localRotation=Quaternion.Euler(0,0,8*Mathf.Sin(age*.9f)); zzz.alpha=.55f+.35f*Mathf.Sin(age*1.5f); }
        if(ceilingSeat.gameObject.activeSelf) ceilingKid.Tick(dt,eye);
        if(twin.gameObject.activeSelf) twin.Tick(dt,eye);
        if(guest.gameObject.activeSelf) guest.Tick(dt,eye);
        if(guestPencil.gameObject.activeSelf) guestPencil.localRotation=Quaternion.Euler(-34+5*Mathf.Sin(age*7.5f),40,7*Mathf.Sin(age*5.1f));
        // 洋紅閃燈：每 1.5 秒閃一次。
        Storm(dt);
        flash=odd==Magenta?Mathf.Clamp01(1.6f-(age%1.5f)/.45f):0;
        float dim=blackout>0?.06f:1;
        foreach(var l in tubes) { l.color=Color.Lerp(day.lamp,Pinkish,flash); l.intensity=(l.name=="Tube"?1:.95f)*day.tube*dim*(1+5f*flash)*(1+.5f*glory); }
        if(desk) desk.intensity=dark?.55f:0;
        lampGlow.SetColor("_Tint",Color.Lerp(day.lamp*dim,new Color(1.6f,.2f,1.3f),flash));
        foreach(var k in kids) if(k.gameObject.activeSelf) k.Tick(dt,eye);
        prof.Tick(dt,eye); foreach(var p in rogues) if(p.gameObject.activeSelf) p.Tick(dt,eye);
        Pretend(dt);
        mistGlow.SetColor("_Color",new Color(.10f,.03f,.15f)*fog*(1+(day.hour-14)*.14f));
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
        sun.intensity=day.power*(1+.4f*glory)*dim*(dark?bolt:1);
        var up=day.up*(1+.35f*glory)+new Color(.33f,.38f,.48f)*bolt; var down=day.down*(1+.35f*glory)+new Color(.24f,.26f,.31f)*bolt;
        if(odd==Sea) { float w=.5f+.5f*Mathf.Sin(age*1.7f); up=Color.Lerp(up,new Color(.55f,.88f,.95f),.45f+.15f*w); down=Color.Lerp(down,new Color(.30f,.56f,.62f),.4f); }
        Air(Color.Lerp(up*dim,new Color(1.3f,.25f,1.0f),flash),Color.Lerp(down*dim,new Color(.9f,.2f,.7f),flash),day.up,.0015f,new Color(.12f,.11f,.10f)*dim,0);
    }
    /// 停電：閃電每三秒多亮一次，慢慢亮、停一下、慢慢暗，不會快速閃爍。lit 是回放時一直亮著。
    internal bool dark, lit, struck; internal float bolt, boltEvery=3.1f; float boltAge=9, boltWait; Light desk;
    void Storm(float dt)
    {
        if(!dark) { bolt=0; return; }
        boltAge+=dt; boltWait-=dt; if(boltWait<=0) { boltWait=boltEvery*Random.Range(.9f,1.15f); boltAge=0; struck=true; }
        float b=Mathf.Min(Mathf.SmoothStep(0,1,boltAge/.10f),1-Mathf.SmoothStep(0,1,(boltAge-.85f)/.75f)); bolt=lit?1:Mathf.Clamp01(b);
        skyMat.SetFloat("_Emit",odd==Eye || odd==BigCat?day.emit+.5f+.4f*bolt:day.emit+1.1f*bolt);
    }
    /// 發亮的眼睛會眨，閃電亮的時候閉起來裝沒事；咬人的交卷箱會跳。
    void Pretend(float dt)
    {
        if(liarTell==4) { float c=age%3.4f; float open=c<.22f?Mathf.Abs(c/.11f-1):1; if(dark && !lit && boltEvery>4) open=Mathf.Min(open,1-bolt); tells[4].localScale=new V(1,Mathf.Max(.02f,open),1); tells[4].localPosition=V.up*.26f*(1-tells[4].localScale.y); eyeGlow.SetFloat("_Emit",dark?2.4f:1.2f); eyeHalo.gameObject.SetActive(dark); eyeHalo.localScale=V.one*(.62f+.06f*Mathf.Sin(age*3)); }
        if(liarTell==0) tells[0].localRotation=Quaternion.Euler(0,38*Mathf.Sin(age*1.6f),0);
        if(liarTell==1) tells[1].localRotation=Quaternion.Euler(0,26*Mathf.Sin(age*2.1f),0); // 尾巴左右擺，從走道側面也看得到
        if(liarTell==2) tells[2].localRotation=pencils[liar].localRotation;
        if(biting>0 && bite>=0) { biting-=dt; float w=Mathf.Clamp01(biting)*Mathf.Sin(biting*26); boxAt[bite].localRotation=Quaternion.Euler(-14*Mathf.Abs(w),0,9*w); boxAt[bite].localScale=new V(1+.12f*Mathf.Abs(w),1+.3f*Mathf.Abs(w),1); if(biting<=0) { boxAt[bite].localRotation=Quaternion.identity; boxAt[bite].localScale=V.one; } }
    }
    internal bool hold; // 回放鏡頭自己決定視角

    /// 窗外會動的東西：巨貓來回散步，鯨魚和魚群游過去。來回的範圍都在座位看得到的窗戶裡。
    void Outside()
    {
        if(odd==BigCat)
        {
            float u=Mathf.PingPong(age*.075f,1), z=Mathf.Lerp(16.4f,13.2f,Mathf.SmoothStep(0,1,u)); bool toward=(age*.075f)%2<1;
            bigCat.localPosition=new V(-9.0f,1.25f+.05f*Mathf.Abs(Mathf.Sin(age*3)),z); bigCat.localRotation=Quaternion.Euler(0,-90,0); bigCat.localScale=new V(toward?1.5f:-1.5f,1.5f,1.5f);
            for(int i=0;i<4;i++) legs[i].localRotation=Quaternion.Euler(0,0,15*Mathf.Sin(age*3+(i%2)*Mathf.PI+(i/2)*.6f));
            bigHead.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(age*1.1f));
        }
        if(odd==Sea)
        {
            float u=(age*.055f+.32f)%2; bool toward=u<1; float z=Mathf.Lerp(18.5f,9.5f,Mathf.SmoothStep(0,1,toward?u:2-u));
            whale.localPosition=new V(-9.2f,3.9f+.25f*Mathf.Sin(age*.6f),z); whale.localRotation=Quaternion.Euler(0,-90,3*Mathf.Sin(age*.8f)); whale.localScale=new V(toward?1:-1,1,1);
            for(int i=0;i<fish.Count;i++)
            {
                float f=(age*(.05f+.012f*(i%3))+i*.143f)%1; fish[i].localPosition=new V(-7.8f-.16f*i,2.6f+(i*.61f)%2.3f+.12f*Mathf.Sin(age*1.7f+i),Mathf.Lerp(17.5f,5.5f,f)); fish[i].localRotation=Quaternion.Euler(8*Mathf.Sin(age*7+i),-90,0); fish[i].localScale=V.one*(.9f+.12f*(i%4));
            }
        }
    }

    static readonly V[] approachPath={ProfAt,new(1.35f,0,11.15f),new(.1f,.15f,10.6f),new(0,0,9.3f),new(0,0,7.9f),new(0,0,6.5f),new(0,0,5.1f),new(0,0,3.7f)};
    /// 教授靠近：你沒看著他，或燈閃一下的時候，他就往前一步。一直盯著也會因為燈閃而發生，所以一定看得到。
    void CreepUp(float dt,V eye)
    {
        blackout=Mathf.Max(0,blackout-dt); creepWait-=dt;
        var at=view.WorldToViewportPoint(prof.transform.position+V.up*1.2f); bool seen=at.z>0 && at.x>-.05f && at.x<1.05f && at.y>-.1f && at.y<1.1f;
        if(creepWait>0) return;
        var me=transform.InverseTransformPoint(eye); int next=creepStep+1;
        if(next>=approachPath.Length || (new Vector2(approachPath[next].x-me.x,approachPath[next].z-me.z)).magnitude<2.1f) { creepWait=.5f; return; }
        if(seen) { blackout=.17f; crept=true; creepWait=3.4f; } else creepWait=1.1f;
        creepStep=next; var p=approachPath[next]; p.y=Ground(p); prof.transform.localPosition=p; if(!seen) crept=true;
    }
    internal bool writing; // 粉筆正在寫字，給聲音用
    internal bool crept; // 剛走了一步，給聲音用
}
}
