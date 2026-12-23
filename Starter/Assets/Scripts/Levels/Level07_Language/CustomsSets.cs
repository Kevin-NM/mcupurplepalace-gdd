using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 四個班次的場面。像立體書一樣一層一層摺平，再把下一頁撐起來。
internal sealed partial class CustomsStage
{
    sealed class Layer { internal Transform root; internal float up, delay; internal bool shown; }
    /// 一個場面的光：天空色、環境光、霧、主光、窗光、廳燈。
    readonly struct Air4
    {
        internal readonly Color sky, up, down, haze, fill, key, window, hall; internal readonly float keyPower, windowPower, hallPower;
        internal Air4(Color sky,Color up,Color down,Color haze,Color fill,Color key,float keyPower,Color window,float windowPower,Color hall,float hallPower) { this.sky=sky; this.up=up; this.down=down; this.haze=haze; this.fill=fill; this.key=key; this.keyPower=keyPower; this.window=window; this.windowPower=windowPower; this.hall=hall; this.hallPower=hallPower; }
        internal static Air4 Mix(in Air4 a,in Air4 b,float t) => new(Color.Lerp(a.sky,b.sky,t),Color.Lerp(a.up,b.up,t),Color.Lerp(a.down,b.down,t),Color.Lerp(a.haze,b.haze,t),Color.Lerp(a.fill,b.fill,t),Color.Lerp(a.key,b.key,t),Mathf.Lerp(a.keyPower,b.keyPower,t),Color.Lerp(a.window,b.window,t),Mathf.Lerp(a.windowPower,b.windowPower,t),Color.Lerp(a.hall,b.hall,t),Mathf.Lerp(a.hallPower,b.hallPower,t));
    }
    static readonly Air4[] airs={
        new(Color.white,new(.38f,.45f,.54f),new(.30f,.25f,.22f),new(.60f,.80f,.94f),new(.34f,.31f,.27f),new(1,.92f,.80f),150,new(.62f,.85f,1),15,new(1,.88f,.70f),9),
        new(new(.92f,.96f,1),new(.33f,.40f,.48f),new(.24f,.22f,.22f),new(.52f,.62f,.72f),new(.26f,.27f,.28f),new(1,.93f,.82f),135,new(.60f,.74f,.95f),11,new(1,.82f,.52f),12),
        new(new(.95f,.95f,1.05f),new(.24f,.26f,.44f),new(.20f,.17f,.24f),new(.16f,.17f,.38f),new(.16f,.16f,.24f),new(1,.86f,.66f),125,new(.55f,.62f,1),9,new(1,.70f,.38f),15),
        new(new(.76f,.70f,.74f),new(.35f,.33f,.43f),new(.27f,.22f,.22f),new(.90f,.68f,.62f),new(.30f,.24f,.21f),new(1,.91f,.80f),140,new(1,.76f,.56f),16,new(1,.80f,.62f),8)};
    static readonly string[] skies={"LibPaperSky","LibPaperRain","LibPaperNight","LibPaperDawn"};

    readonly List<Layer>[] sets=new List<Layer>[4];
    readonly Material[] skyPaints=new Material[4];
    GameObject[] skyCards; Transform[] floors;
    Light key, window, hallLeft, hallRight, deskLamp, torch, bubbleLamp;
    readonly Transform[] belts=new Transform[7];
    Transform rain, screen, sock, stairs;
    internal Transform jet;
    internal int scene;
    float turned=9, roofUp=1, beltAge, cones=1, screenUp;
    internal bool fakesOut;                       // 專機隊伍排開時把三角錐收起來
    internal Vector3 torchAt;                     // 手電筒照的方向（關卡座標）
    internal bool Turning => turned<1.9f;

    void Sets()
    {
        // 主光從左前方打在旅客與櫃檯，紙層的影子全靠它。
        key=Lamp("Key",LightType.Spot,new(-4.6f,6.9f,-4.4f),Color.white,150,28);
        key.transform.localRotation=Quaternion.LookRotation(new Vector3(.1f,1.35f,1.5f)-key.transform.localPosition);
        key.spotAngle=62; key.innerSpotAngle=44;
        Sharp(key);
        window=Lamp("Window",LightType.Point,new(0,5.2f,10.2f),Color.white,15,16);
        hallLeft=Lamp("Hall left",LightType.Point,new(-6.6f,5.0f,6.2f),Color.white,9,13);
        hallRight=Lamp("Hall right",LightType.Point,new(6.6f,5.0f,6.2f),Color.white,9,13);
        deskLamp=Lamp("Desk",LightType.Point,new(1.6f,3.6f,-1.3f),new Color(1,.84f,.62f),1.6f,6);
        for(int i=0;i<3;i++) rowLamps[i]=Lamp("Row "+i,LightType.Point,new((i-1)*3.7f,3.0f,.9f),new Color(1,.95f,.88f),0,7.5f);
        torch=Lamp("Torch",LightType.Spot,new(-3.0f,2.7f,-2.0f),new Color(1,.95f,.80f),0,24);
        bubbleLamp=Lamp("Bubble",LightType.Point,new(-2.0f,3.1f,.9f),new Color(1,.96f,.88f),0,2.4f);
        torch.spotAngle=34; torch.innerSpotAngle=20;
        Sharp(torch);

        skyCards=new GameObject[4];
        for(int i=0;i<4;i++) { skyPaints[i]=Glow(8,Color.white,Resources.Load<Texture2D>(skies[i])); skyCards[i]=Card("Sky "+i,Sheet(new(-62,-6,46),new(62,-6,46),new(62,40,46),new(-62,40,46)),skyPaints[i]); }
        floors=new Transform[4];
        floors[0]=floors[1]=Find("Floor");
        for(int i=2;i<4;i++)
        {
            // 大地板切成小格，頂點色才不會糊掉。
            var g=Group("Floor "+i,Vector3.zero); var paint=Own(Paint(i==2?"LibLounge":"LibApron")); float w=i==2?26:52;
            for(int x=0;x<4;x++) for(int z=0;z<4;z++) { float a=-w/2+x*w/4, b=-7+z*w/4; var c=Card("Tile",Sheet(new(a,0,b),new(a+w/4,0,b),new(a+w/4,0,b+w/4),new(a,0,b+w/4)),paint,g); c.GetComponent<MeshRenderer>().receiveShadows=true; }
            floors[i]=g;
        }

        for(int i=0;i<4;i++) sets[i]=new List<Layer>();
        Transform Page(int set,string part,Vector3 at,float delay,bool shade=true)
        {
            // 模型本來就畫在自己的位置，at 只移動那些畫在原點的零件；摺線永遠在地板上。
            var g=Group(part+" page",Vector3.zero); var t=Find(part);
            t.SetParent(g,true); g.localPosition=at;
            Shadows(t,shade); sets[set].Add(new Layer{root=g,delay=delay});
            return g;
        }
        Page(0,"Outside",Vector3.zero,0,false); Page(0,"Shell",Vector3.zero,.10f,false); Page(0,"Furniture",Vector3.zero,.45f);
        var far=Page(1,"BagWall",new(0,0,12.6f),0,false); Page(1,"BagSide",new(0,0,12.6f),.10f,false); var belt=Page(1,"BagBelt",new(-1.2f,0,8.7f),.30f); var sign=Page(1,"BagSign",new(-1.4f,0,8.2f),.40f,false); Page(1,"BagFront",Vector3.zero,.50f);
        Page(2,"NightMoon",new(-2.0f,4.9f,18),0,false); Page(2,"NightTown",new(0,1.0f,16.6f),0,false); Page(2,"NightWall",new(0,0,12.6f),.05f,false); Page(2,"NightSide",new(0,0,12.6f),.12f,false); Page(2,"NightMid",new(0,0,9.8f),.30f); Page(2,"NightLamps",new(0,0,8.4f),.42f,false); Page(2,"NightFront",Vector3.zero,.50f);
        Page(3,"ApronBack",new(0,0,24),0,false); jet=Page(3,"Jet",new(-2.6f,0,16),.16f,false); stairs=Page(3,"Stairs",new(.5f,0,15.6f),.26f,false); sock=Page(3,"Sock",new(-9.4f,0,12),.34f); Page(3,"ApronPoles",Vector3.zero,.40f); conePage=Page(3,"ApronCones",Vector3.zero,.50f);
        Page(3,"ApronFront",Vector3.zero,.55f);
        // 轉盤上的行李一直繞圈。
        for(int i=0;i<belts.Length;i++) { belts[i]=Copy("Case",belt); Skin(belts[i],"LibCoat").SetColor("_Tint",Color.HSVToRGB(i/7f,.55f,.95f)); belts[i].localScale=Vector3.one*.78f; }
        Text3(sign,new(.34f,5.15f,-.13f),new(2.4f,.7f),3.6f,new Color(.10f,.16f,.32f),Quaternion.identity).text="行李提領 2";
        // 雨絲在窗外往下掉。
        const int n=220; var v=new Vector3[n*4]; var uv=new Vector2[n*4]; var c4=new Color[n*4]; var tri=new int[n*6];
        for(int i=0;i<n;i++)
        {
            // 上下兩份一樣，往下捲一輪看不出接縫。
            var p=i<n/2?new Vector3(Random.Range(-12f,12f),Random.Range(0f,8f),.6f+Random.value*2):(v[(i-n/2)*4]+v[(i-n/2)*4+2])/2+Vector3.up*8;
            float l=.16f+.10f*(i%(n/2)%3);
            for(int k=0;k<4;k++) { float a=k is 1 or 2?1:-1, b=k>1?1:-1; v[i*4+k]=p+new Vector3(a*.011f+b*l*.09f,b*l,0); uv[i*4+k]=new(a*.5f+.5f,b*.5f+.5f); c4[i*4+k]=Color.white; }
            int t=i*6, q=i*4; tri[t]=tri[t+3]=q; tri[t+1]=q+1; tri[t+2]=tri[t+4]=q+2; tri[t+5]=q+3;
        }
        var sheet=Keep(new Mesh{name="Rain",vertices=v,uv=uv,colors=c4,triangles=tri}); sheet.RecalculateBounds();
        rain=Card("Rain",sheet,Glow(0,new Color(.34f,.42f,.52f),Resources.Load<Texture2D>("LibCard")),far).transform;
        screen=Take("Screen"); screen.localScale=new(1,.80f,1); screen.localPosition=new(.75f,-4.6f,3.75f);
        roofRoot=Group("Roof root",Vector3.zero); var roof=Find("Roof"); roof.SetParent(roofRoot,true); Shadows(roof,false); Shadows(boardRoot,false);
        Turn(0,true);
    }
    Transform roofRoot, conePage;

    /// 換場面。now 直接換好，否則先摺平再撐起來。
    internal void Turn(int to,bool now)
    {
        if(now)
        {
            scene=to; turned=9;
            for(int i=0;i<4;i++) foreach(var l in sets[i]) { l.up=i==to?1:0; Fold(l,0); }
            Swap();
        }
        else if(to!=scene) { scene=to; turned=0; }
    }

    void Swap()
    {
        for(int i=0;i<4;i++) skyCards[i].SetActive(i==scene);
        floors[0].gameObject.SetActive(scene<2); floors[2].gameObject.SetActive(scene==2); floors[3].gameObject.SetActive(scene==3);
        paint??=Skin(floors[0],"LibTile"); paint.SetColor("_Tint",scene==1?new Color(.80f,.88f,.92f):Color.white);
    }
    Material paint;

    static void Fold(Layer l,float dt)
    {
        bool on=l.up>.001f; if(l.shown!=on || dt==0) { l.shown=on; l.root.gameObject.SetActive(on); }
        if(!on) return;
        // 撐起來時多彈一下。
        float u=Mathf.Clamp01(l.up), y=u<1?u*u*(3-2*u)*(1+.16f*Mathf.Sin(u*Mathf.PI)):1;
        l.root.localScale=new(1,Mathf.Max(.002f,y),1);
    }

    void Mood(float dt,float f)
    {
        float before=turned; turned+=dt;
        if(before<.75f && turned>=.75f) Swap();
        for(int i=0;i<4;i++) foreach(var l in sets[i])
        {
            bool want=i==scene && (turned>=9 || turned>.75f+l.delay);
            float to=want?1:0; if(l.up==to) continue;
            l.up=Mathf.MoveTowards(l.up,to,dt*(want?2.2f:2.4f)); Fold(l,Mathf.Max(dt,1e-5f));
        }
        blend=turned>=9?1:Mathf.Clamp01(turned/1.6f); if(turned>1.7f || turned>=9) shownAir=scene;
        roofUp=Mathf.MoveTowards(roofUp,scene==3?0:1,dt*1.4f); roofRoot.localPosition=Vector3.up*7*(1-roofUp); roofRoot.gameObject.SetActive(roofUp>.01f);
        // 看板掛在隊伍前面，排隊的人耳朵再長也擋不到。以櫃檯視角為中心等比例拉近，再縮小一點靠右上，不碰到帽子和地標；團員排開時先收上去。
        boardUp=Mathf.MoveTowards(boardUp,fakesOut?0:1,dt*1.8f); float bu=boardUp*boardUp*(3-2*boardUp);
        boardRoot.localScale=Vector3.one*(BoardNear*BoardSize); boardRoot.localPosition=new Vector3(0,3.15f,-2.75f)*(1-BoardNear)+new Vector3(4.40f,3.38f,8)*(BoardNear*(1-BoardSize))+new Vector3(.23f,.13f+2.6f*(1-bu)+(scene==3?.03f*Mathf.Sin(age*1.1f):0),0);
        rods.gameObject.SetActive(scene!=3); balloons.gameObject.SetActive(scene==3);
        flagUp=Mathf.MoveTowards(flagUp,scene==0?1:0,dt*1.6f); flags.localPosition=Vector3.up*4*(1-flagUp); flags.gameObject.SetActive(flagUp>.01f);
        cones=Mathf.MoveTowards(cones,fakesOut?0:1,dt*2); if(scene==3) conePage.localPosition=Vector3.down*1.6f*(1-cones);
        screenUp=Mathf.MoveTowards(screenUp,dark>.02f?1:0,dt*1.5f); screen.localPosition=new(.75f,-4.6f*(1-Mathf.SmoothStep(0,1,screenUp)),3.75f); screen.gameObject.SetActive(screenUp>.01f);

        if(scene==1)
        {
            beltAge+=dt*.055f; rain.localPosition=new(0,-Mathf.Repeat(age*11,8),0);
            for(int i=0;i<belts.Length;i++)
            {
                float a=(beltAge+i/(float)belts.Length)*Mathf.PI*2, c=Mathf.Cos(a), s=Mathf.Sin(a);
                belts[i].localPosition=new(4.4f*Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.55f),.80f,1.35f*Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.8f));
                belts[i].localRotation=Quaternion.Euler(0,Mathf.Sin(a*2)*18,0);
            }
        }
        if(scene==3) sock.localRotation=Quaternion.Euler(0,12*Mathf.Sin(age*.7f),0);

        // 顏色：乾淨時是這一班自己的光，紫霧越濃越偏紫；停電時全部壓暗，只剩手電筒。
        var a4=blend<1?Air4.Mix(airs[shownAir],airs[scene],blend):airs[scene]; float on=1-dark, low=.10f+.90f*on;
        skyPaints[scene].SetColor("_Color",Color.Lerp(a4.sky,new Color(.72f,.46f,.86f),f*(scene==0?1:.7f))*(.35f+.65f*on));
        key.color=a4.key; key.intensity=a4.keyPower*on*(1-.62f*rowLight); key.enabled=on>.02f;
        // 隊伍排開時從正面打平光，最邊邊的人毛色才和照片一樣。
        rowLight=Mathf.MoveTowards(rowLight,fakesOut?1:0,dt*1.6f);
        for(int i=0;i<3;i++) { rowLamps[i].enabled=rowLight>.01f; rowLamps[i].intensity=(i==1?5.5f:8.5f)*rowLight; }
        window.color=Color.Lerp(a4.window,new Color(.55f,.45f,1),f*.6f); window.intensity=a4.windowPower*(.12f+.88f*on);
        hallLeft.color=hallRight.color=a4.hall; hallLeft.intensity=hallRight.intensity=a4.hallPower*on;
        deskLamp.intensity=1.6f*on;
        view.backgroundColor=Color.Lerp(a4.haze,new Color(.45f,.32f,.62f),f)*(.2f+.8f*on);
        bubbleLamp.enabled=dark>.02f; bubbleLamp.intensity=2.8f*dark;
        torch.enabled=dark>.02f; torch.intensity=260*dark;
        if(torch.enabled) torch.transform.localRotation=Quaternion.LookRotation(torchAt-torch.transform.localPosition);
        Air(Color.Lerp(a4.up,new Color(.27f,.23f,.43f),f)*low,Color.Lerp(a4.down,new Color(.20f,.13f,.28f),f)*low,
            Color.Lerp(a4.haze,new Color(.28f,.15f,.44f),f)*low,.006f+.007f*f,Color.Lerp(a4.fill,new Color(.17f,.13f,.21f),f)*low,0);
    }
    readonly Light[] rowLamps=new Light[3]; float rowLight;
    const float BoardNear=.597f, BoardSize=.92f; float boardUp=1;
    float blend=1, flagUp=1; int shownAir;
}
}
