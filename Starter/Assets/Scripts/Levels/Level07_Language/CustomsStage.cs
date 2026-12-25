using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 紙雕航廈：櫃檯、今日規定看板、X 光機、證件照相館與光影。四個場面在 CustomsSets.cs。
internal sealed partial class CustomsStage : PaintedStage
{
    internal static readonly Vector3 Booth=new(0,-30,0), Counter=new(.12f,0,2.38f);
    internal readonly Vector3[] flight={new(.12f,1.9f,2.38f),new(.9f,2.6f,1.2f),new(-1.7f,3.2f,2.4f),new(-1.2f,3.9f,5.5f),new(1.4f,3.7f,9),new(.4f,4.0f,14),new(3,7.5f,30)};
    internal Camera view;
    internal ParticleSystem smoke, stars, dust, confetti, twinkle, ring;
    internal float fog=1, party, alarm, dark;
    internal Transform bubble, scanScreen;
    internal TMP_Text speech;
    internal Material bubbleGlow;
    readonly List<(Transform t,Vector3 home,float size,float seed)> mist=new();
    readonly List<Transform> items=new();
    readonly List<Material> itemGlow=new();
    Material mistGlow, scanLine, caseGlow;
    Transform scanBar;
    TMP_Text board, scanText;
    Light alarmLight;
    Camera booth;
    RenderTexture portrait, crowd;
    readonly RenderTexture[] pets=new RenderTexture[4];
    float age, boardFlip=1, scanAge=9, nextPuff;
    string departed="";

    internal Material Ink(float mode,Texture map,Color color)
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryInk")));
        m.SetFloat("_Mode",mode);
        m.SetColor("_Color",color);
        if(map) m.SetTexture("_BaseMap",map);
        return m;
    }

    internal TMP_Text Text3(Transform parent,Vector3 p,Vector2 size,float points,Color color,Quaternion turn,TextAlignmentOptions align=TextAlignmentOptions.Center)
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

    internal static Vector3 Path(Vector3[] p,float t)
    {
        float f=Mathf.Clamp01(t)*(p.Length-1);
        int i=Mathf.Min((int)f,p.Length-2); f-=i;
        Vector3 a=p[Mathf.Max(0,i-1)], b=p[i], c=p[i+1], d=p[Mathf.Min(p.Length-1,i+2)];
        return .5f*((2*b)+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f*f*f);
    }

    internal void Build()
    {
        Load("Customs"); Load("CustomsSets");
        var cast=Load("Travelers");
        foreach(Transform t in cast) t.gameObject.SetActive(false);
        view=View("Customs camera",50,90,"CustomsGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.15f;     // OpenGL ES 的深度精度差
        Lights();
        Signs();
        Sets();
        Scanner();
        smoke=Puffs("Fog burst",new Color(.42f,.16f,.66f),1.2f,1.1f,2.6f,-.06f);
        stars=Puffs("Stars",new Color(1.5f,1.1f,.35f),.7f,.26f,4.2f,.7f,"LibStar");
        dust=Puffs("Trail",new Color(.5f,.75f,.95f),.7f,.16f,.3f,-.02f,"LibStar");
        ring=Puffs("Thump",new Color(1.1f,.95f,.7f),.22f,1.5f,0,0,"LibRing");
        twinkle=Puffs("Twinkle",new Color(2.2f,1.9f,1.2f),.8f,5.5f,0,0,"LibStar");
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.20f,9,.30f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.4f,.35f),new Color(.35f,.9f,1));
        Tick(0);
    }

    void Lights()
    {
        alarmLight=Lamp("Alarm",LightType.Point,new(0,4.2f,4.2f),new Color(1,.16f,.42f),0,14);
        // 證件照相館，蓋在地板下面。
        var b=Group("Photo booth",Booth);
        Lamp("Flash",LightType.Point,new(-1.6f,3.4f,-3.4f),Color.white,6,12,b);
        Lamp("Fill",LightType.Point,new(2.2f,2.2f,-3.2f),new Color(.9f,.95f,1),2.2f,12,b);
        wide=Lamp("Group flash",LightType.Point,new(2.0f,3.2f,-3.6f),Color.white,5,12,b); wide.enabled=false;
        booth=new GameObject("Booth camera").AddComponent<Camera>();
        booth.transform.SetParent(b,false);
        booth.transform.localPosition=new(0,2.02f,-6);
        booth.orthographic=true; booth.orthographicSize=1.16f;
        booth.nearClipPlane=.1f; booth.farClipPlane=9;
        booth.clearFlags=CameraClearFlags.SolidColor; booth.backgroundColor=new(.70f,.86f,.95f);
        portrait=Keep(new RenderTexture(300,400,24,RenderTextureFormat.ARGB32));
        crowd=Keep(new RenderTexture(1024,400,24,RenderTextureFormat.ARGB32));
        booth.targetTexture=portrait;
        booth.enabled=false;
        // 手機（OpenGL ES 上確認過）：沒有這組設定的鏡頭會多複製一次深度，照片裡的人就不見了，護照只剩藍底
        if(Thumbs.On) { var d=booth.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.requiresDepthOption=d.requiresColorOption=UnityEngine.Rendering.Universal.CameraOverrideOption.Off; d.renderPostProcessing=false; }
        for(int i=0;i<4;i++)
        {
            pets[i]=Keep(new RenderTexture(220,220,24,RenderTextureFormat.ARGB32));
            var p=Copy("Pet"+i,transform); p.localScale=Vector3.one*2.6f;
            Snap(p.gameObject,pets[i],1.2f);
        }
        Hide("Pet0","Pet1","Pet2","Pet3");
        mistGlow=Glow(7,Color.black,soft);
        var quad=Square(1);
        for(int i=0;i<26;i++)
        {
            var home=new Vector3(UnityEngine.Random.Range(-9.5f,9.5f),UnityEngine.Random.Range(.1f,1.5f),UnityEngine.Random.Range(4.2f,11.5f));
            mist.Add((Card("Mist",quad,mistGlow).transform,home,UnityEngine.Random.Range(3.4f,6.4f),i*1.7f));
        }
    }

    /// 替紙偶拍證件照，護照上的照片就是實際的模型。停電時照相館還是亮的。
    internal Texture Shoot(GameObject sitter,float lift) { Snap(sitter,portrait,lift); return portrait; }
    internal Texture Crowd(GameObject group) { wide.enabled=true; Snap(group,crowd,0); wide.enabled=false; return crowd; }
    Light wide;
    internal Texture Pet(int i) => pets[i];
    void Snap(GameObject sitter,RenderTexture film,float lift)
    {
        sitter.transform.SetParent(transform,false);
        sitter.transform.localPosition=Booth+Vector3.up*lift;
        Air(new Color(.38f,.45f,.54f),new Color(.30f,.25f,.22f),Color.white,0,new Color(.34f,.31f,.27f),0);
        booth.targetTexture=film; booth.aspect=film.width/(float)film.height;
        booth.Render();
        sitter.SetActive(false);
        Destroy(sitter);
    }

    void Signs()
    {
        board=Text3(boardRoot=Group("Board",Vector3.zero),new(4.40f,3.22f,7.88f),new(4.9f,1.50f),Thumbs.Pick(2.5f,3.05f),new Color(1,.86f,.46f),Quaternion.identity,TextAlignmentOptions.Left);
        board.lineSpacing=9;
        Text3(boardRoot,new(4.40f,4.14f,7.86f),new(5,.3f),2.5f,new Color(.16f,.14f,.24f),Quaternion.identity).text="今日規定　TODAY";
        Find("Departures").SetParent(boardRoot,true); rods=Find("BoardRods"); rods.SetParent(boardRoot,true); balloons=Find("BoardBalloons"); balloons.SetParent(boardRoot,true);
        flags=Group("Flags",Vector3.zero);
        for(int i=0;i<8;i++)
        {
            float x=-9.4f+i*2.68f;
            var b=Copy("Banner",flags);
            b.localPosition=new(x,5.25f+.12f*Mathf.Sin(i*2),8.6f);
            b.localScale=Vector3.one*1.25f;
            Shadows(b,false);
            Card("Flag",Sheet(new(-.48f,-.68f,-.012f),new(.48f,-.68f,-.012f),new(.48f,-.04f,-.012f),new(-.48f,-.04f,-.012f)),Ink(1,Resources.Load<Texture2D>("LibNation"+i),Color.white),b);
        }
        var cal=Take("Calendar"); cal.localPosition=new(-.96f,1.36f,1.17f); cal.localRotation=Quaternion.Euler(0,6,0);
        var lean=Quaternion.Euler(12.6f,0,0);
        var today=DateTime.Today;
        Text3(cal,new(0,.60f,.022f),new(.5f,.14f),.86f,new Color(1,.95f,.86f),lean).text=$"{today:yyyy} 年 {today.Month} 月";
        Text3(cal,new(0,.40f,-.028f),new(.5f,.3f),2.8f,new Color(.82f,.18f,.16f),lean).text=today.Day.ToString();
        Text3(cal,new(0,.20f,-.072f),new(.5f,.12f),.82f,new Color(.35f,.36f,.48f),lean).text="今天";
        bubble=Copy("Bubble",transform);
        bubble.localPosition=new(-2.02f,3.10f,2.2f);
        bubble.localScale=Vector3.zero;
        Shadows(bubble,false);
        Hide("Banner","Bubble");
        speech=Text3(bubble,new(-.02f,.01f,-.03f),new(2.56f,.98f),2.15f,new Color(.15f,.20f,.34f),Quaternion.identity);
        speech.enableWordWrapping=true;
    }
    Transform boardRoot, flags, rods, balloons;
    internal TMP_Text Notice => board;

    void Scanner()
    {
        scanScreen=Group("X-ray",new(-2.31f,1.88f,.895f));
        var c=scanScreen.gameObject.AddComponent<BoxCollider>(); c.size=new(1.08f,.80f,.05f);
        caseGlow=Glow(0,Color.black,Resources.Load<Texture2D>("LibCard"));
        var shell=Card("Case",Square(1),caseGlow,scanScreen).transform; shell.localScale=new(.94f,.62f,1); shell.localPosition=new(0,-.03f,-.004f);
        var atlas=Resources.Load<Texture2D>("LibXray");
        for(int i=0;i<16;i++)
        {
            float u=(i%4)/4f, v=.75f-i/4*.25f;
            var m=Keep(new Mesh{name="Item",vertices=new Vector3[]{new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0)},uv=new Vector2[]{new(u,v),new(u+.25f,v),new(u+.25f,v+.25f),new(u,v+.25f)},colors=new[]{Color.white,Color.white,Color.white,Color.white},triangles=new[]{0,1,2,0,2,3}});
            m.RecalculateBounds();
            var g=Glow(0,Color.black,atlas);
            var t=Card("Item",m,g,scanScreen).transform;
            t.localScale=Vector3.one*.36f;
            items.Add(t); itemGlow.Add(g);
            t.gameObject.SetActive(false);
        }
        scanLine=Glow(9,new Color(.5f,2,1.1f));
        scanBar=Card("Beam",Sheet(new(-.03f,-.36f,0),new(-.03f,.36f,0),new(.03f,.36f,0),new(.03f,-.36f,0)),scanLine,scanScreen).transform;
        scanText=Text3(scanScreen,new(0,0,-.008f),new(1,.6f),1.5f,new Color(.35f,1,.62f),Quaternion.identity);
    }

    internal void Scan(IReadOnlyList<int> list)
    {
        scanAge=list==null?9:0;
        foreach(var t in items) t.gameObject.SetActive(false);
        if(list==null) return;
        for(int i=0;i<list.Count;i++)
        {
            var t=items[list[i]];
            t.gameObject.SetActive(true);
            t.localPosition=new((i-1)*.31f,-.03f+(i%2==0?.07f:-.10f),-.008f);
            t.localRotation=Quaternion.Euler(0,0,UnityEngine.Random.Range(-18f,18f));
        }
    }

    internal bool scanning; string standby="X 光機\n<size=60%>待機中</size>";
    string notice="", reason="", checks="";
    /// 規定整班都掛在看板上，下面一行是剛離開的旅客。
    internal void Post(string rule,string why,string look) { notice=rule; reason=why; checks=look; departed=""; Board(); }
    internal void Depart(string text) { departed=text; Board(); }
    void Board()
    {
        boardFlip=0;
        board.text=party>0?"<size=130%><color=#5CFFB0>全部準時起飛</color></size>\n<color=#9FD8FF>謝謝你，蓋章的小熊！</color>\n \n "
            :$"<size=130%><color=#FFD866>{notice}</color></size>\n<color=#9FD8FF>{reason}</color>\n<size=96%>{checks}</size>"+(Thumbs.On?"":$"\n<size=88%>{departed} </size>");
    }

    internal WallShadow cast;
    /// 手電筒照著的那一位，影子落在布幕上。
    internal void Cast(PaperTraveler guest) { cast??=new WallShadow(this); float top=-1e6f; foreach(var r in screenParts??=screen.GetComponentsInChildren<Renderer>(true)) top=Mathf.Max(top,r.bounds.max.y); cast.Tick(guest,torch.transform.localPosition,dark,top-.12f); }
    Renderer[] screenParts;
    internal void Celebrate() { party=.01f; Board(); }
    internal void Calm() { party=0; alarm=0; }

    internal void Tick(float dt)
    {
        age+=dt; scanAge+=dt;
        if(party>0)
        {
            party+=dt;
            if(UnityEngine.Random.value<dt*7) Burst(confetti,transform.TransformPoint(new Vector3(UnityEngine.Random.Range(-6f,6f),UnityEngine.Random.Range(4.5f,6),UnityEngine.Random.Range(2.5f,8))),26);
        }
        float f=party>0?Mathf.Max(0,fog*(1-party)):fog;
        boardFlip=Mathf.Min(1,boardFlip+dt*3.2f);
        board.transform.localScale=new(1,.15f+.85f*Mathf.Abs(Mathf.Cos(boardFlip*Mathf.PI*2)),1);
        mistGlow.SetColor("_Color",Color.Lerp(Color.black,new Color(.150f,.050f,.235f),f*(1-dark)));
        foreach(var m in mist)
        {
            m.t.localPosition=m.home+new Vector3(1.4f*Mathf.Sin(age*.21f+m.seed),.22f*Mathf.Sin(age*.5f+m.seed*2),0);
            m.t.localScale=Vector3.one*m.size*(1+.12f*Mathf.Sin(age*.7f+m.seed));
            m.t.gameObject.SetActive(f>.01f);
        }
        // X 光機：掃描線經過後才看得到物品。
        float p=Mathf.Clamp01(scanAge/.9f), flicker=.92f+.08f*Mathf.Sin(age*31);
        caseGlow.SetColor("_Color",new Color(.02f,.16f,.10f)*(scanning?flicker:0));
        scanBar.localPosition=new(scanning?Mathf.Lerp(-.48f,.48f,p<1?p:Mathf.PingPong(age*.5f,1)):0,0,-.012f);
        scanLine.SetColor("_Color",new Color(.4f,1.8f,1)*(scanning?p<1?1:.22f:0));
        for(int i=0;i<16;i++)
        {
            bool seen=scanning && (p>=1 || items[i].localPosition.x<scanBar.localPosition.x);
            itemGlow[i].SetColor("_Color",i is Atlas.Fog or Atlas.Taro?new Color(.95f,.30f,1.5f)*(seen?1:0):new Color(.16f,.85f,.48f)*(seen?flicker:0));
        }
        scanText.text=scanning?"":standby;
        alarmLight.intensity=alarm*(26+22*Mathf.Sin(age*9));
        Mood(dt,f);
        if((nextPuff-=dt)>0 || f<.05f) return;
        nextPuff=.5f;
        Burst(smoke,transform.TransformPoint(new Vector3(UnityEngine.Random.Range(-8f,8f),.2f,UnityEngine.Random.Range(5f,11))),1);
    }
}
}
