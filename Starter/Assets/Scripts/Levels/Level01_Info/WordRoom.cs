using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level01_Info
{
/// 資訊大樓的編輯室：機櫃前的一張大書桌，桌墊上鋪稿紙，後面是大樓的映像管螢幕。一格稿紙是一公尺，小熊像玩具一樣站在桌上。
internal sealed class WordRoom : PaintedStage
{
    static readonly string[] Changeable={"LibWordTile","LibWordBody","LibWordFog","LibKraft","LibPlain","LibPaper"};
    internal static readonly Color Cyan=new(.36f,1,.93f), Red=new(.95f,.26f,.20f), Plum=new(.72f,.30f,.62f), Gold=new(1,.76f,.24f), Blue=new(.30f,.62f,1);
    internal static Color Shine(Power p) => p switch{Power.Me=>Red,Power.Stop=>Plum,Power.Win=>Gold,_=>Blue};
    internal Camera view; internal BearRig bear; internal Transform friend;
    internal ParticleSystem dust, sparks, confetti, scraps;
    internal float kick, friendHop, friendTalk;
    readonly Transform[] faces=new Transform[4]; readonly Material[] faceSkins=new Material[4];
    readonly List<(Transform t,V at,float seed,int group,float size)> fog=new(); readonly Material[] fogMat=new Material[6]; readonly float[] fogLeft={1,1,1,1,1,1}; int cleared;
    readonly List<(Transform t,Material m)> links=new();
    Material arrow; Transform arrowAt; internal float arrowTime; int arrowWay;
    int face=-1, faceNext; float faceClock, age; Transform friendBase;
    // 鏡頭：看哪裡、多遠、俯角、偏角、視角
    internal V look, lookGoal; internal float far=14, farGoal=14, pitch=65, pitchGoal=65, turn, turnGoal, fov=32, fovGoal=32, follow=3;

    internal Material Guide(float mode,Color color,Texture mask=null)
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); if(mask) m.SetTexture("_BaseMap",mask); return m;
    }

    /// 會被規則改變的零件換成自己的材質，之後能單獨發亮、閃白、換色。
    internal List<Material> Dress(Transform t)
    {
        var mine=new Dictionary<string,Material>(); var list=new List<Material>();
        foreach(var r in t.GetComponentsInChildren<Renderer>(true))
        {
            var m=r.sharedMaterials; bool hit=false;
            for(int i=0;i<m.Length;i++) foreach(var n in Changeable)
            {
                if(m[i]!=Paint(n)) continue;
                if(!mine.TryGetValue(n,out var w)) { w=Keep(new Material(Resources.Load<Shader>("LibraryWord"))); w.SetTexture("_BaseMap",Paint(n).GetTexture("_BaseMap")); w.SetFloat("_Spec",n=="LibKraft"||n=="LibPaper"?.05f:n=="LibWordFog"?.10f:.30f); w.SetFloat("_Gloss",n=="LibWordFog"?10:36); w.SetFloat("_Print",n=="LibWordTile"?1:0); mine[n]=w; list.Add(w); }
                m[i]=w; hit=true; break;
            }
            if(hit) r.sharedMaterials=m;
        }
        return list;
    }

    ParticleSystem Solid(string name,Color color,float life,float size,float speed,float gravity,string mask="LibSoft")
    {
        var p=Puffs(name,color,life,size,speed,gravity,mask); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask)); return p;
    }

    internal void Build()
    {
        var things=Load("Words"); things.name="Things"; things.gameObject.SetActive(false);
        Load("WordRoom");
        void Look(string n,float spec,float gloss,float emit) { var m=Paint(n); m.SetFloat("_Spec",spec); m.SetFloat("_Gloss",gloss); m.SetFloat("_Emit",emit); }
        Look("LibWordPrint",.08f,18,.03f); Look("LibWordGlow",0,20,1.05f); Look("LibServer",.30f,40,.75f); Look("LibPlaster",.12f,20,0); Look("LibPlain",.16f,24,0); Look("LibPaint",.10f,20,0);
        for(int i=0;i<4;i++)
        {
            faces[i]=Find("Crt_Face"+i); var m=faceSkins[i]=Own(Paint("LibWordGlow")); m.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibWordPrint")); m.SetFloat("_Emit",1.0f); m.SetFloat("_Rim",0);
            foreach(var r in faces[i].GetComponentsInChildren<Renderer>()) { r.sharedMaterial=m; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        Face(0,true);
        var cast=Load("CampusCast"); friend=Take("Friend01"); cast.gameObject.SetActive(false); foreach(Transform c in friend) c.gameObject.SetActive(true);
        friend.localScale=V.one*.86f; friend.localPosition=new V(5.05f,.05f,-1.35f); friend.localRotation=Quaternion.Euler(0,24,0);
        bear=new GameObject("Bear").AddComponent<BearRig>(); bear.transform.SetParent(transform,false); bear.Build(this); bear.size=.60f;
        Fog();
        arrow=Guide(2,Cyan,Resources.Load<Texture2D>("LibWordArrow")); arrow.SetFloat("_ZTest",8); arrow.renderQueue=3100; arrowAt=Card("Arrow",Flat(1),arrow).transform; arrowAt.gameObject.SetActive(false);
        dust=Solid("Dust",new Color(1,.97f,.88f,.8f),.45f,.26f,1.1f,-.05f); sparks=Solid("Sparks",new Color(.40f,1,.94f,1),.60f,.15f,2.6f,.25f,"LibStar"); scraps=Solid("Scraps",new Color(1,.98f,.92f,1),.9f,.10f,2.6f,.9f,"LibCard");
        confetti=Solid("Confetti",Color.white,3.4f,.46f,7.5f,.42f,"LibStar"); var cm=confetti.main; var g=new Gradient{mode=GradientMode.Fixed};
        g.SetKeys(new[]{new GradientColorKey(new Color(1,.42f,.40f),.2f),new GradientColorKey(new Color(1,.80f,.24f),.4f),new GradientColorKey(new Color(.30f,.90f,.82f),.6f),new GradientColorKey(new Color(.34f,.68f,.96f),.8f),new GradientColorKey(new Color(.78f,.54f,.95f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
        cm.startColor=new ParticleSystem.MinMaxGradient(g){mode=ParticleSystemGradientMode.RandomColor};
        view=View("Editor view",32,120,"WordGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=1;      // OpenGL ES 的深度精度差，近裁面太近時格線與字會輸給底下的紙
        view.backgroundColor=new Color(.80f,.88f,.90f);
    }

    /// 稿紙：四周留白，中間是格子。
    internal Transform Sheet(int w,int h)
    {
        var page=Group("Page",V.zero); float mx=.55f, my=.50f;
        void Slab(string n,float y,float grow,float tilt,Color c) { var t=Card(n,Flat(1),Tinted("LibWordSheet",c),page).transform; t.localScale=new V(w+2*mx+grow,1,h+2*my+grow); t.localPosition=new V(.05f*tilt,y,-.03f*tilt); t.localRotation=Quaternion.Euler(0,tilt,0); t.GetComponent<Renderer>().receiveShadows=true; }
        Slab("Under",.050f,.04f,1.5f,new Color(.80f,.80f,.74f)); Slab("Margin",.056f,0,0,Color.white);
        var cells=Keep(new Mesh{name="Cells"}); var v=new V[w*h*4]; var uv=new Vector2[v.Length]; var nn=new V[v.Length]; var cc=new Color[v.Length]; var tri=new int[w*h*6];
        for(int i=0;i<w*h;i++)
        {
            float x=i%w-w*.5f, z=h*.5f-i/w; int k=i*4; v[k]=new V(x,0,z-1); v[k+1]=new V(x+1,0,z-1); v[k+2]=new V(x+1,0,z); v[k+3]=new V(x,0,z); uv[k]=new(0,0); uv[k+1]=new(1,0); uv[k+2]=new(1,1); uv[k+3]=new(0,1);
            for(int j=0;j<4;j++) { nn[k+j]=V.up; cc[k+j]=Color.white; } int q=i*6; tri[q]=k; tri[q+1]=k+2; tri[q+2]=k+1; tri[q+3]=k; tri[q+4]=k+3; tri[q+5]=k+2;
        }
        cells.vertices=v; cells.uv=uv; cells.normals=nn; cells.colors=cc; cells.triangles=tri; cells.RecalculateBounds();
        var grid=Card("Grid",cells,Paint("LibWordCell"),page); grid.transform.localPosition=V.up*.060f; grid.GetComponent<Renderer>().receiveShadows=true;
        return page;
    }
    Material Tinted(string name,Color c) { var m=Own(Paint(name)); m.SetColor("_Tint",c); return m; }
    internal static V At(int cell,int w,int h) => new(cell%w-(w-1)*.5f,.06f,(h-1)*.5f-cell/w);

    internal TMP_Text Text3(Transform parent,V p,float points,Color color)
    {
        var t=new GameObject("Print").AddComponent<TextMeshPro>(); t.transform.SetParent(parent,false); t.transform.localPosition=p; t.transform.localRotation=Quaternion.Euler(65,0,0);
        t.rectTransform.sizeDelta=new(2,1); t.font=CampusZoneRegistry.Instance.Font; t.fontSize=points; t.alignment=TextAlignmentOptions.Center; t.color=color; t.enableWordWrapping=false; return t;
    }

    /// 成立的句子底下墊一條發亮的底，三個字看起來連成一句。
    internal void Links(IReadOnlyList<Sentence> s,int w,int h,Transform page)
    {
        while(links.Count<s.Count) { var m=Guide(0,Cyan); m.SetFloat("_Fill",.42f); m.SetFloat("_Line",1); links.Add((Card("Link",Flat(1),m).transform,m)); }
        for(int i=0;i<links.Count;i++)
        {
            bool on=i<s.Count; links[i].t.gameObject.SetActive(on); if(!on) continue;
            links[i].t.SetParent(page,false); links[i].t.localPosition=(At(s[i].cell,w,h)+At(s[i].cell+(s[i].down?2*w:2),w,h))*.5f+V.up*.008f; links[i].t.localScale=s[i].down?new V(1.10f,1,3.10f):new V(3.10f,1,1.10f);
        }
    }
    internal void Unlink() { foreach(var (t,_) in links) { t.SetParent(transform,false); t.gameObject.SetActive(false); } }

    internal void Arrow(V at,int way) { arrowAt.localPosition=at; arrowWay=way; arrowTime=5; arrowAt.gameObject.SetActive(true); }

    // ---------------------------------------------------------------- 螢幕的表情與紫霧
    /// 0 中毒、1 睡著、2 醒了、3 開心。
    internal void Face(int k,bool now=false) { faceNext=k; if(now) { face=k; for(int i=0;i<4;i++) faces[i].gameObject.SetActive(i==k); } else faceClock=.55f; }
    void Fog()
    {
        var quad=Square(1); for(int i=0;i<6;i++) { fogMat[i]=Guide(4,new Color(.42f,.20f,.68f,.5f),soft); fogMat[i].renderQueue=2990; }
        V[] at={new(-6.8f,1.2f,5.4f),new(7.2f,1.0f,5.8f),new(-12,3,9),new(12,3,9),new(-9,7,11),new(9,7,11),new(-3.4f,6.5f,8.6f),new(3.6f,6.8f,8.6f),new(-15,8,11.5f),new(15,8,11.5f),new(0,8.8f,8.2f),new(0,2.4f,6.6f)};
        int[] group={0,1,2,3,2,3,4,4,1,0,5,5};
        for(int i=0;i<at.Length;i++) fog.Add((Card("Purple fog",quad,fogMat[group[i]]).transform,at[i],i*1.7f,group[i],i is 0 or 1 or 11?5.0f:9.5f));
    }
    internal void ClearFog(int pages) => cleared=Mathf.Clamp(pages,0,6);
    internal void SkipFog(int pages) { cleared=pages; for(int i=0;i<6;i++) fogLeft[i]=i<pages?0:1; }
    internal float FogLeft { get { float s=0; foreach(float f in fogLeft) s+=f; return s/6; } }

    void Weather()
    {
        float f=FogLeft;
        Air(Color.Lerp(new Color(.40f,.50f,.58f),new Color(.38f,.39f,.60f),f),Color.Lerp(new Color(.36f,.30f,.24f),new Color(.32f,.26f,.30f),f),Color.Lerp(new Color(.84f,.93f,.94f),new Color(.66f,.58f,.88f),f),.0008f+.0026f*f,Color.Lerp(new Color(1.34f,1.16f,.88f),new Color(1.16f,1.02f,.86f),f),.72f);
    }

    internal void Frame(V target,float distance,float down,float yaw,float angle,float speed) { lookGoal=target; farGoal=distance; pitchGoal=down; turnGoal=yaw; fovGoal=angle; follow=speed; }
    internal void Cut() { look=lookGoal; far=farGoal; pitch=pitchGoal; turn=turnGoal; fov=fovGoal; }

    internal void Tick(float dt)
    {
        age+=dt; float e=1-Mathf.Exp(-follow*dt);
        look=V.Lerp(look,lookGoal,e); far=Mathf.Lerp(far,farGoal,e); pitch=Mathf.Lerp(pitch,pitchGoal,e); turn=Mathf.Lerp(turn,turnGoal,e); fov=Mathf.Lerp(fov,fovGoal,e);
        kick=Mathf.MoveTowards(kick,0,dt*.9f);
        var q=Quaternion.Euler(pitch,turn,0); view.fieldOfView=fov; view.transform.localRotation=q; view.transform.localPosition=look-q*V.forward*far+V.up*(kick*.16f*Mathf.Sin(age*52));
        for(int i=0;i<6;i++) { if(i<cleared) fogLeft[i]=Mathf.MoveTowards(fogLeft[i],0,dt/1.6f); var c=fogMat[i].GetColor("_Color"); c.a=.80f*fogLeft[i]; fogMat[i].SetColor("_Color",c); }
        Weather();
        foreach(var (t,at,seed,group,size) in fog)
        {
            bool on=fogLeft[group]>.01f; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue; float gone=1-fogLeft[group];
            t.localPosition=at+new V(Mathf.Sin(age*.35f+seed)*.5f,Mathf.Sin(age*.5f+seed*2)*.18f+gone*3.4f,0); t.rotation=view.transform.rotation; t.localScale=V.one*size*(1+.08f*Mathf.Sin(age*.6f+seed)+gone*.7f);
        }
        // 換表情時雜訊閃幾下
        if(faceClock>0) { faceClock-=dt; int k=faceClock<=0?faceNext:Mathf.Sin(age*46)>0?faceNext:face; for(int i=0;i<4;i++) faces[i].gameObject.SetActive(i==k); if(faceClock<=0) face=faceNext; }
        float flicker=face==0?.90f+.12f*Mathf.PerlinNoise(age*7,0):1; faceSkins[Mathf.Max(0,face)].SetFloat("_Emit",flicker);
        // 「我」站在旁邊看，句子成立時跳一下，講話時身體會晃
        friendHop=Mathf.MoveTowards(friendHop,0,dt*1.6f); friendTalk=Mathf.MoveTowards(friendTalk,0,dt);
        float hop=Mathf.Abs(Mathf.Sin(friendHop*Mathf.PI*2)); friend.localPosition=new V(5.05f,.05f+.42f*hop,-1.35f); friend.localRotation=Quaternion.Euler(0,24+3*Mathf.Sin(age*1.3f),(friendTalk>0?5*Mathf.Sin(age*11):1.6f*Mathf.Sin(age*1.9f)));
        float breathe=1+.018f*Mathf.Sin(age*2.6f); friend.localScale=new V(.80f/breathe,.80f*breathe*(1+.10f*hop),.80f/breathe);
        foreach(var (t,m) in links) if(t.gameObject.activeSelf) m.SetFloat("_Fill",.40f+.10f*Mathf.Sin(age*2.6f));
        if(arrowTime>0) { arrowTime-=dt; float a=Mathf.Clamp01(arrowTime*2)*(.72f+.28f*Mathf.Sin(age*7)); arrow.SetColor("_Color",new Color(.36f,1,.93f,a)); arrowAt.localRotation=Quaternion.Euler(0,90*arrowWay,0); arrowAt.localScale=V.one*(.92f+.08f*Mathf.Sin(age*7)); if(arrowTime<=0) arrowAt.gameObject.SetActive(false); }
    }
}
}
