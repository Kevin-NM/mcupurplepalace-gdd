using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level12_Dorm
{
/// N-312 寢室的深夜：模型、月光、門縫光、夜光星星、四個方向的紙鬼與陽台的校貓。
/// 玩家坐在下舖床尾，前面是陽台落地窗、左邊是木門、右邊是衣櫃、背後是上舖。Pose() 依每個怪談的進度擺出門、窗、衣櫃與鬼。
internal sealed class DormRoom : PaintedStage
{
    internal static readonly V Eye=new(0,1.2f,-.35f);
    /// 每個方向的聲源位置（窗、門、衣櫃、上舖），左右聲道與介面方向提示都以這裡為準。
    internal static readonly V[] SpotAt={new(0,1.3f,3.1f),new(-1.75f,1.2f,-.2f),new(1.3f,1.15f,-.2f),new(0,1.45f,-1.62f)};
    internal static readonly string[] SpotName={"陽台窗","木門","衣櫃","上舖"};
    internal static readonly V CricketAt=new(0,1.2f,6), FridgeAt=new(1.25f,.5f,-1.8f);
    static readonly V DoorHinge=new(-1.77f,0,-.95f), WardHinge=new(1.22f,0,.3f);
    static readonly Color Moon=new(.60f,.72f,1), Warm=new(1,.66f,.36f), Purple=new(.78f,.28f,1);
    internal const float MoonPower=230;

    internal Camera view;
    internal readonly PaperGhost[] ghosts=new PaperGhost[4];
    internal PaperGhost cat;
    Transform door, slide, curtainL, curtainR, wardL, wardR, upper;
    GameObject nightSky, dawnSky;
    V slideHome, curtainLHome, curtainRHome, upperHome;
    Light moon, sun, gapLamp, windowGlow, closetGlow, bunkGlow;
    Material gapMat, spillMat, starMat, seamMat, mistMat, screenMat;
    Light screenLight;
    readonly Transform[] wash=new Transform[6];
    readonly Material[] spotMist=new Material[4];
    readonly Transform[] feet=new Transform[2];
    readonly List<(Transform t,V home,float seed,int spot)> mist=new();
    internal ParticleSystem poof, sparkle, scraps;
    internal TMP_Text clock;
    internal float dawn, age, blow, sway, moonDim, sag, peep, drawn;
    internal readonly float[] hint=new float[4];
    internal float doorAngle, wardAngle, slideOpen;

    internal void Build()
    {
        Load("Dorm");
        var gh=Load("Ghosts");
        foreach(Transform t in gh) t.gameObject.SetActive(false);
        foreach(var n in new[]{"Night_Sky","Dawn_Sky","Stars","Door_Gap","Laptop_Screen"}) Shadows(Find(n),false);
        view=View("Dorm eye",64,40,"DormGrade");
        view.nearClipPlane=SystemInfo.usesReversedZBuffer?.03f:.06f;     // OpenGL ES 的深度精度差
        Lights();
        Parts();
        Cast();
        foreach(var n in new[]{"LibPaper","LibPrint","LibKraft"}) { var m=Paint(n); m.SetFloat("_Emit",.10f); m.SetFloat("_Spec",.02f); m.SetColor("_Tint",new Color(.88f,.88f,.92f)); }
        Paint("LibDormPrint").SetFloat("_Emit",.07f);
        Mist();
        poof=Puffs("Poof",new Color(.55f,.20f,.80f),1.1f,.20f,1.1f,-.05f);
        sparkle=Puffs("Sparkle",new Color(1.4f,1.2f,.7f),1.2f,.09f,.7f,-.04f,"LibStar");
        scraps=Puffs("Scraps",new Color(.50f,.20f,.70f),2.6f,.05f,.15f,.06f,"LibStar");
        Tick(0,Eye);
    }

    void Lights()
    {
        // moonlight falls in through the balcony door, the window frame and the curtains throw their shadow on the floor and the bed
        moon=Lamp("Moon",LightType.Spot,new(-2.4f,5.6f,9.8f),Moon,MoonPower,26);
        moon.transform.localRotation=Quaternion.LookRotation(new V(.3f,.1f,-.7f)-moon.transform.localPosition);
        moon.spotAngle=30; moon.innerSpotAngle=17;
        Sharp(moon);
        sun=Lamp("Sunrise",LightType.Spot,new(1.9f,3.0f,9.0f),new Color(1,.80f,.55f),0,26);
        sun.transform.localRotation=Quaternion.LookRotation(new V(-.4f,.5f,-1.0f)-sun.transform.localPosition);
        sun.spotAngle=42; sun.innerSpotAngle=26;
        Sharp(sun);
        // warm corridor light leaking under the door
        gapLamp=Lamp("Door gap",LightType.Spot,new(-1.74f,.05f,-.47f),Warm,.9f,1.8f);
        gapLamp.transform.localRotation=Quaternion.LookRotation(new V(1,-.25f,0)); gapLamp.spotAngle=130; gapLamp.innerSpotAngle=60;
        windowGlow=Lamp("Window purple",LightType.Point,new(.25f,1.5f,3.45f),Purple,0,3.2f);
        closetGlow=Lamp("Closet purple",LightType.Point,new(1.45f,1.2f,-.15f),Purple,0,2.4f);
        bunkGlow=Lamp("Bunk purple",LightType.Point,new(0,1.45f,-1.55f),Purple,0,2.0f);
        gapMat=Skin(Find("Door_Gap"),"LibGlow");
        starMat=Skin(Find("Stars"),"LibGlow");
        // 沒寫完的報告還亮在桌上
        screenMat=Skin(Find("Laptop_Screen"),"LibDormPrint"); screenMat.SetFloat("_Emit",.42f);
        screenLight=Lamp("Laptop",LightType.Point,new(-1.30f,1.0f,1.78f),new Color(.62f,.76f,1),.30f,1.3f);
        Paint("LibNightSky"); Paint("LibDawnSky");
        spillMat=Glow(0,Color.black,soft);
        var spill=Card("Door spill",Flat(1),spillMat).transform; spill.localPosition=new V(-1.55f,.012f,-.47f); spill.localScale=new V(.75f,1,1.2f);
        seamMat=Glow(0,Color.black,soft);
        var seam=Card("Closet seam",Sheet(new(0,-1,-.5f),new(0,-1,.5f),new(0,1,.5f),new(0,1,-.5f)),seamMat).transform; seam.localPosition=new V(1.19f,1.05f,-.5f); seam.localScale=new V(1,.95f,.10f);
        var glassMat=Glow(0,new Color(.025f,.03f,.05f),soft);
        var glass=Card("Glass",Sheet(new(-.95f,0,0),new(.95f,0,0),new(.95f,2.2f,0),new(-.95f,2.2f,0)),glassMat).transform; glass.localPosition=new V(0,0,2.905f);
        var dark=Own(Paint("LibRubber")); dark.SetColor("_Tint",Color.black); dark.SetFloat("_Spec",0); dark.SetFloat("_Rim",0);
        for(int i=0;i<2;i++) { feet[i]=Card("Foot",Square(.12f),dark).transform; feet[i].localRotation=Quaternion.Euler(0,90,0); feet[i].gameObject.SetActive(false); }
        // the digits of the alarm clock on the left desk
        clock=new GameObject("Clock digits").AddComponent<TextMeshPro>();
        clock.transform.SetParent(transform,false); clock.transform.localPosition=new V(-1.30f,.815f,1.2135f);
        clock.rectTransform.sizeDelta=new Vector2(.14f,.06f); clock.font=CampusZoneRegistry.Instance.Font; clock.fontSize=.55f;
        clock.enableAutoSizing=true; clock.fontSizeMax=.55f; clock.fontSizeMin=.2f; clock.alignment=TextAlignmentOptions.Center; clock.color=new Color(.45f,1,.55f); clock.enableWordWrapping=false;
        clock.text="23:58";
    }

    void Parts()
    {
        door=Take("Door_Leaf"); slide=Take("Slide"); slideHome=slide.localPosition;
        curtainL=Take("Curtain_L"); curtainR=Take("Curtain_R"); curtainLHome=curtainL.localPosition; curtainRHome=curtainR.localPosition;
        wardL=Take("Ward_L"); wardR=Take("Ward_R");
        for(int i=0;i<6;i++) wash[i]=Take("Wash"+i);
        upper=Take("Upper_Mattress"); upperHome=upper.localPosition;
        nightSky=Find("Night_Sky").gameObject; dawnSky=Find("Dawn_Sky").gameObject; dawnSky.SetActive(false);
    }

    PaperGhost Ghost(string prefix,int faces,int hands,V head,float radius,float scale=1)
    {
        var g=new GameObject(prefix).AddComponent<PaperGhost>();
        g.transform.SetParent(transform,false);
        g.Build(this,prefix,faces,hands,head);
        g.radius=radius; g.transform.localScale=V.one*scale;
        foreach(var h in g.hands) h.localScale=V.one*scale;
        g.Show(false);
        return g;
    }

    void Cast()
    {
        ghosts[(int)Spot.Window]=Ghost("Tall",4,2,new V(0,1.62f,0),.32f,TallScale);
        ghosts[(int)Spot.Door]=Ghost("Warden",4,1,new V(0,1.13f,0),.32f);
        ghosts[(int)Spot.Closet]=Ghost("Hanger",4,1,new V(0,.88f,0),.30f);
        ghosts[(int)Spot.Bunk]=Ghost("Roomie",4,2,new V(0,.55f,0),.30f,.8f);
        ghosts[(int)Spot.Bunk].flip=true;
        cat=Ghost("Cat",2,0,new V(0,.30f,0),.16f,1.25f);
    }

    void Mist()
    {
        // purple fog around each haunted spot and in the corners; it thickens while something is coming and burns off at dawn
        var quad=Square(1);
        mistMat=Glow(7,Color.black,soft);
        for(int i=0;i<4;i++) spotMist[i]=Glow(7,Color.black,soft);
        V[] at={new(.2f,1.0f,3.3f),new(-.5f,1.6f,3.5f),new(-1.6f,.4f,-.5f),new(-1.65f,1.5f,-.3f),new(1.4f,.6f,-.4f),new(1.5f,1.6f,-.7f),new(0,1.7f,-1.7f),new(.3f,1.25f,-1.85f)};
        int[] owner={0,0,1,1,2,2,3,3};
        for(int i=0;i<at.Length;i++) { var c=Card("Mist",quad,spotMist[owner[i]]); mist.Add((c.transform,at[i],i*1.9f,owner[i])); }
        V[] corners={new(-1.6f,2.6f,2.6f),new(1.6f,2.6f,2.6f),new(1.6f,.3f,2.4f),new(-1.5f,2.6f,-1.8f),new(1.5f,2.6f,-1.6f)};
        foreach(var p in corners) { var c=Card("Mist",quad,mistMat); mist.Add((c.transform,p,p.x+p.z,-1)); }
    }

    const float TallScale=1.2f;   // 站在窗外最遠，放大一點才看得清楚
    static float Size(Spot s) => s==Spot.Bunk?.8f:s==Spot.Window?TallScale:1;
    static float Ease(float x) => Mathf.SmoothStep(0,1,Mathf.Clamp01(x));
    static V Path(float o,V a,V b,V c,V d) => o<1?V.Lerp(a,b,Ease(o)):o<2?V.Lerp(b,c,Ease(o-1)):V.Lerp(c,d,Ease(o-2));

    V Local(V world) => transform.InverseTransformPoint(world);

    /// 依怪談的進度擺出門窗、衣櫃、上舖與紙鬼。eye 與 forward 是世界座標的頭部位置與視線。
    internal void Pose(Haunt h,V eye,V forward)
    {
        var g=h.ghost; float o=h.o; int i=h.Index;
        hint[i]=h.cat?0:h.hint;
        g.shiver=h.shiver;
        bool show=h.Busy && (o>.02f || h.stage==Stage.Pounce);
        g.aim=null;
        V W(V local) => transform.TransformPoint(local);
        V at;
        switch(h.spot)
        {
            case Spot.Door:
                doorAngle=o<=1?28*o:o<=2?28+42*(o-1):70+8*(o-2);
                // peeks in past the open edge of the door, whole face in view
                at=Path(o,new V(-1.80f,0,.02f),new V(-1.56f,0,.02f),new V(-1.25f,0,-.18f),new V(-1.0f,.04f,-.28f));
                var edge=DoorHinge+new V(Mathf.Sin(doorAngle*Mathf.Deg2Rad),0,Mathf.Cos(doorAngle*Mathf.Deg2Rad))*.93f;
                Hand(g,0,o>.05f && o<.9f && h.stage!=Stage.Pounce && h.stage!=Stage.Retreat,edge+new V(.04f,.82f,.03f),eye,false);   // low on the door edge, never over the face
                if(o<.3f) g.aim=W(edge+new V(.04f,.82f,.03f));   // only the hand on the door edge shows yet
                // two dark feet stand in the light under the door while it waits outside
                bool feetOn=h.Busy && h.stage!=Stage.Retreat && o<.4f && h.hint>.25f;
                for(int k=0;k<2;k++) { feet[k].gameObject.SetActive(feetOn); feet[k].localPosition=new V(-1.86f,.015f,Mathf.Lerp(-.95f,-.47f,Ease(h.hint))+(k*2-1)*.11f); }
                break;
            case Spot.Window:
                at=Path(o,new V(-.62f,-.34f,3.34f),new V(.40f,-.32f,3.20f),new V(.28f,-.22f,2.62f),new V(.16f,-.14f,2.10f));
                slideOpen=Mathf.Clamp01(o-1)*.85f;
                blow=Mathf.Clamp01(o-1)*(1+.4f*Mathf.Clamp01(o-2));
                moonDim=h.stage==Stage.Approach?Mathf.Sin(Mathf.PI*h.U)*.55f:0;
                peep=h.Busy && h.stage!=Stage.Approach?Mathf.Clamp01(o*1.6f):0;
                for(int k=0;k<2;k++) Hand(g,k,o>.55f && o<1.15f && h.stage!=Stage.Pounce && h.stage!=Stage.Retreat,new V(at.x+(k*2-1)*.36f,1.30f+.03f*Mathf.Sin(age*4+k*2),3.07f),eye,false,Mathf.Clamp01((o-.55f)*4)); // 兩隻手貼在玻璃上
                break;
            case Spot.Closet:
                wardAngle=(o<=1?22*o:o<=2?22+52*(o-1):74)+(h.stage==Stage.Approach?2.2f*h.hint*Mathf.Sin(age*31):0);
                at=Path(o,new V(1.24f,.52f,-.44f),new V(1.10f,.52f,-.56f),new V(.98f,.55f,-.30f),new V(.74f,.62f,-.24f));   // leans out of the crack in front of the closed half
                var wedge=WardHinge+new V(-Mathf.Sin(wardAngle*Mathf.Deg2Rad),0,-Mathf.Cos(wardAngle*Mathf.Deg2Rad))*.8f;
                Hand(g,0,o>.05f && o<.9f && h.stage!=Stage.Pounce && h.stage!=Stage.Retreat,wedge+new V(-.04f,.86f,.02f),eye,false);
                if(o<.3f) g.aim=W(wedge+new V(-.04f,.86f,.02f));   // a sleeve poking out of the crack
                break;
            default:
                sag=h.stage==Stage.Approach?h.hint:Mathf.Max(0,1-o);
                at=Path(o,new V(0,2.08f,-1.62f),new V(0,1.84f,-1.60f),new V(0,1.55f,-1.42f),new V(0,1.6f,-1.10f));
                for(int k=0;k<2;k++) Hand(g,k,o>.05f && o<.85f && h.stage!=Stage.Pounce && h.stage!=Stage.Retreat,new V((k*2-1)*.22f,1.56f,-1.62f),eye,true,.8f);
                if(o<.3f) g.aim=W(new V(0,1.45f,-1.62f));   // paper hands and the nightcap coming through the slats
                if(h.stage==Stage.Approach && Random.value<Time.deltaTime*4*h.hint) Burst(scraps,transform.TransformPoint(new V(Random.Range(-.35f,.35f),1.6f,Random.Range(-1.8f,-1.4f))),1);
                break;
        }
        if(h.stage==Stage.Pounce)
        {
            // flies straight into your face from where it was, then shakes there
            var target=eye+forward*.62f-V.up*.10f;
            g.transform.position=V.Lerp(h.pounceFrom,target,Ease(h.t/.22f));
            g.transform.localScale=V.one*Size(h.spot); g.reach=1; g.flail=0;
            g.Face(3); g.shiver=0;
        }
        else
        {
            g.transform.localPosition=at;
            float big=1+.12f*Mathf.Clamp01(o-2);
            g.transform.localScale=V.one*big*Size(h.spot); g.reach=Mathf.Clamp01(o-1.6f)*(1-h.shiver); g.flail=h.stage==Stage.Retreat?1-h.U*.5f:0;
            g.Face(h.stage==Stage.Retreat?2:h.lit || h.litFor>0?1:h.stage==Stage.WindUp?3:0);
        }
        g.Show(show);
        h.shown=show && (g.aim==null || g.hands[0].gameObject.activeSelf);
        g.Tick(Time.deltaTime,eye);
    }

    void Hand(PaperGhost g,int k,bool on,V local,V eye,bool flip,float scale=1)
    {
        if(k>=g.hands.Count) return;
        var t=g.hands[k]; t.gameObject.SetActive(on);
        if(!on) return;
        t.localPosition=local;
        var to=eye-t.position; to.y=0;
        if(to.sqrMagnitude>.001f) t.rotation=Quaternion.LookRotation(-to)*(flip?Quaternion.Euler(0,0,180):Quaternion.identity);
        t.localScale=V.one*scale;
    }

    /// 校貓阿橘沿著陽台欄杆走來、坐下看看你、再走掉。
    internal void PoseCat(Haunt h,V eye,bool happy)
    {
        float x=h.stage==Stage.Approach?Mathf.Lerp(-1.75f,-.05f,h.U):h.stage==Stage.Peek?-.05f:h.stage==Stage.Retreat?Mathf.Lerp(-.05f,1.8f,h.U):-2;
        bool walking=h.stage==Stage.Approach || h.stage==Stage.Retreat;
        cat.transform.localPosition=new V(x,1.085f+(walking?Mathf.Abs(Mathf.Sin(age*9))*.025f:0),3.97f);
        cat.bob=0; cat.shiver=0;
        cat.Face(happy?1:0);
        cat.Show(h.Busy);
        cat.Tick(Time.deltaTime,eye);
    }

    // ---------------------------------------------------------------- every frame
    internal void Tick(float dt,V eye)
    {
        age+=dt;
        door.localRotation=Quaternion.Euler(0,doorAngle,0);
        wardR.localRotation=Quaternion.Euler(0,wardAngle,0);
        wardL.localRotation=Quaternion.Euler(0,-.8f*hint[2]*Mathf.Sin(age*27+1),0);
        slide.localPosition=slideHome+V.left*slideOpen;
        // curtains: breathing a little, swaying when the wind comes, blown in when the window opens, drawn back at dawn
        sway=Mathf.MoveTowards(sway,hint[0],dt*2);
        float a=1.5f+1.5f*Mathf.Sin(age*.8f)+sway*(5+5*Mathf.Sin(age*3.1f))+blow*(20+4*Mathf.Sin(age*5.3f));   // 風往房間裡吹，窗簾只會往內飄，不會穿牆
        float open=Ease(dawn*1.4f);
        curtainL.localRotation=Quaternion.Euler(a,0,-a*.15f); curtainR.localRotation=Quaternion.Euler(a*.9f,0,a*.15f);
        drawn=Mathf.MoveTowards(drawn,peep,dt*4); open=Mathf.Max(open,drawn*.85f);   // 她探頭時窗簾被撥開一點，整個人才看得到
        curtainL.localPosition=curtainLHome+V.left*.38f*open; curtainR.localPosition=curtainRHome+V.right*.38f*open;
        for(int i=0;i<6;i++) wash[i].localRotation=Quaternion.Euler((2+9*sway+7*blow)*Mathf.Sin(age*(1.1f+.13f*i)+i*1.7f)-6*sway,0,2.2f*Mathf.Sin(age*.9f+i*2.1f));
        curtainL.localScale=curtainR.localScale=new V(1-.4f*open,1,1);
        upper.localPosition=upperHome+V.down*(.035f*sag*(.6f+.4f*Mathf.Sin(age*5)));
        upper.localRotation=Quaternion.Euler(1.2f*sag*Mathf.Sin(age*2.3f),0,.8f*sag*Mathf.Sin(age*3.1f));
        // lights
        float night=1-Ease(dawn);
        moon.intensity=MoonPower*(1-moonDim)*night;
        sun.intensity=dawn*dawn*900;
        var gapCol=Color.Lerp(Warm,Purple,Ease(hint[1]*1.3f));
        float gapFlicker=hint[1]>.05f?.75f+.25f*Mathf.PerlinNoise(age*9,1):1;
        gapLamp.color=gapCol; gapLamp.intensity=(.9f+1.4f*hint[1])*gapFlicker*night+.3f*dawn;
        gapMat.SetColor("_Tint",gapCol*1.2f*gapFlicker); gapMat.SetFloat("_Emit",1.6f*night+.4f);
        spillMat.SetColor("_Color",gapCol*(.16f+.22f*hint[1])*gapFlicker*night);
        seamMat.SetColor("_Color",Purple*(.55f*hint[2]+.15f*Mathf.Clamp01(wardAngle/14))*night);
        windowGlow.intensity=(1.6f*hint[0])*night; closetGlow.intensity=1.1f*hint[2]*night; bunkGlow.intensity=.7f*hint[3]*night;
        screenMat.SetFloat("_Emit",.42f+.03f*Mathf.Sin(age*7)*night); screenLight.intensity=(.30f+.03f*Mathf.Sin(age*7))*night;
        starMat.SetFloat("_Emit",(.75f+.25f*Mathf.Sin(age*.9f))*night);
        nightSky.SetActive(dawn<.5f); dawnSky.SetActive(dawn>=.5f);
        mistMat.SetColor("_Color",new Color(.035f,.012f,.065f)*night);
        for(int i=0;i<4;i++) spotMist[i].SetColor("_Color",new Color(.04f,.014f,.075f)*(1+4f*hint[i])*night);
        foreach(var (t,home,seed,s) in mist)
        {
            t.localPosition=home+new V(.15f*Mathf.Sin(age*.35f+seed),.08f*Mathf.Sin(age*.5f+seed*2),.1f*Mathf.Cos(age*.3f+seed));
            t.localScale=V.one*(1.2f+.25f*Mathf.Sin(age*.7f+seed)+(s>=0?.6f*hint[s]:0));
            t.gameObject.SetActive(night>.02f);
        }
        var sky=Color.Lerp(new Color(.11f,.13f,.27f),new Color(.95f,.84f,.72f),Ease(dawn));
        var ground=Color.Lerp(new Color(.05f,.05f,.11f),new Color(.52f,.44f,.40f),Ease(dawn));
        Air(sky,ground,Color.Lerp(new Color(.02f,.02f,.06f),new Color(.9f,.8f,.7f),dawn),.012f,Color.black,0);
    }

    /// 所有怪談都退場後把門窗收回原狀（重來或換段時用）。
    internal void Calm()
    {
        doorAngle=wardAngle=slideOpen=blow=moonDim=sag=peep=0;
        for(int i=0;i<4;i++) hint[i]=0;
        foreach(var g in ghosts) { g.Show(false); foreach(var h in g.hands) h.gameObject.SetActive(false); }
        cat.Show(false);
        foreach(var f in feet) f.gameObject.SetActive(false);
    }
}
}
