using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 紙雕航廈：櫃檯、窗外停機坪、航班看板、X 光機與光影。
internal sealed class CustomsStage : PaintedStage
{
    internal static readonly Vector3 Booth=new(0,-30,0), Counter=new(.12f,0,2.38f);
    internal readonly Vector3[] flight={new(.12f,1.9f,2.38f),new(.9f,2.6f,1.2f),new(-1.7f,3.2f,2.4f),new(-1.2f,3.9f,5.5f),new(1.4f,3.7f,9),new(.4f,4.0f,14),new(3,7.5f,30)};
    internal Camera view;
    internal ParticleSystem smoke, stars, dust, confetti, twinkle, ring;
    internal float fog=1, party, alarm;
    internal Transform bubble, scanScreen;
    internal TMP_Text speech;
    internal Material bubbleGlow;
    readonly List<(string,int,string)> flights=new();
    readonly List<(Transform t,Vector3 home,float size,float seed)> mist=new();
    readonly List<Transform> items=new();
    readonly List<Material> itemGlow=new();
    Material sky, mistGlow, scanLine, caseGlow;
    Transform scanBar, bannerRoot;
    TMP_Text board, scanText;
    Light key, alarmLight;
    Camera booth;
    RenderTexture portrait;
    float age, boardFlip=1, scanAge=9, nextPuff;
    bool rain;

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

    internal void Build(bool wet)
    {
        rain=wet;
        Load("Customs");
        var cast=Load("Travelers");
        foreach(Transform t in cast) t.gameObject.SetActive(false);
        foreach(var n in new[]{"Outside","Roof","Shell","Departures"}) Shadows(Find(n),false);
        view=View("Customs camera",50,90,"CustomsGrade");
        Lights();
        Signs();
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
        sky=Glow(8,Color.white,Resources.Load<Texture2D>("LibPaperSky"));
        Card("Sky",Sheet(new(-62,-6,46),new(62,-6,46),new(62,40,46),new(-62,40,46)),sky);
        // 主光從左前方打在旅客與櫃檯，紙層的影子全靠它。
        key=Lamp("Key",LightType.Spot,new(-4.6f,6.9f,-4.4f),new(1,.92f,.80f),150,28);
        key.transform.localRotation=Quaternion.LookRotation(new Vector3(.1f,1.35f,1.5f)-key.transform.localPosition);
        key.spotAngle=62; key.innerSpotAngle=44;
        Sharp(key);
        Lamp("Window",LightType.Point,new(0,5.2f,10.2f),new Color(.62f,.85f,1),15,16);
        Lamp("Hall left",LightType.Point,new(-6.6f,5.0f,6.2f),new Color(1,.88f,.70f),9,13);
        Lamp("Hall right",LightType.Point,new(6.6f,5.0f,6.2f),new Color(1,.88f,.70f),9,13);
        Lamp("Desk",LightType.Point,new(1.6f,3.6f,-1.3f),new Color(1,.84f,.62f),1.6f,6);
        alarmLight=Lamp("Alarm",LightType.Point,new(0,4.2f,4.2f),new Color(1,.16f,.42f),0,14);
        // 證件照相館，蓋在地板下面。
        var b=Group("Photo booth",Booth);
        Lamp("Flash",LightType.Point,new(-1.6f,3.4f,-3.4f),Color.white,6,12,b);
        Lamp("Fill",LightType.Point,new(2.2f,2.2f,-3.2f),new Color(.9f,.95f,1),2.2f,12,b);
        booth=new GameObject("Booth camera").AddComponent<Camera>();
        booth.transform.SetParent(b,false);
        booth.transform.localPosition=new(0,2.02f,-6);
        booth.orthographic=true; booth.orthographicSize=1.16f;
        booth.nearClipPlane=.1f; booth.farClipPlane=9;
        booth.clearFlags=CameraClearFlags.SolidColor; booth.backgroundColor=new(.70f,.86f,.95f);
        portrait=Keep(new RenderTexture(300,400,24,RenderTextureFormat.ARGB32));
        booth.targetTexture=portrait;
        booth.enabled=false;
        mistGlow=Glow(7,Color.black,soft);
        var quad=Square(1);
        for(int i=0;i<26;i++)
        {
            var home=new Vector3(UnityEngine.Random.Range(-9.5f,9.5f),UnityEngine.Random.Range(.1f,1.5f),UnityEngine.Random.Range(4.2f,11.5f));
            mist.Add((Card("Mist",quad,mistGlow).transform,home,UnityEngine.Random.Range(3.4f,6.4f),i*1.7f));
        }
    }

    /// 替紙偶拍證件照，護照上的照片就是實際的模型。
    internal Texture Shoot(GameObject sitter,float lift)
    {
        sitter.transform.SetParent(transform,false);
        sitter.transform.localPosition=Booth+Vector3.up*lift;
        booth.Render();
        sitter.SetActive(false);
        Destroy(sitter);
        return portrait;
    }

    void Signs()
    {
        board=Text3(transform,new(4.40f,3.22f,7.88f),new(4.9f,1.50f),2.5f,new Color(1,.86f,.46f),Quaternion.identity,TextAlignmentOptions.Left);
        board.lineSpacing=13;
        Text3(transform,new(4.40f,4.14f,7.86f),new(5,.3f),2.5f,new Color(.16f,.14f,.24f),Quaternion.identity).text="出境航班　DEPARTURES";
        for(int i=0;i<8;i++)
        {
            float x=-9.4f+i*2.68f;
            var b=Copy("Banner",transform);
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
        Board();
    }

    void Scanner()
    {
        scanScreen=Group("X-ray",new(-2.31f,1.88f,.895f));
        var c=scanScreen.gameObject.AddComponent<BoxCollider>(); c.size=new(1.08f,.80f,.05f);
        caseGlow=Glow(0,Color.black,Resources.Load<Texture2D>("LibCard"));
        var shell=Card("Case",Square(1),caseGlow,scanScreen).transform; shell.localScale=new(.94f,.62f,1); shell.localPosition=new(0,-.03f,-.004f);
        var atlas=Resources.Load<Texture2D>("LibXray");
        for(int i=0;i<8;i++)
        {
            float u=(i%4)/4f, v=i<4?.5f:0;
            var m=Keep(new Mesh{name="Item",vertices=new Vector3[]{new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0)},uv=new Vector2[]{new(u,v),new(u+.25f,v),new(u+.25f,v+.5f),new(u,v+.5f)},colors=new[]{Color.white,Color.white,Color.white,Color.white},triangles=new[]{0,1,2,0,2,3}});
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

    internal void Scan(List<int> list)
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

    internal bool scanning;
    internal void Depart(string flightName,int nation,string status) { flights.Insert(0,(flightName,nation,status)); if(flights.Count>4) flights.RemoveAt(4); Board(); }
    internal void ClearBoard() { flights.Clear(); Board(); }

    void Board()
    {
        boardFlip=0;
        if(party>0)
        {
            board.text="";
            for(int i=0;i<8;i+=2) board.text+=$"{TravelCase.nations[i].name}<pos=34%>{TravelCase.nations[i].code}<pos=62%><color=#5CFFB0>起飛</color>\n";
            return;
        }
        if(flights.Count==0) { board.text=rain?"桃園有雨，航班微延誤\n<color=#9FD8FF>旅客會多等你 5 秒</color>\n \n ":"櫃檯即將開放\n<color=#9FD8FF>請準備護照與登機證</color>\n \n "; return; }
        board.text="";
        for(int i=0;i<4;i++)
        {
            if(i>=flights.Count) { board.text+=" \n"; continue; }
            var (f,n,s)=flights[i];
            board.text+=$"{f}<pos=34%>{(n<0?"紫霧島":TravelCase.nations[n].name)}<pos=62%>{s}\n";
        }
    }

    internal void Celebrate() { party=.01f; Board(); }
    internal void Calm() { party=0; alarm=0; ClearBoard(); }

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
        sky.SetColor("_Color",Color.Lerp(new Color(1,1,1),new Color(.72f,.46f,.86f),f));
        mistGlow.SetColor("_Color",Color.Lerp(Color.black,new Color(.150f,.050f,.235f),f));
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
        for(int i=0;i<8;i++)
        {
            bool seen=scanning && (p>=1 || items[i].localPosition.x<scanBar.localPosition.x);
            itemGlow[i].SetColor("_Color",i==7?new Color(.95f,.30f,1.5f)*(seen?1+.25f*Mathf.Sin(age*8):0):new Color(.16f,.85f,.48f)*(seen?flicker:0));
            if(i==7) items[i].localScale=Vector3.one*(.42f+.03f*Mathf.Sin(age*8));
        }
        scanText.text=scanning?"":"X 光機\n<size=60%>待機中</size>";
        alarmLight.intensity=alarm*(26+22*Mathf.Sin(age*9));
        Air(Color.Lerp(new Color(.38f,.45f,.54f),new Color(.27f,.23f,.43f),f),Color.Lerp(new Color(.30f,.25f,.22f),new Color(.20f,.13f,.28f),f),
            Color.Lerp(new Color(.60f,.80f,.94f),new Color(.28f,.15f,.44f),f),.006f+.007f*f,Color.Lerp(new Color(.34f,.31f,.27f),new Color(.17f,.13f,.21f),f),0);
        if((nextPuff-=dt)>0 || f<.05f) return;
        nextPuff=.5f;
        Burst(smoke,transform.TransformPoint(new Vector3(UnityEngine.Random.Range(-8f,8f),.2f,UnityEngine.Random.Range(5f,11))),1);
    }
}
}
