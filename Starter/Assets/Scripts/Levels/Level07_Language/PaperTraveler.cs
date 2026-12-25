using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MingChuan.Level07_Language
{
/// 紙偶旅客。多層紙片組成，核准後摺成紙飛機，被拆穿就露出紫霧。
internal sealed class PaperTraveler : MonoBehaviour
{
    internal enum Act { Walk, Stand, Fold, Fly, Torn, Laugh, Gone }
    static readonly string[] heads={"Cat","Rabbit","Frog","Duck","Pig","Dog","Elephant","Koala"};
    static readonly string[] extras={null,"Glasses","Straw","Beret","Bow","Phones","Scarf","Cap"};
    static readonly float[] eyeLine={.02f,0,.36f,.08f,.05f,.04f,.10f,.04f}, hatLine={.42f,.40f,.50f,.46f,.42f,.40f,.44f,.42f};
    static readonly Color[,] furs={
        {new(1,.64f,.32f),new(.60f,.65f,.76f),new(1,.94f,.84f)}, {new(1,.88f,.90f),new(.72f,.50f,.36f),new(.62f,.80f,.96f)},
        {new(.48f,.80f,.36f),new(.28f,.74f,.70f),new(.98f,.82f,.34f)}, {new(1,.86f,.34f),new(.98f,.97f,.92f),new(.52f,.86f,.72f)},
        {new(1,.70f,.73f),new(.52f,.46f,.58f),new(1,.80f,.60f)}, {new(.95f,.62f,.32f),new(.38f,.36f,.46f),new(.98f,.90f,.75f)},
        {new(.58f,.72f,.90f),new(.98f,.72f,.82f),new(.74f,.74f,.78f)}, {new(.68f,.73f,.82f),new(.77f,.60f,.47f),new(.80f,.72f,.94f)}};
    static readonly Color[] coats={new(.90f,.32f,.28f),new(.20f,.48f,.80f),new(.98f,.74f,.26f),new(.28f,.66f,.52f),new(.56f,.42f,.78f),new(.95f,.52f,.62f),new(.24f,.32f,.52f),new(.98f,.58f,.28f)};

    internal Act act;
    internal bool talking, ready;
    internal Vector3 goal;
    internal Transform flip, head, eyes, happy, sweat, plane, fog, fogGrin, fogEyes, fogDizzy, body, pet;
    readonly List<Transform> spook=new();
    /// 投在布幕上的樣子：平常是自己，被紫霧附身就是紫霧。
    internal IEnumerable<Transform> Outline { get { if(spook.Count==0) yield return flip; else foreach(var t in spook) if(t) yield return t; } }
    internal bool Haunted => spook.Count>0;
    readonly Transform[] arms=new Transform[2];
    CustomsStage stage;
    Color coat;
    float age, clock, blink=2, hop, shock, seed;
    Vector3 from;
    internal Color Coat => coat;

    /// solid：可以被印章蓋到。
    internal void Build(CustomsStage owner,Look look,bool solid)
    {
        stage=owner; seed=Random.value*9;
        if(solid) { var c=gameObject.AddComponent<BoxCollider>(); c.center=new(0,2.0f,0); c.size=new(1.35f,2.2f,.3f); }
        coat=coats[look.coat];
        flip=stage.Group("Doll",Vector3.zero,transform);
        Transform Part(string name,Vector3 p,Transform parent) { var t=stage.Copy(name,parent); t.localPosition=p; return t; }
        body=Part("Body"+"ABC"[look.body],Vector3.zero,flip);
        body.localScale=new(.9f,1,1);
        for(int i=0;i<2;i++) arms[i]=Part("PaperArm",new((i*2-1)*.53f,1.42f,-.12f),flip);
        head=stage.Group("Head",new(0,2.06f,-.12f),flip);
        string s=heads[look.species];
        float eye=eyeLine[look.species];
        Part(s+"Head",Vector3.zero,head);
        eyes=Part(s+"Eyes",Vector3.up*eye,head);
        happy=Part("HappyEyes",new(0,eye,look.species==2?-.03f:0),head);
        if(look.species==2) happy.localScale=new(1.38f,1,1);
        happy.gameObject.SetActive(false);
        sweat=Part("Sweat",new(.52f,.40f,-.04f),head);
        sweat.gameObject.SetActive(false);
        if(look.extra==6) Part("Scarf",new(0,1.60f,-.16f),flip);
        else if(look.extra>0)
        {
            var e=Part(extras[look.extra],new(0,look.extra==1?eye:look.extra==5?.02f:hatLine[look.species],-.03f),head);
            if(look.species==2) e.localScale=new(look.extra==1?1.4f:1.12f,1,1);
        }
        var m=stage.Skin(transform,"LibFur");
        m.SetColor("_Tint",furs[look.species,look.fur]);
        m=stage.Skin(transform,"LibCoat");
        m.SetColor("_Tint",coat);
        m.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibCoat"+look.pattern));
    }

    internal void Seat(Vector3 p) { transform.localPosition=goal=p; act=Act.Stand; }
    internal void Go(Vector3 p) { goal=p; ready=false; if(act==Act.Stand || act==Act.Walk) act=Act.Walk; }
    internal void Cheer(bool on) { happy.gameObject.SetActive(on); eyes.gameObject.SetActive(!on); if(on) hop=1; }
    internal void Upset() { shock=1; sweat.gameObject.SetActive(true); }

    internal void Fold()
    {
        act=Act.Fold; clock=0;
        plane=stage.Copy("PaperPlane",transform);
        plane.localPosition=new(0,1.7f,0);
        plane.localScale=Vector3.one*.001f;
        stage.Skin(plane,"LibCoat").SetColor("_Tint",Color.Lerp(coat,Color.white,.15f));
    }

    internal void Unmask(bool laugh)
    {
        act=laugh?Act.Laugh:Act.Torn; clock=0;
        fog=stage.Group("Fog",new(0,.55f,.05f),transform);
        stage.Copy("FogBody",fog);
        fogEyes=stage.Copy("FogEyes",fog); fogGrin=stage.Copy("FogGrin",fog); fogDizzy=stage.Copy("FogDizzy",fog);
        fogEyes.gameObject.SetActive(laugh); fogGrin.gameObject.SetActive(laugh); fogDizzy.gameObject.SetActive(!laugh);
        foreach(var t in spook) if(t) t.gameObject.SetActive(false);
        PaintedStage.Burst(stage.smoke,transform.position+Vector3.up*1.6f,26);
    }

    /// 牆上的影子換成紫霧的形狀，本人看不出來。
    internal void Haunt()
    {
        PaintedStage.Shadows(flip,false);
        Transform Ghost(string part,Vector3 p,float size,float turn)
        {
            var t=stage.Copy(part,flip); t.localPosition=p; t.localScale=Vector3.one*size; t.localRotation=Quaternion.Euler(0,0,turn);
            foreach(var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
            spook.Add(t); return t;
        }
        // 圓滾滾的一團，頭上兩隻彎彎的角。
        Ghost("FogBody",new(0,.42f,0),1.02f,0); Ghost("FogTail",new(.16f,2.12f,0),.92f,8);
        var horn=Ghost("FogTail",new(-.16f,2.12f,0),.92f,-8); horn.localScale=new(-.92f,.92f,.92f);
    }

    /// 寵物站在櫃檯邊上，偶爾跳一下。
    internal void Bring(int kind)
    {
        pet=stage.Copy("Pet"+kind,stage.transform); pet.gameObject.name="Pet";
        pet.localScale=Vector3.one*.001f;
        var c=pet.gameObject.AddComponent<BoxCollider>(); c.center=new(0,.32f,0); c.size=new(.85f,.7f,.2f);
    }
    internal void Drop() { if(pet) Destroy(pet.gameObject); pet=null; }
    float petAge;
    void Pet(float dt)
    {
        if(!pet) return;
        petAge+=dt;
        float grow=Mathf.Clamp01(petAge*3), jump=Mathf.Abs(Mathf.Sin(petAge*2.6f))*(Mathf.Repeat(petAge,4)<1.2f?.14f:.03f);
        pet.localScale=Vector3.one*(.95f*grow*(1+.25f*Mathf.Sin(grow*Mathf.PI)));
        pet.localPosition=new(1.02f,1.45f+jump,1.72f);
        pet.localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(petAge*2.6f));
    }
    void OnDestroy() => Drop();

    internal void Tick(float dt)
    {
        if(act==Act.Gone) return;
        Pet(dt);
        age+=dt; clock+=dt;
        hop=Mathf.MoveTowards(hop,0,dt*1.6f);
        shock=Mathf.MoveTowards(shock,0,dt*1.1f);
        if(shock<=0 && sweat.gameObject.activeSelf && act==Act.Stand) sweat.gameObject.SetActive(false);
        var p=transform.localPosition;
        switch(act)
        {
            case Act.Walk:
            {
                var d=goal-p;
                float step=dt*3.6f;
                if(d.magnitude<=step) { p=goal; act=Act.Stand; ready=true; hop=.5f; } else p+=d.normalized*step;
                float w=age*11;
                p.y=goal.y+.16f*Mathf.Abs(Mathf.Sin(w));
                flip.localRotation=Quaternion.Slerp(flip.localRotation,Quaternion.Euler(0,Mathf.Clamp(d.x,-1,1)*-34,7*Mathf.Sin(w)),1-Mathf.Exp(-12*dt));
                if(act==Act.Stand) p.y=goal.y;
                transform.localPosition=p;
                break;
            }
            case Act.Stand:
                flip.localRotation=Quaternion.Slerp(flip.localRotation,Quaternion.Euler(0,shock>0?26*Mathf.Sin(age*34)*shock:0,1.5f*Mathf.Sin(age*1.9f+seed)),1-Mathf.Exp(-12*dt));
                flip.localPosition=new(0,.34f*Mathf.Abs(Mathf.Sin(hop*Mathf.PI*2)),0);
                break;
            case Act.Fold:
            {
                // 先橫摺成一條，再翻成紙飛機。
                float a=Mathf.Clamp01(clock/.30f), b=Mathf.Clamp01((clock-.24f)/.24f);
                flip.localScale=new(1+.25f*a,1-.97f*a*a,1);
                flip.localPosition=Vector3.up*1.6f*a;
                flip.localRotation=Quaternion.Euler(0,540*b,0);
                if(b>0) { plane.localScale=Vector3.one*(1.15f*b); flip.localScale*=1-b; }
                plane.localRotation=Quaternion.Euler(-26*b,720*(1-b)+180,0);
                if(clock>.62f) { act=Act.Fly; clock=0; from=plane.position; flip.gameObject.SetActive(false); PaintedStage.Burst(stage.stars,from,10); }
                break;
            }
            case Act.Fly:
            {
                // 先朝櫃檯俯衝，繞一圈再從窗外飛走。
                float t=clock/2.3f;
                Vector3 At(float u) => stage.transform.TransformPoint(CustomsStage.Path(stage.flight,Mathf.Clamp01(u)));
                var now=At(t);
                plane.position=now;
                var ahead=At(t+.02f)-now;
                if(ahead.sqrMagnitude>1e-6f) plane.rotation=Quaternion.LookRotation(ahead)*Quaternion.Euler(0,0,360*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.30f)*2.8f)));
                if(Random.value<.5f) PaintedStage.Burst(stage.dust,now,1);
                if(t>=1) act=Act.Gone;
                break;
            }
            case Act.Torn:
            {
                head.localPosition+=new Vector3(-2.6f,3.4f-9*clock,-1.2f)*dt;
                head.Rotate(0,0,310*dt);
                body.localPosition+=new Vector3(1.9f,2.0f-9*clock,-.6f)*dt;
                body.Rotate(0,0,-240*dt);
                foreach(var a in arms) { a.localPosition+=new Vector3(a.localPosition.x*4,1.8f-9*clock,0)*dt; a.Rotate(0,0,500*dt); }
                float t=Mathf.Clamp01((clock-.45f)/1.0f);
                fog.localScale=Vector3.one*(1+.25f*Mathf.Sin(Mathf.Min(1,clock*5)*Mathf.PI))*Mathf.Lerp(.95f,.10f,t);
                fog.localPosition=Vector3.Lerp(new(0,.55f,.05f),new(3.6f,9.5f,24),t)+Vector3.up*3.2f*Mathf.Sin(t*Mathf.PI);
                fog.localRotation=Quaternion.Euler(0,0,-1500*t);
                if(t>=1) { act=Act.Gone; PaintedStage.Burst(stage.twinkle,fog.position,1); }
                break;
            }
            case Act.Laugh:
            {
                flip.localScale=Vector3.one*Mathf.Max(0,1-clock*4);
                float run=Mathf.Max(0,clock-1.0f);
                fog.localScale=Vector3.one*(1+.06f*Mathf.Sin(age*24));
                fog.localPosition=new(-run*run*7,.55f+.25f*Mathf.Abs(Mathf.Sin(age*12)),.05f);
                fog.localRotation=Quaternion.Euler(0,0,6*Mathf.Sin(age*20));
                if(clock>2.2f) act=Act.Gone;
                break;
            }
        }
        if(act==Act.Gone) { gameObject.SetActive(false); return; }
        if(act is Act.Torn or Act.Laugh) return;
        blink-=dt;
        if(blink<-.12f) blink=Random.Range(1.6f,4.2f);
        eyes.localScale=new(1,blink<0?.12f:1,1);
        float chat=talking?Mathf.Abs(Mathf.Sin(age*13)):0;
        head.localPosition=new(0,2.06f+.05f*chat+.015f*Mathf.Sin(age*2.1f+seed),-.12f);
        head.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(age*(talking?8:1.6f)+seed)*(talking?1:.6f));
        float cheer=happy.gameObject.activeSelf?1:0;
        for(int i=0;i<2;i++)
        {
            float q=i*2-1, wave=act==Act.Walk?26*Mathf.Sin(age*11+i*Mathf.PI):talking&&i==1?46+24*Mathf.Sin(age*10):5*Mathf.Sin(age*2+i);
            arms[i].localRotation=Quaternion.Slerp(arms[i].localRotation,Quaternion.Euler(0,0,q*(8+wave+cheer*138)),1-Mathf.Exp(-14*dt));
        }
        sweat.localPosition=new(.52f,.40f-.10f*Mathf.Repeat(age*1.6f,1),-.04f);
    }
}
}
