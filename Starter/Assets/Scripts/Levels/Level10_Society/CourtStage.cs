using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level10_Society
{
/// 鏡頭位置與看向的點。
internal readonly struct Shot
{
    internal readonly V eye, look; internal readonly float fov;
    internal Shot(V eye,V look,float fov) { this.eye=eye; this.look=look; this.fov=fov; }
}

/// 晨光大法庭：法官席、證人台、辯方與檢方席、旁聽席，加上光影、紫霧與證物。
internal sealed class CourtStage : PaintedStage
{
    internal static readonly V JudgeAt=new(0,1.95f,7.65f), WitnessAt=new(0,.12f,2.52f), BearAt=new(-6.15f,.24f,.25f), AliAt=new(-6.2f,.24f,1.9f), EagleAt=new(6.15f,.24f,.8f);
    internal static readonly V Pedestal=new(0,4.38f,11.05f), Offstage=new(3.6f,.12f,3.4f), LampAt=new(0,7,6), GooseSeat=new(2.75f,0,-4.42f), FoxSeat=new(1.55f,0,-4.42f), WinchAt=new(-9.7f,1.5f,5.6f);
    internal const float ScaleSize=.85f, Ceiling=9.4f;
    internal static readonly Shot Wide=new(new(0,6.0f,-11.4f),new(0,2.0f,3.5f),50), Judge=new(new(0,2.6f,4.3f),new(0,3.05f,7.6f),34),
        Witness=new(new(0,2.3f,-1.3f),new(0,1.55f,2.5f),28), Defense=new(new(-2.95f,1.75f,-1.25f),new(-6.0f,1.2f,.9f),40),
        Prosecution=new(new(3.6f,1.8f,-1.1f),new(6.05f,1.45f,.9f),36), Desk=new(new(-3.2f,2.25f,-.75f),new(-5.0f,.80f,.6f),40),
        Push=new(new(-3.45f,1.6f,-.55f),new(-6.1f,1.3f,.85f),33), Gallery=new(new(0,2.5f,.6f),new(0,1.25f,-7),46),
        Climax=new(new(0,2.4f,-1.6f),new(0,5.15f,6),52), Niche=new(new(0,5.2f,5.4f),new(0,4.75f,11),38),
        JudgeNear=new(new(.12f,3.05f,5.55f),new(0,3.12f,7.6f),30), WitnessNear=new(new(.42f,1.95f,.35f),new(0,1.78f,2.5f),34), EagleNear=new(new(4.35f,1.75f,-.05f),new(6.1f,1.72f,.8f),34),
        Ali=new(new(-4.45f,1.45f,.35f),new(-6.15f,1.12f,1.75f),36), AliNear=new(new(-4.95f,1.35f,1.2f),new(-6.2f,1.15f,1.9f),34), Think=new(new(-3.75f,1.6f,-.95f),new(-6.0f,1.30f,.62f),36),
        First=new(new(2.3f,5.0f,.4f),new(0,6.9f,6),44), Lamp=new(new(1.3f,4.9f,2.0f),new(0,6.75f,6),44), LampNear=new(new(.75f,5.8f,3.3f),new(0,6.72f,6),44), Fog=new(new(.7f,4.7f,.6f),new(0,4.75f,5.5f),42), Winch=new(new(-8.1f,1.85f,4.15f),new(-9.72f,1.5f,5.62f),40),
        ThinkNear=new(new(-4.0f,1.56f,-.75f),new(-6.0f,1.32f,.72f),36), WitnessLeft=new(new(-1.5f,2.0f,-.75f),new(0,1.6f,2.5f),30), WitnessRight=new(new(1.45f,2.45f,-.7f),new(0,1.55f,2.5f),30), WitnessWide=new(new(0,2.9f,-3.2f),new(0,1.6f,2.5f),36), CrowdNear=new(new(-2.6f,1.6f,-2.4f),new(-2.9f,1.15f,-5.3f),40),
        Front=new(new(0,3.1f,-1.9f),new(0,2.5f,6),46), Seats=new(new(1.35f,1.85f,-1.0f),new(2.05f,1.2f,-4.42f),40);
    internal Camera view;
    internal ParticleSystem smoke, stars, confetti, shards, sparkle, ring, gold, glitter, feathers;
    internal Transform scale, beam, panL, panR, thief, gavel, puddle, hanging, rope, drape, crank, stain;
    /// 天平還偽裝成吊燈的時候戴著的東西：假蠟燭、珠串和紫霧。
    internal readonly List<Transform> costume=new();
    internal readonly Dictionary<string,Transform> items=new(); internal readonly Dictionary<string,V> itemHome=new(); internal readonly Dictionary<string,Quaternion> itemTurn=new();
    /// 絞盤放下多少（公尺）、窗簾拉開多少、天平搖晃的幅度。
    internal float lowered, drawn, sway=1, beamTilt=11, leak;
    Transform drop; float dropAge=-4, dropWait=6; internal event System.Action Dripped;
    internal float fog=1, party, glory, hush, near;
    internal Light lamp, key;
    internal Material goo;
    readonly List<(Transform t,V home,float seed)> folk=new(), mist=new();
    readonly List<Material> shafts=new();
    Material mistGlow, nicheGlow, paneLight;
    Light stageSpot, nicheLight, lampGlow;
    float age, cheer, murmur;

    internal TMP_Text Text3(Transform parent,V p,Vector2 size,float points,Color color,Quaternion turn,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=new GameObject("Print").AddComponent<TextMeshPro>();
        t.transform.SetParent(parent,false);
        t.transform.localPosition=p;
        t.transform.localRotation=turn;
        t.rectTransform.sizeDelta=size;
        t.font=CampusZoneRegistry.Instance.Font;
        t.fontSize=points;
        t.alignment=align;
        t.color=color;
        t.enableWordWrapping=false;
        return t;
    }

    internal void Build(string dateText)
    {
        Load("Court");
        var cast=Load("Cast");
        foreach(Transform t in cast) t.gameObject.SetActive(false);
        foreach(var n in new[]{"Panes","Carpet","Banners"}) Shadows(Find(n),false);
        Slime();
        view=View("Court camera",38,80,"CourtGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.12f;     // OpenGL ES 的深度精度差
        Lights();
        Props();
        Signs(dateText);
        Crowd();
        smoke=Puffs("Fog burst",new Color(.46f,.18f,.70f),1.3f,1.0f,2.4f,-.05f);
        stars=Puffs("Stars",new Color(1.6f,1.15f,.35f),.8f,.24f,4.5f,.6f,"LibStar");
        sparkle=Puffs("Sparkle",new Color(1.4f,1.2f,.6f),.9f,.10f,.5f,-.05f,"LibStar");
        glitter=Puffs("Glitter",new Color(1.5f,1.25f,.6f),.7f,.022f,.25f,-.02f,"LibStar");
        ring=Puffs("Thump",new Color(1.2f,1.0f,.7f),.25f,1.6f,0,0,"LibRing");
        gold=Puffs("Gold trail",new Color(1.6f,1.1f,.35f),.6f,.22f,.4f,-.1f,"LibStar");
        shards=Puffs("Shards",new Color(.85f,.35f,1.3f),1.1f,.16f,6.5f,1.2f,"LibStar");
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.18f,8,.35f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.78f,.30f),new Color(.40f,.62f,1));
        var m=shards.main; m.maxParticles=600;
        drips=Puffs("Drip splash",new Color(.62f,.26f,.95f),.5f,.10f,1.6f,1.2f);
        feathers=Puffs("Feathers",new Color(.52f,.34f,.22f),2.6f,.24f,5,.35f,"LibFeather");
        Tick(0);
    }

    /// 模型裡叫 LibGoo 的面改用紫霧黏液。
    void Slime()
    {
        goo=Keep(new Material(Resources.Load<Shader>("LibraryGoo")));
        goo.SetFloat("_Level",.9f);
        foreach(var r in GetComponentsInChildren<Renderer>(true))
        {
            var s=r.sharedMaterials; bool any=false;
            for(int i=0;i<s.Length;i++) if(s[i]==Paint("LibGoo")) { s[i]=goo; any=true; }
            if(any) r.sharedMaterials=s;
        }
    }

    void Lights()
    {
        // 晨光從左牆三扇高窗斜射進來，窗格的影子落在地上。
        key=Lamp("Sun",LightType.Spot,new(-24,15.5f,-2.0f),new Color(1,.86f,.64f),900,70);
        key.transform.localRotation=Quaternion.LookRotation(new V(1.5f,0,1.4f)-key.transform.localPosition);
        key.spotAngle=42; key.innerSpotAngle=30;
        Sharp(key);
        foreach(float y in new[]{-7.0f,-.5f}) Lamp("Chandelier",LightType.Point,new(0,6.6f,y),new Color(1,.80f,.56f),7,11);
        lampGlow=Lamp("Chandelier",LightType.Point,new(0,6.6f,LampAt.z),new Color(1,.80f,.56f),7,11);
        foreach(float z in new[]{-7.0f,-1.5f,4.0f}) Lamp("Sconce",LightType.Point,new(9.3f,3.6f,z),new Color(1,.78f,.52f),2.2f,5);
        stageSpot=Lamp("Witness light",LightType.Spot,new(0,8.6f,-1.6f),new Color(1,.93f,.82f),26,16);
        stageSpot.transform.localRotation=Quaternion.LookRotation(new V(0,1.3f,2.5f)-stageSpot.transform.localPosition);
        stageSpot.spotAngle=26; stageSpot.innerSpotAngle=12;
        Lamp("Bench fill",LightType.Point,new(0,4.6f,4.6f),new Color(.95f,.88f,1),4,8);
        Lamp("Defense fill",LightType.Point,new(-3.4f,3.0f,-.6f),new Color(1,.92f,.80f),3.5f,7);
        Lamp("Prosecution fill",LightType.Point,new(3.4f,3.0f,-.6f),new Color(1,.92f,.80f),3.0f,7);
        nicheLight=Lamp("Niche",LightType.Point,new(0,6.4f,10.3f),new Color(1,.74f,.32f),0,6);
        lamp=Lamp("Inspect lamp",LightType.Point,V.zero,new Color(1,.95f,.86f),0,2.5f);
        // 光束
        var sun=(new V(1.5f,0,1.4f)-new V(-24,15.5f,-2.0f)).normalized;
        foreach(float y in new[]{-7.0f,-1.5f,4.0f})
        {
            var g=Glow(1,new Color(.55f,.44f,.28f));
            shafts.Add(g);
            V w=new(-10.1f,4.6f,y);
            for(int k=0;k<2;k++)
            {
                V side=k==0?V.forward*1.15f:V.Cross(sun,V.forward).normalized*1.15f;
                Card("Shaft",Sheet(w-side,w-side+sun*13,w+side+sun*13,w+side),g);
            }
        }
        paneLight=Paint("LibSky");
        mistGlow=Glow(7,Color.black,soft);
        var quad=Square(1);
        for(int i=0;i<30;i++)
        {
            var home=new V(Random.Range(-9f,9f),Random.Range(.1f,1.2f),Random.Range(-11f,9f));
            mist.Add((Card("Mist",quad,mistGlow).transform,home,i*1.9f));
        }
        nicheGlow=Glow(7,Color.black,soft);
        var halo=Card("Niche halo",Square(4.2f),nicheGlow).transform; halo.localPosition=Pedestal+new V(0,.9f,-.2f);
    }

    void Props()
    {
        // 先 Take 再移動父物件，零件才會跟著走。
        scale=Group("Scale",V.zero);
        Take("Scale_Base",scale);
        beam=Take("Scale_Beam",scale);
        panL=Take("Scale_PanL",beam); panR=Take("Scale_PanR",beam);
        costume.Add(Take("Fake_L",panL)); costume.Add(Take("Fake_R",panR)); costume.Add(Take("Fake_Goo",scale));
        scale.localPosition=Pedestal; scale.localScale=V.one*ScaleSize;
        puddle=Card("Pedestal goo",Flat(.9f),goo).transform; puddle.localPosition=Pedestal+V.up*.012f;
        thief=Take("Fog_Body"); thief.gameObject.SetActive(false);
        gavel=Copy("Gavel",transform); gavel.gameObject.SetActive(false);
        Hang();
        // 證物擺在辯方席的綠絨桌上，拿到了才出現。
        void Lay(string id,V at,Quaternion turn,V box)
        {
            var t=Take(id); items[id]=t; itemHome[id]=at; itemTurn[id]=turn; t.localPosition=at; t.localRotation=turn;
            t.gameObject.AddComponent<BoxCollider>().size=box; t.gameObject.SetActive(false);
        }
        Quaternion Lie(float yaw) => Quaternion.Euler(90,0,yaw);
        Lay("Tea",new(-4.95f,.93f,-.25f),Quaternion.Euler(0,-20,0),new(.10f,.155f,.10f));
        Lay("Card",new(-4.85f,.862f,.55f),Lie(12),new(.175f,.11f,.012f));
        Lay("Note",new(-5.05f,.862f,1.30f),Lie(-14),new(.215f,.16f,.01f));
        Lay("Plaque",new(-5.12f,.925f,.12f),Quaternion.Euler(0,-70,0),new(.20f,.13f,.05f));
        Lay("Photo",new(-4.78f,.862f,1.02f),Lie(24),new(.20f,.145f,.01f));
        Lay("Postcard",new(-4.80f,.862f,1.62f),Lie(6),new(.215f,.145f,.01f));
        Lay("Memo",new(-5.10f,.862f,.82f),Lie(-6),new(.165f,.22f,.01f));
        Lay("Corner",new(-4.72f,.862f,.32f),Lie(40),new(.056f,.045f,.012f));
        cardClean=Paint("LibAccessClean"); cardFogged=Paint("LibAccess"); bitFogged=Paint("LibAccessBit");
        badge=Take("Badge");
        Hide("Gavel");
    }

    internal Transform badge; Material cardClean, cardFogged, bitFogged; bool cleanCard;

    /// 碎角拼上去之後，紫霧散開，門禁卡和碎角都換成看得到名字的印刷。
    internal void CleanCard(bool on)
    {
        if(on==cleanCard) return; cleanCard=on;
        foreach(var id in new[]{"Card","Corner"}) foreach(var r in items[id].GetComponentsInChildren<Renderer>(true))
        {
            var m=r.sharedMaterials; var dull=id=="Card"?cardFogged:bitFogged;
            for(int i=0;i<m.Length;i++) if(m[i]==(on?dull:cardClean)) m[i]=on?cardClean:dull;
            r.sharedMaterials=m;
        }
    }

    /// 法官席上方的吊燈、把它吊起來的鋼索，還有窗簾後面的絞盤。
    void Hang()
    {
        hanging=Take("Lamp"); rope=Take("Lamp_Rope"); drape=Take("Drape"); crank=Take("Winch_Crank");
        drop=GameObject.CreatePrimitive(PrimitiveType.Sphere).transform; Destroy(drop.GetComponent<Collider>()); drop.SetParent(transform,false); drop.GetComponent<Renderer>().sharedMaterial=goo; drop.localScale=V.one*.07f; drop.gameObject.SetActive(false);
        stain=Card("Goo on the bench",Flat(.34f),goo).transform; stain.localPosition=new V(.42f,2.606f,6.42f); stain.localScale=V.one*.4f;
    }

    /// 把天平掛到吊燈底下打扮成吊燈的一部分，或放回台座。
    internal void Disguise(bool on)
    {
        scale.gameObject.SetActive(true); lowered=0;
        scale.SetParent(on?hanging:transform,false); scale.localPosition=on?new V(0,-1.02f,0):Pedestal; scale.localRotation=Quaternion.identity; scale.localScale=V.one*ScaleSize;
        foreach(var c in costume) c.gameObject.SetActive(on);
        beamTilt=on?11:0; sway=on?1:0; stain.gameObject.SetActive(on); leak=on?1:0; drop.gameObject.SetActive(false); dropAge=-5;
        puddle.gameObject.SetActive(on);
    }
    internal V LampSpot => hanging.position+V.down*.7f;
    internal void DripNow() { if(leak>0) dropAge=0; }

    void Swing(float dt)
    {
        float s=Mathf.Sin(age*1.25f)*sway;
        hanging.localPosition=LampAt+V.down*lowered; hanging.localRotation=Quaternion.Euler(1.1f*s,0,1.6f*Mathf.Sin(age*1.02f+1)*sway);
        rope.localScale=new V(1,Ceiling-(LampAt.y+.97f-lowered),1);
        drape.localScale=new V(1,1,1-.80f*Mathf.SmoothStep(0,1,drawn));
        lampGlow.transform.localPosition=LampAt+V.down*(lowered+.4f);
        // 紫霧一滴一滴落在審判長桌上
        if(leak<=0) return; dropAge+=dt; if(dropAge>dropWait) { dropAge=0; dropWait=7+5*Random.value; }
        const float top=5.72f, bottom=2.62f; float fall=dropAge<.7f?0:4.9f*(dropAge-.7f)*(dropAge-.7f); bool air=dropAge>=0 && top-fall>bottom;
        if(drop.gameObject.activeSelf && !air && dropAge>0) { Burst(drips,transform.TransformPoint(new V(.42f,bottom+.03f,6.42f)),7); stain.localScale=V.one*Mathf.Min(1.5f,stain.localScale.x+.12f); Dripped?.Invoke(); }
        drop.gameObject.SetActive(air); if(air) { drop.localPosition=new V(.42f,top-fall,6.42f); float g=Mathf.Clamp01(dropAge/.7f); drop.localScale=new V(.07f,.07f+.05f*(dropAge>.7f?1:0),.07f)*g; }
    }
    ParticleSystem drips;

    void Signs(string dateText)
    {
        var lean=Quaternion.Euler(20,0,0);
        Text3(transform,new(0,2.69f,6.03f),new(.8f,.14f),1.05f,new Color(.22f,.12f,.04f),lean).text="審判長";
        Text3(transform,new(1.9f,2.69f,6.07f),new(.8f,.14f),.80f,new Color(1,.90f,.70f),lean).text=dateText;
        Text3(transform,new(-4.45f,.56f,.8f),new(.6f,.14f),1.0f,new Color(.22f,.12f,.04f),Quaternion.Euler(0,-90,0)).text="辯　方";
        Text3(transform,new(4.45f,.56f,.8f),new(.6f,.14f),1.0f,new Color(.22f,.12f,.04f),Quaternion.Euler(0,90,0)).text="檢　方";
        Text3(transform,new(9.80f,6.7f,4.0f),new(3.6f,.7f),6.0f,new Color(1,.80f,.40f),Quaternion.Euler(0,90,0)).text="公 平 ・ 正 義";
    }

    void Crowd()
    {
        var r=new System.Random(10);
        float[] rows={-5.3f,-6.8f,-8.3f,-9.8f};
        for(int row=0;row<4;row++)
            for(int side=-1;side<=1;side+=2)
                for(int k=0;k<4;k++)
                {
                    if(r.NextDouble()<.18) continue;
                    var t=Copy("Crowd"+r.Next(6),transform);
                    var home=new V(side*(1.9f+k*1.85f+(float)r.NextDouble()*.6f),.47f,rows[row]+.05f);
                    t.localPosition=home; t.localScale=V.one*1.28f;
                    var tint=Color.HSVToRGB((float)r.NextDouble(),.35f+.3f*(float)r.NextDouble(),.95f);
                    Skin(t,"LibCoat").SetColor("_Tint",tint);
                    Skin(t,"LibFur").SetColor("_Tint",Color.HSVToRGB((float)r.NextDouble(),.25f,1));
                    folk.Add((t,home,(float)r.NextDouble()*9));
                }
        for(int i=0;i<6;i++) Hide("Crowd"+i);
    }

    internal void Murmur(float amount) => murmur=Mathf.Max(murmur,amount);
    internal void Cheer(float amount) => cheer=Mathf.Max(cheer,amount);

    internal void Tick(float dt,V eye=default)
    {
        age+=dt;
        Swing(dt);
        beam.localRotation=Quaternion.Euler(0,0,beamTilt+sway*1.5f*Mathf.Sin(age*1.7f)); panL.localRotation=panR.localRotation=Quaternion.Inverse(beam.localRotation);
        murmur=Mathf.MoveTowards(murmur,0,dt*.6f);
        if(party>0)
        {
            party+=dt;
            if(Random.value<dt*6) Burst(confetti,transform.TransformPoint(new V(Random.Range(-7f,7f),Random.Range(6f,8f),Random.Range(-8f,6f))),24);
        }
        foreach(var (t,home,seed) in folk)
        {
            float jump=cheer>0?Mathf.Abs(Mathf.Sin(age*7+seed))*.22f*cheer:0, jolt=murmur*.05f*Mathf.Sin(age*23+seed*3);
            t.localPosition=home+new V(jolt,.02f*Mathf.Sin(age*1.6f+seed)+jump,0);
            var d=eye-t.position; d.y=0;
            if(d.sqrMagnitude>.01f) t.rotation=Quaternion.Slerp(t.rotation,Quaternion.LookRotation(-d),1-Mathf.Exp(-6*dt));
        }
        float f=fog;
        mistGlow.SetColor("_Color",Color.Lerp(Color.black,new Color(.09f,.03f,.14f),f));
        foreach(var (t,home,seed) in mist)
        {
            t.localPosition=home+new V(1.3f*Mathf.Sin(age*.2f+seed),.2f*Mathf.Sin(age*.5f+seed*2),0);
            t.localScale=V.one*(3.8f+.5f*Mathf.Sin(age*.7f+seed));
            if(eye!=default) t.rotation=Quaternion.LookRotation(t.position-eye);
            t.gameObject.SetActive(f>.01f);
        }
        float bright=1-.35f*f+.25f*glory;
        foreach(var g in shafts) g.SetColor("_Color",new Color(.55f,.44f,.28f)*bright*(.85f+.15f*Mathf.Sin(age*.6f))*(1-Mathf.Max(hush,near)));
        key.intensity=900*(.7f+.3f*(1-f))+300*glory;
        nicheGlow.SetColor("_Color",Color.Lerp(new Color(.40f,.12f,.55f)*f,new Color(1.0f,.62f,.20f),glory)*(.85f+.15f*Mathf.Sin(age*2)));
        nicheLight.intensity=glory*14+(1-glory)*f*7; nicheLight.color=Color.Lerp(new Color(.7f,.35f,1),new Color(1,.74f,.32f),glory);
        stageSpot.intensity=26+10*glory;
        lampGlow.color=Color.Lerp(new Color(1,.80f,.56f),new Color(.86f,.62f,1),sway*.35f); lampGlow.intensity=(7+3*sway+.6f*sway*Mathf.Sin(age*9)*Mathf.Sin(age*2.3f));
        if(puddle.gameObject.activeSelf) puddle.localScale=V.one*(1+.06f*Mathf.Sin(age*3));
        Air(Color.Lerp(new Color(.46f,.47f,.56f),new Color(.42f,.38f,.52f),f),Color.Lerp(new Color(.40f,.30f,.22f),new Color(.34f,.26f,.28f),f),
            Color.Lerp(new Color(.70f,.66f,.62f),new Color(.44f,.32f,.54f),f),.003f+.003f*f,new Color(.10f,.09f,.08f),0);
    }
}
}
