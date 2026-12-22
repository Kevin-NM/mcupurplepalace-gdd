using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level17_FinalBoss
{
internal enum Mood { Smug, Laugh, Angry, Shock, Dizzy, Strain, Sleepy, Proud, Cry, Scared }

/// 期中期末巨獸：考卷堆成的紙獅子。鬧鐘鈴是耳朵、紅筆是眉毛、鉛筆是牙齒，胸口兩扇考卷門後面藏著 23:59 的死線之心。
/// 沒有骨架動畫，全部是零件加彈簧，所以每一次挨打都會真的晃。
internal sealed class ExamBeast : MonoBehaviour
{
    internal const float Size=1.2f;
    internal static readonly V Home=new(0,0,18.6f);

    internal sealed class Paw
    {
        internal int side; internal Transform palm; internal readonly Transform[] a=new Transform[4], b=new Transform[4];
        internal V at, speed, goal; internal Q turn=Q.identity, turnGoal=Q.identity; internal float curl=20, curlGoal=20, stiff=90, spread=1;
        internal Transform item; Mesh mesh; internal Mesh Arm { get=>mesh; set=>mesh=value; } internal V[] v, n;
    }
    internal readonly Paw[] paws=new Paw[2];
    internal Transform torso, head, heart; Transform jaw, maw, tongue, nose, hammer, cap, hurt1, hurt2, body;
    readonly Transform[] eye=new Transform[2], pupil=new Transform[2], lid=new Transform[2], brow=new Transform[2], bell=new Transform[2], flap=new Transform[2];
    readonly List<Material> skins=new(); readonly Dictionary<string,Material> coat=new(), glare=new();
    readonly List<GameObject> marks=new(); int nextMark; Color markInk=new(.80f,.05f,.08f,.92f);
    GateStage stage; Material heartGlow; Light coreLight;

    // 姿勢目標，彈簧追著跑
    internal V place=Home; internal Mood mood=Mood.Smug; internal V look; internal bool flat, kneel, hidden, talking; internal float veil, rage, open, ghost;
    internal float lean, roll, yaw, bob, nod, tilt, face, grow=1;
    float ghostNow, grimace, leanNow, leanV, rollNow, rollV, yawNow, yawV, headX, headXV, headY, headYV, headZ, headZV, squash, squashV, veilNow, rageNow, openNow, breakNow, hit, moodAge, age, ring, dizzy, jawNow, jawV, capAge=-1, seedLook; V at, capV; Mood was;
    internal float breakUp, laughs; int wounds;
    // 招式的時間軸
    internal Move? move; float moveAge; int moveCount; internal Hazard[] press=new Hazard[2]; internal float swat=9, swatSide=1, throwAge=9, holdBall; internal int idle; float idleAge;

    Material Coat(string name,bool bright=false)
    {
        var book=bright?glare:coat; if(book.TryGetValue(name,out var m)) return m;
        m=stage.Mine(new Material(Resources.Load<Shader>("LibraryBeast"))); var from=stage.Paint(name);
        // 逐項複製。CopyPropertiesFromMaterial 會讓來源沒有的屬性從材質上消失，著色器就讀到未定義的值，霧裡偶爾會爆亮。
        m.SetTexture("_BaseMap",from.GetTexture("_BaseMap")); m.SetColor("_Tint",from.GetColor("_Tint")); foreach(var k in new[]{"_Emit","_Spec","_Gloss","_Metal","_Rim"}) m.SetFloat(k,from.GetFloat(k)); foreach(var k in new[]{"_Sway","_Flap","_Hit","_Rage","_Veil","_Seen","_Break","_Ghost"}) m.SetFloat(k,0); skins.Add(m);
        if(name=="LibBeastPaper") { m.SetFloat("_Flap",.30f); m.SetFloat("_Rim",.35f); }
        if(name=="LibBeastFace") { m.SetFloat("_Rim",.45f); m.SetFloat("_Spec",.05f); }
        if(bright) { m.SetFloat("_Seen",name=="LibPlain"?.96f:.90f); if(name!="LibGlow") m.SetFloat("_Emit",.10f); else m.SetFloat("_Emit",1.1f); }
        return book[name]=m;
    }

    internal void Build(GateStage s)
    {
        stage=s;
        s.Bring("Beast",(part,name)=>Coat(name,part.StartsWith("Beast_Eye")||part.StartsWith("Beast_Pupil")||part.StartsWith("Beast_Lid")));
        Transform P(string n,Transform p) => s.Take(n,p);
        torso=new GameObject("Torso").transform; torso.SetParent(transform,false);
        body=P("Beast_Body",torso); heart=P("Beast_Heart",torso); head=P("Beast_Head",torso);
        foreach(var r in heart.GetComponentsInChildren<Renderer>()) { var m=r.sharedMaterials; for(int i=0;i<m.Length;i++) { m[i]=s.Own(m[i]); skins.Add(m[i]); m[i].SetFloat("_Emit",i==0?.55f:.35f); } r.sharedMaterials=m; }
        jaw=P("Beast_Jaw",head); maw=P("Beast_Maw",head); tongue=P("Beast_Tongue",jaw); nose=P("Beast_Nose",head); hammer=P("Beast_Hammer",head); cap=P("Beast_Cap",head); hurt1=P("Beast_Hurt1",head); hurt2=P("Beast_Hurt2",head);
        for(int i=0;i<2;i++)
        {
            string n="LR"[i].ToString(); flap[i]=P("Beast_Flap"+n,torso); bell[i]=P("Beast_Bell"+n,head);
            eye[i]=P("Beast_Eye"+n,head); pupil[i]=P("Beast_Pupil"+n,head); lid[i]=P("Beast_Lid"+n,head); brow[i]=P("Beast_Brow"+n,head);
            var w=paws[i]=new Paw{side=i*2-1}; w.palm=s.Copy("Hand_Palm",s.transform); float mirror=w.side;
            Transform Joint(string part,Transform parent,V p) { var t=s.Copy(part,parent); t.localPosition=p; return t; }
            for(int k=0;k<4;k++) { w.a[k]=Joint("Hand_Fa",w.palm,k==3?new V(-1.0f*mirror,-.15f,-.10f):new V((k-1)*.70f,k==1?.86f:.72f,-.05f)); w.b[k]=Joint("Hand_Fb",w.a[k],V.up*.90f); }
            foreach(Transform c in w.palm) if(c.name.StartsWith("Hand_Palm")) c.localScale=V.Scale(c.localScale,new V(mirror,1,1));
            Bellows(w);
        }
        s.Hide("Hand_Palm","Hand_Fa","Hand_Fb");
        coreLight=s.Lamp("Heart light",LightType.Point,V.zero,new Color(1,.25f,.22f),0,9);
        transform.localPosition=at=place; Damage(0); transform.localScale=V.one*Size;
        foreach(var p in paws) { p.at=p.goal=At(p.side*5.6f,4.4f,-2.6f); }
        // 臉的顏料痕跡：小熊每打一下就留一個批改記號
        var sheet=s.Square(1); for(int i=0;i<14;i++) { var g=s.Card("Red mark",sheet,s.Show(7,new Color(.80f,.05f,.08f,.92f),"LibRedPen",-1),head); g.SetActive(false); marks.Add(g); }
    }

    // ---------------- 手風琴手臂 ----------------
    const int Rings=34, Sides=10;
    void Bellows(Paw w)
    {
        w.v=new V[Rings*(Sides+1)]; w.n=new V[w.v.Length]; var c=new Color[w.v.Length]; var uv=new Vector2[w.v.Length]; var t=new int[(Rings-1)*Sides*6];
        for(int r=0,k=0;r<Rings;r++) for(int q=0;q<=Sides;q++)
        {
            int m=r*(Sides+1)+q; bool high=(r&1)==0; c[m]=high?new Color(.96f,.92f,.90f,1):new Color(.40f,.24f,.62f,.55f); uv[m]=new(q/(float)Sides*2,r*.11f);
            if(r==Rings-1 || q==Sides) continue; t[k++]=m; t[k++]=m+Sides+1; t[k++]=m+1; t[k++]=m+1; t[k++]=m+Sides+1; t[k++]=m+Sides+2;
        }
        var mesh=new Mesh{name="Bellows"}; mesh.MarkDynamic(); mesh.vertices=w.v; mesh.colors=c; mesh.uv=uv; mesh.uv2=new Vector2[uv.Length]; mesh.triangles=t; mesh.bounds=new Bounds(new V(0,5,8),new V(60,40,60)); w.Arm=stage.Mine(mesh);
        var g=stage.Card("Arm",mesh,Coat("LibBeastFace"),stage.transform); var d=g.GetComponent<MeshRenderer>(); d.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided; d.receiveShadows=true; arms.Add(d);
    }
    void Stretch(Paw w)
    {
        V p0=stage.transform.InverseTransformPoint(torso.TransformPoint(new V(w.side*2.7f,6.1f,-.5f))), p3=w.at-w.turn*V.up*.78f*Size*grow, side=new(w.side,0,0);
        float len=(p3-p0).magnitude; V p1=p0+side*(1.2f*grow+len*.16f)+V.down*.3f*grow+V.back*len*.10f, p2=p3-w.turn*V.up*(1.0f*grow+len*.18f); V up=V.up;
        for(int r=0;r<Rings;r++)
        {
            float t=r/(Rings-1f), u=1-t; V c=u*u*u*p0+3*u*u*t*p1+3*u*t*t*p2+t*t*t*p3, d=(3*u*u*(p1-p0)+6*u*t*(p2-p1)+3*t*t*(p3-p2)).normalized, x=V.Cross(up,d); if(x.sqrMagnitude<.01f) x=V.right; x.Normalize(); V y=V.Cross(d,x); up=y;
            float rad=((r&1)==0?.74f:.50f)*(1-.16f*t)*Mathf.Lerp(1,.86f,Mathf.Clamp01((len/grow-9)/12))*grow;
            for(int q=0;q<=Sides;q++) { float a=q*Mathf.PI*2/Sides; int m=r*(Sides+1)+q; w.n[m]=x*Mathf.Cos(a)+y*Mathf.Sin(a); w.v[m]=c+w.n[m]*rad; }
        }
        w.Arm.vertices=w.v; w.Arm.normals=w.n;
    }

    // ---------------- 外面用得到的位置 ----------------
    /// 相對巨獸身體的點，換成關卡座標。
    internal V At(float x,float y,float z) => at+new V(x,y,z)*Size*grow;
    V Level(Transform t,V local) => stage.transform.InverseTransformPoint(t.TransformPoint(local));
    internal V FacePoint => Level(head,new V(0,2.0f,-2.9f));
    internal V HeartPoint => Level(heart,new V(0,0,-.5f));
    internal V HandPoint(int i) => paws[i].at;
    /// 第三階段封條貼的位置。
    internal V Seal(int i) => i switch
    {
        0=>Level(head,new V(-3.3f,3.0f,-2.4f)), 1=>Level(head,new V(3.3f,3.0f,-2.4f)), 2=>Level(paws[0].palm,new V(0,.1f,-.85f)), 3=>Level(paws[1].palm,new V(0,.1f,-.85f)),
        4=>Level(torso,new V(0,1.55f,-4.35f)), 5=>Level(head,new V(0,3.5f,-2.95f)), _=>Level(torso,new V(0,4.4f,-3.75f))
    };
    static V OnFace(float x,float y,float lift) { const float rx=3.05f, ry=2.15f, rz=2.30f, cy=9.35f, cz=-.9f; float Z=(y-cy)/rz, X=x/(rx*(1.10f-.10f*Z)), d=Mathf.Pow(Mathf.Max(0,1-X*X-Z*Z),.40f); return new V(x,y-7.25f,cz-ry*d-lift+.3f); }

    // ---------------- 反應 ----------------
    internal void Damage(int level)
    {
        wounds=level; hurt1.gameObject.SetActive(level>=1); hurt2.gameObject.SetActive(level>=2); if(level==0) { cap.gameObject.SetActive(true); capAge=-1; cap.localPosition=capSeat==V.zero?capSeat=cap.localPosition:capSeat; cap.localRotation=Q.identity; foreach(var m in marks) m.SetActive(false); }
        else if(capAge<0 && level>=1 && cap.gameObject.activeSelf) cap.gameObject.SetActive(false);
    }
    V capSeat;
    internal void LoseCap() { if(capAge<0 && cap.gameObject.activeSelf) { capAge=0; capV=new V(-3.5f,9,-3); } }
    internal void Struck(float power) { hit=Mathf.Max(hit,Mathf.Clamp(.18f+.5f*power,0,1)); grimace=Mathf.Max(grimace,power*.5f); headXV-=120*power; squashV-=2.4f*power; rollV+=Random.Range(-60f,60f)*power; leanV-=60*power; ring=Mathf.Max(ring,.5f*power); jawV+=5*power; }
    /// 在臉上（或心上）留下紅筆記號。
    internal void Ink(int tile,float x,float y,float size)
    {
        var g=marks[nextMark++%marks.Count]; g.SetActive(true); V p=OnFace(x,y,.10f), q=OnFace(x+.2f,y,.10f), r=OnFace(x,y+.2f,.10f); g.transform.localPosition=p; g.transform.localRotation=Q.LookRotation(V.Cross(q-p,r-p).normalized,V.up)*Q.Euler(0,0,Random.Range(-16f,16f)); g.transform.localScale=V.one*size;
        var m=g.GetComponent<Renderer>().sharedMaterial; m.SetVector("_BaseMap_ST",new Vector4(.25f,.25f,tile%4*.25f,1-(tile/4+1)*.25f));
    }
    internal void RingBells(float t) => ring=Mathf.Max(ring,t);
    internal void Perform(Move m,int count) { move=m; moveAge=0; moveCount=count; idleAge=0; }
    internal void Swat(float side) { swat=0; swatSide=side; }
    internal void Throw() { throwAge=0; }
    internal void Snap() { at=place; transform.localPosition=at; veilNow=veil; rageNow=rage; openNow=open; leanNow=lean; yawNow=yaw; foreach(var p in paws) { p.at=p.goal=At(p.side*5.9f,4.2f,-3.4f); p.speed=V.zero; } }
    internal void Calm() { move=null; press[0]=press[1]=null; flat=kneel=false; open=0; swat=throwAge=9; holdBall=0; lean=roll=yaw=nod=tilt=bob=0; breakUp=breakNow=0; hit=0; mood=Mood.Smug; hidden=false; veil=ghost=ghostNow=0; grow=1; }

    static void Spring(ref float x,ref float v,float goal,float k,float d,float dt) { v+=((goal-x)*k-v*d)*dt; x+=v*dt; }

    // ---------------- 每一格 ----------------
    internal void Tick(float dt,V hero)
    {
        age+=dt; moodAge+=dt; if(was!=mood) { was=mood; moodAge=0; }
        hit=Mathf.MoveTowards(hit,0,dt*4.5f); ring=Mathf.MoveTowards(ring,0,dt); swat+=dt; throwAge+=dt;
        veilNow=Mathf.MoveTowards(veilNow,veil,dt*1.1f); rageNow=Mathf.MoveTowards(rageNow,rage,dt*.8f); openNow=Mathf.MoveTowards(openNow,open,dt*3.2f); ghostNow=Mathf.MoveTowards(ghostNow,ghost,dt*(ghost>0?.9f:4)); breakNow=Mathf.MoveTowards(breakNow,breakUp,dt*.42f);
        Hands(dt,hero);
        for(int n=0;n<2;n++) Body(dt*.5f,hero);
        Face(dt,hero);
        foreach(var w in paws)
        {
            float k=w.stiff, d=2*Mathf.Sqrt(k)*.62f; for(int n=0;n<2;n++) { w.speed+=((w.goal-w.at)*k-w.speed*d)*dt*.5f; w.at+=w.speed*dt*.5f; }
            w.turn=Q.Slerp(w.turn,w.turnGoal,1-Mathf.Exp(-13*dt)); w.curl=Mathf.Lerp(w.curl,w.curlGoal,1-Mathf.Exp(-16*dt));
            w.palm.localPosition=w.at; w.palm.localRotation=w.turn; w.palm.localScale=V.one*Size*grow*1.08f;
            for(int i=0;i<4;i++) { float fan=i==3?62*w.side:(1-i)*13*w.spread, c=w.curl*(i==3?.8f:1)+3*Mathf.Sin(age*2.3f+i+w.side); w.a[i].localRotation=Q.Euler(0,0,fan)*Q.Euler(-c,0,0); w.b[i].localRotation=Q.Euler(-c*1.15f,0,0); }
            Stretch(w);
        }
        foreach(var m in skins) { m.SetFloat("_Hit",hit); m.SetFloat("_Rage",rageNow); m.SetFloat("_Veil",veilNow); m.SetFloat("_Break",breakNow); m.SetFloat("_Ghost",ghostNow); }
        coat["LibBeastPaper"].SetFloat("_Flap",.26f+.5f*rageNow+hit*.8f+.9f*Mathf.Clamp01(breakNow*3));
        markInk.a=.92f*(1-veilNow)*(1-ghostNow); foreach(var g in marks) if(g.activeSelf) g.GetComponent<Renderer>().sharedMaterial.SetColor("_Color",markInk);
        coreLight.transform.localPosition=HeartPoint+V.back*.8f; coreLight.intensity=openNow*(4+2*Mathf.Sin(age*9));
        if(capAge>=0) { capAge+=dt; capV.y-=16*dt; cap.localPosition+=capV*dt; cap.localRotation=Q.Euler(capAge*300,capAge*200,capAge*120); if(capAge>2) cap.gameObject.SetActive(false); }
    }

    void Body(float dt,V hero)
    {
        float breath=Mathf.Sin(age*(rageNow>.4f?3.4f:1.9f));
        at=V.Lerp(at,place,1-Mathf.Exp(-(kneel||flat?6:3.6f)*dt));
        Spring(ref leanNow,ref leanV,flat?-73:lean,flat?70:60,flat?11:9,dt); Spring(ref rollNow,ref rollV,roll+(flat?0:1.6f*Mathf.Sin(age*1.1f)),50,7,dt); Spring(ref yawNow,ref yawV,yaw,40,9,dt);
        Spring(ref squash,ref squashV,kneel?-.36f:0,110,10,dt); squash=Mathf.Clamp(squash,-.5f,.4f);
        float shiver=mood is Mood.Scared or Mood.Strain?.05f*Mathf.Sin(age*47):0;
        transform.localPosition=at+new V(shiver,bob+(flat?.35f:0),0);
        torso.localRotation=Q.Euler(leanNow,yawNow,rollNow); torso.localScale=new V(1-squash*.42f,1+squash+.012f*breath,1-squash*.42f)*grow;
        // 頭的重量比身體慢半拍
        float lookX=Mathf.Clamp((hero.x-at.x)*-1.6f,-20,20), pitch=(flat?52:-lean*.6f+nod)+2*breath, turn=flat?6*Mathf.Sin(age*1.7f):lookX+face;
        if(mood==Mood.Laugh) pitch+=10+5*Mathf.Sin(age*15); if(mood==Mood.Dizzy) { turn+=9*Mathf.Sin(age*2.6f); }
        Spring(ref headX,ref headXV,pitch,85,9,dt); Spring(ref headY,ref headYV,-turn,50,9,dt); Spring(ref headZ,ref headZV,tilt+(mood==Mood.Dizzy?8*Mathf.Sin(age*2.1f):mood==Mood.Smug?3.5f*Mathf.Sin(age*.7f):0),45,7,dt);
        head.localRotation=Q.Euler(headX,-headY,headZ); head.localScale=new V(1+squash*.2f,1-squash*.55f,1+squash*.2f);
        float shake=ring>0?Mathf.Sin(age*70)*Mathf.Min(1,ring*3):0;
        for(int i=0;i<2;i++) { int s=i*2-1; bell[i].localRotation=Q.Euler(0,0,shake*13+(wounds>=2&&i==1?-46:0)+hit*9*s); flap[i].localRotation=Q.Euler(0,s*(-118*Mathf.SmoothStep(0,1,openNow)+(openNow>.1f?5*Mathf.Sin(age*6+i):0)),0); }
        hammer.localRotation=Q.Euler(0,0,ring>0?34*Mathf.Sin(age*52):6*Mathf.Sin(age*2));
        if(heart.gameObject.activeSelf!=openNow>.03f) heart.gameObject.SetActive(openNow>.03f); float beat=Mathf.Pow(Mathf.Max(0,Mathf.Sin(age*(openNow>.5f?9:3))),6); { float s=.55f+.12f*beat+.87f*openNow; heart.localScale=new V(s,s/(1+squash),s); } heart.localPosition=heartSeat+new V(0,.10f*Mathf.Sin(age*5)*openNow,-1.5f*openNow);
    }
    V heartSeat; void Start0() { heartSeat=heart.localPosition; }
    internal void Seat() => Start0();

    void Face(float dt,V hero)
    {
        // (上眼皮開度、眼皮傾斜、眉毛高度、眉毛角度、嘴巴開度、瞳孔大小)
        (float lids,float slant,float up,float frown,float mouth,float iris)=mood switch
        {
            Mood.Smug=>(12f,7f,.05f,9f,.16f+.05f*Mathf.Sin(age*1.7f),1f), Mood.Laugh=>(-30f,-10f,.30f,-6f,.80f+.35f*Mathf.Abs(Mathf.Sin(age*9)),1f), Mood.Angry=>(26f,17f,-.16f,24f,.42f,.86f),
            Mood.Shock=>(75f,0f,.46f,-12f,1.05f,.52f), Mood.Dizzy=>(34f,-4f,.12f,-14f,.55f+.12f*Mathf.Sin(age*3),.9f), Mood.Strain=>(-44f,12f,-.12f,22f,.10f,1f),
            Mood.Sleepy=>(-18f,0f,.18f,-4f,.5f+.5f*Mathf.Sin(age*1.4f),1f), Mood.Proud=>(4f,-6f,.34f,-4f,.30f,1.05f), Mood.Cry=>(20f,-16f,.30f,-26f,.95f+.2f*Mathf.Sin(age*17),1.15f), _=>(66f,-8f,.42f,-24f,.32f+.08f*Mathf.Sin(age*30),.6f)
        };
        grimace-=dt; if(grimace>0) { lids=-46; mouth=1.15f; frown=18; }
        if(talking) mouth=Mathf.Max(mouth,.20f+.62f*Mathf.Abs(Mathf.Sin(age*11.3f)*Mathf.Sin(age*6.1f+1)));
        if(Mathf.Repeat(age,4.1f)<.11f && mood is Mood.Smug or Mood.Angry or Mood.Proud) lids=-50;
        jawV+=((mouth-jawNow)*260-jawV*21)*dt; jawNow=Mathf.Clamp(jawNow+jawV*dt,.04f,1.5f);
        maw.localScale=new V(1+.05f*jawNow,Mathf.Max(.04f,jawNow),1); jaw.localPosition=jawSeat+new V(0,-.95f*(jawNow-.1f),.10f*jawNow); jaw.localRotation=Q.Euler(-7*jawNow,0,2*Mathf.Sin(age*2)*jawNow);
        tongue.localRotation=Q.Euler(0,0,mood==Mood.Dizzy?14*Mathf.Sin(age*3):4*Mathf.Sin(age*5)); tongue.localScale=new V(1,1,mood is Mood.Dizzy or Mood.Laugh?1.5f:.8f+.3f*jawNow);
        nose.localScale=V.one*(1+.25f*hit+.03f*Mathf.Sin(age*3)); dizzy+=dt*340;
        V to=head.InverseTransformPoint(stage.transform.TransformPoint(look==V.zero?hero+V.up:look));
        for(int i=0;i<2;i++)
        {
            int s=i*2-1; float k=1-Mathf.Exp(-14*dt);
            lid[i].localRotation=Q.Slerp(lid[i].localRotation,Q.Euler(0,0,s*slant)*Q.Euler(lids,0,0),1-Mathf.Exp(-22*dt));
            brow[i].localRotation=Q.Slerp(brow[i].localRotation,Q.Euler(0,0,s*frown+(mood==Mood.Laugh?s*4*Mathf.Sin(age*18):0)),k); brow[i].localPosition=V.Lerp(brow[i].localPosition,browSeat[i]+new V(-s*.05f*Mathf.Max(0,frown*.1f),up,0),k);
            V d=(to-eye[i].localPosition).normalized; float gx=Mathf.Clamp(Mathf.Atan2(d.x,-d.z)*Mathf.Rad2Deg,-24,24), gy=Mathf.Clamp(Mathf.Asin(d.y)*Mathf.Rad2Deg,-24,20);
            if(mood==Mood.Dizzy) { gx=20*Mathf.Cos((dizzy+i*150)*Mathf.Deg2Rad); gy=20*Mathf.Sin((dizzy+i*150)*Mathf.Deg2Rad); }
            if(mood is Mood.Scared or Mood.Shock) { gx+=3*Mathf.Sin(age*41); gy+=3*Mathf.Cos(age*37); }
            pupil[i].localRotation=Q.Slerp(pupil[i].localRotation,Q.Euler(gy,-gx,0),1-Mathf.Exp(-18*dt)); pupil[i].localScale=V.Lerp(pupil[i].localScale,new V(iris,iris,1),k);
        }
    }
    V jawSeat; readonly V[] browSeat=new V[2];
    /// 零件都裝好之後記住原位。
    internal void Settle() { Seat(); jawSeat=jaw.localPosition; for(int i=0;i<2;i++) browSeat[i]=brow[i].localPosition; }

    // ---------------- 手 ----------------
    void Set(int i,V p,Q turn,float curl,float stiff=90) { var w=paws[i]; w.goal=p; w.turnGoal=turn; w.curlGoal=curl; w.stiff=stiff; }
    static float Ease(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));

    void Hands(float dt,V hero)
    {
        idleAge+=dt; lean=roll=nod=face=yaw=tilt=bob=0; if(move!=null) moveAge+=dt;
        if(flat) { for(int i=0;i<2;i++) { int s=i*2-1; Set(i,new V(at.x+s*6.0f,.75f,10.6f+.2f*Mathf.Sin(age*2+i)),Q.Euler(-84,s*-24,0),12,60); } return; }
        if(kneel) { for(int i=0;i<2;i++) { int s=i*2-1; Set(i,new V(at.x+s*(5.4f+.3f*Mathf.Sin(age*9+i)),1.5f+1.0f*Mathf.Abs(Mathf.Sin(age*9+i*1.6f)),10.8f),Q.Euler(-30,s*-20,s*20),30,80); } return; }
        if(move!=null) { Act(); return; }
        for(int i=0;i<2;i++)
        {
            int s=i*2-1; float w=Mathf.Sin(age*1.6f+i*2);
            Set(i,At(s*(5.9f+.25f*w),4.2f+.45f*w,-3.4f),Q.Euler(-6,s*-18,s*-8),24+6*w,46);
        }
        // 沒事就嘲諷：招手、搖手指、看錶、打哈欠
        if(idle==1) { Set(1,At(4.2f,7.2f,-5),Q.Euler(0,-20,0),46+42*Mathf.Sin(age*8)); tilt=6; }
        else if(idle==2) { float k=Mathf.Sin(age*7); Set(0,At(-4.3f,7.8f,-5),Q.Euler(0,16,k*16),78); paws[0].curlGoal=70; tilt=-5; }
        else if(idle==3) { Set(1,At(3.2f,6.2f,-5),Q.Euler(0,-60,60),60); nod=-14; }
        else if(idle==4) { Set(0,At(-2.2f,8.2f,-4.6f),Q.Euler(10,40,-10),8); Set(1,At(6.4f,10.6f,-1),Q.Euler(0,-20,-30),40); nod=14; }
        else if(idle==5) { for(int i=0;i<2;i++) { int s=i*2-1; Set(i,At(s*(1.55f+.1f*Mathf.Sin(age*30)),9.6f,-4.4f),Q.Euler(4,0,s*14),14); } }   // 摀臉
        else if(idle==6) { for(int i=0;i<2;i++) { int s=i*2-1; Set(i,At(s*(4.6f),8.8f+.7f*Mathf.Sin(age*10+i*3),-3.6f),Q.Euler(0,0,s*-24),6); } }     // 舉雙手慌張
        if(holdBall>0) { Set(1,At(4.4f,9.6f+.25f*Mathf.Sin(age*5),-4.6f),Q.Euler(-50,-14,0),34,110); face=8; }
        if(throwAge<.7f) { float t=throwAge; if(t<.30f) { Set(1,At(7.6f,11.4f,2.2f),Q.Euler(40,0,-20),34,150); lean=12*Ease(t/.3f); yaw=-14*Ease(t/.3f); } else { Set(1,At(2.2f,6.6f,-8.6f),Q.Euler(-70,0,10),6,420); lean=-15; yaw=12; } }
        if(swat<.62f)
        {
            int i=swatSide>0?1:0, s=i*2-1; if(swat<.24f) { Set(i,At(s*7.8f,9.2f,-1),Q.Euler(0,s*-50,s*-30),4,260); yaw=s*-12; } else { Set(i,At(s*-1.4f,7.8f,-7.2f),Q.Euler(0,s*50,s*40),4,520); yaw=s*16; lean=-6; }
        }
    }

    /// 每招都有看得懂的預備姿勢，時間軸和 Duel 的出手時間共用同一份表。
    void Act()
    {
        var m=move.Value; float w=Duel.Windup(m), t=moveAge, gap=m switch { Move.Slam=>.98f, Move.Twin=>1.12f, Move.Alarm=>1f, Move.Toss=>.30f, Move.Stamp=>1.42f, Move.Roll=>.95f, Move.Line=>1.45f, _=>1.15f };
        int beat=Mathf.Clamp(Mathf.FloorToInt((t-w)/gap),-1,moveCount-1); float since=beat<0?9:t-w-beat*gap, until=beat+1<moveCount?w+(beat+1)*gap-t:9;
        float last=w+(moveCount-1)*gap+(m==Move.Stamp?1.35f:.85f); if(t>last) { move=null; press[0]=press[1]=null; paws[0].spread=paws[1].spread=1; return; }
        switch(m)
        {
            case Move.Slam: case Move.Twin:
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1; bool mine=m==Move.Slam || (beat+1)%2==i, did=m==Move.Slam || beat>=0 && beat%2==i; V high=At(s*4.6f,12.4f,-2.4f), low=new V(at.x+s*(m==Move.Twin?6.4f:2.6f),1.0f,13.3f);
                    if(did && since<.42f) Set(i,low,Q.Euler(-60,0,0),88,900); else if(mine && until<.95f) Set(i,high+Random.insideUnitSphere*(until<.35f?.16f:0),Q.Euler(18,0,s*-6),88,150); else Set(i,At(s*5.8f,5.6f,-4),Q.Euler(0,0,0),70,90);
                }
                lean=since<.42f?-17:until<.95f?11*Ease((.95f-until)/.6f):0; nod=until<.95f?12:0; bob=until<.95f && since>.42f?.5f*Ease((.95f-until)/.6f):0; break;
            case Move.Toss:
                for(int i=0;i<2;i++) { int s=i*2-1; bool mine=beat>=0 && beat%2==i, next=(beat+1)%2==i; if(mine && since<.20f) Set(i,At(s*2.4f,7.4f,-7.6f),Q.Euler(-70,0,0),6,520); else if(beat<0) Set(i,At(s*(3.0f+.4f*Mathf.Sin(age*24+i)),4.0f+.4f*Mathf.Cos(age*24+i),-5.6f),Q.Euler(-10,s*-70,0),64,160); else Set(i,At(s*6.6f,10.2f,.5f),Q.Euler(30,0,s*-10),52,300); }
                lean=beat<0?6*Ease(t/w):since<.2f?-9:4; break;
            case Move.Stamp:
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1; var h=press[i];
                    if(h==null) { Set(i,At(s*6.2f,9.8f,-3),Q.Euler(0,0,s*-8),50,110); continue; }
                    float left=h.warn-h.age; float y=left>.20f?7.4f+.25f*Mathf.Sin(age*30)*(left<.6f?1:0):left>0?Mathf.Lerp(3.0f,7.4f,left/.20f):3.0f; Set(i,new V(h.x,y,h.z),Q.Euler(-90,0,0),40,left<.2f?1400:260);
                }
                lean=-8; break;
            case Move.Roll:
                for(int i=0;i<2;i++) { int s=i*2-1; if(since<.32f) Set(i,new V(at.x+s*2.6f,1.3f,11.6f),Q.Euler(-40,0,0),20,520); else Set(i,new V(at.x+s*3.2f,2.6f,16.0f),Q.Euler(10,0,0),40,170); }
                lean=since<.32f?-16:-4; nod=10; break;
            case Move.Line:
                { float sweep=beat<0?Ease(t/w)*2-1:until<gap*.6f?((beat&1)==0?1:-1)*(1-2*Ease(1-until/(gap*.6f))):(beat&1)==0?1:-1; Set(1,new V(sweep*8.5f,1.5f,12.6f),Q.Euler(-46,0,sweep*-20),58,260); Set(0,At(-5.4f,8.6f,-3),Q.Euler(0,14,0),74+0*t); lean=-9; yaw=sweep*8; } break;
            case Move.Rain:
                for(int i=0;i<2;i++) { int s=i*2-1; if(beat<0) Set(i,new V(at.x+s*3.4f,2.2f+1.4f*Ease(t/w),13.6f),Q.Euler(-70,0,0),46,120); else Set(i,At(s*(6.0f+.6f*Mathf.Sin(age*13+i)),12.6f+.7f*Mathf.Sin(age*11+i*2),-2.6f),Q.Euler(0,0,s*-22),2,240); }
                lean=beat<0?-12*Ease(t/w):12; nod=beat<0?0:-18; break;
            case Move.Alarm:
                for(int i=0;i<2;i++) { int s=i*2-1; Set(i,At(s*(3.9f+.15f*Mathf.Sin(age*40)),9.0f,-1.6f),Q.Euler(0,s*-74,s*18),16,200); }
                if(until<.34f || since<.42f) ring=.12f; bob=.25f*Mathf.Abs(Mathf.Sin(age*20))*(ring>0?1:0); tilt=5*Mathf.Sin(age*25)*(ring>0?1:0); break;
        }
    }
    internal void Arms(bool on) { foreach(var r in arms) r.enabled=on; }
    readonly List<Renderer> arms=new();
    internal bool Busy => move!=null;
}
}
