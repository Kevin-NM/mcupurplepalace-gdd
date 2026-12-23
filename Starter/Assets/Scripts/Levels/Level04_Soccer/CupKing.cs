using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level04_Soccer
{
/// 章魚王：六條觸手每格重建網格，手套會真的伸出去。平常瞧不起人，被踢中會暈，破三次之後抓狂。
internal sealed class CupKing : MonoBehaviour
{
    internal enum Mood { Away, Guard, WindUp, Stunned, Beaten }
    internal Mood mood; internal bool scripted; CupStage stage; CupSim sim; Transform root, body, crown, smirk, roar; readonly Transform[] eyes=new Transform[2], pupils=new Transform[2], brows=new Transform[2], dizzy=new Transform[2]; Material skin, glare; internal float shown, shake, squash, age, laugh; float lean, big=1; internal float bigGoal=1; internal V offset; internal float spin;
    sealed class Limb { internal V root, guard, glove, speed, reach; internal V aim; internal bool held; internal float reachTime, phase, gone; internal Transform hand; internal Mesh mesh; internal V[] v,n; internal GameObject card; } const int Rings=17, Sides=10; readonly Limb[] arms=new Limb[6];

    internal void Build(CupStage s)
    {
        stage=s; sim=s.sim; root=s.Group("Octopus king",new V(0,0,15.2f)); body=s.Group("King body",V.zero,root); s.Piece("King_Body",body); crown=s.Piece("King_Crown",body); smirk=s.Piece("King_Smirk",body); roar=s.Piece("King_Roar",body); skin=s.Skin(body,"LibShiny"); glare=s.Own(s.Paint("LibShiny")); for(int i=0;i<2;i++) { string k="LR"[i].ToString(); eyes[i]=s.Piece("King_Eye"+k,body); foreach(var r in eyes[i].GetComponentsInChildren<Renderer>()) r.sharedMaterial=glare; pupils[i]=s.Piece("King_Pupil"+k,body); brows[i]=s.Piece("King_Brow"+k,body); dizzy[i]=s.Piece("King_Dizzy"+k,body); }
        V[] from={new(-.75f,1.0f,-.3f),new(.75f,1.0f,-.3f),new(-.85f,.75f,-.1f),new(.85f,.75f,-.1f),new(-.5f,.55f,-.5f),new(.5f,.55f,-.5f)}, guard={new(-2.7f,2.75f,-.6f),new(2.7f,2.75f,-.6f),new(-3.0f,1.35f,-.7f),new(3.0f,1.35f,-.7f),new(-1.75f,.62f,-1.1f),new(1.75f,.62f,-1.1f)};
        for(int i=0;i<6;i++)
        {
            var a=arms[i]=new Limb{root=from[i],guard=guard[i],glove=from[i],phase=i*1.7f}; a.hand=s.Piece("King_Glove",root); if(i%2==1) a.hand.localScale=new V(-1,1,1); a.v=new V[Rings*(Sides+1)]; a.n=new V[a.v.Length]; var c=new Color[a.v.Length]; var uv=new Vector2[a.v.Length]; var t=new int[(Rings-1)*Sides*6];
            for(int r=0,k=0;r<Rings;r++) for(int q=0;q<=Sides;q++) { int m=r*(Sides+1)+q; float under=Mathf.Clamp01(-Mathf.Sin(q*Mathf.PI*2/Sides)); c[m]=Color.Lerp(new Color(.30f,.09f,.54f),(r&1)==0?new Color(.92f,.46f,.62f):new Color(.56f,.24f,.66f),under); uv[m]=new(q/(float)Sides,r*.3f); if(r==Rings-1 || q==Sides) continue; t[k++]=m; t[k++]=m+Sides+1; t[k++]=m+1; t[k++]=m+1; t[k++]=m+Sides+1; t[k++]=m+Sides+2; }
            a.mesh=new Mesh{name="Tentacle"}; a.mesh.MarkDynamic(); a.mesh.vertices=a.v; a.mesh.colors=c; a.mesh.uv=uv; a.mesh.triangles=t; a.mesh.bounds=new Bounds(new V(0,2,0),new V(20,16,20)); a.card=s.Card("Tentacle",a.mesh,skin,root); a.card.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        }
        root.gameObject.SetActive(false);
    }
    internal void Hit(float power) { shake=power; squash=.34f*power; }
    /// 手套朝某個方向甩出去（關卡座標）。
    internal void Throw(V toward,int hand) { var a=arms[hand]; a.reach=toward-root.localPosition; a.reachTime=.26f; a.speed+=(a.reach-a.glove)*14; }
    /// 最後一球：第 i 隻手擋在球前面，被打飛。
    internal void Block(int i,V at) { arms[i].aim=at; arms[i].held=true; arms[i].reachTime=99; }
    internal void Smash(int i) { arms[i].held=false; arms[i].gone=.01f; arms[i].speed=new V((i%2==0?-1:1)*16,14,10); arms[i].reachTime=0; }
    internal void Restore() { foreach(var a in arms) { a.gone=0; a.held=false; a.reachTime=0; } offset=V.zero; spin=0; bigGoal=1; scripted=false; }
    internal V HandAt(int i) => root.localPosition+arms[i].glove*big;

    internal void Tick(float dt)
    {
        age+=dt; shake=Mathf.MoveTowards(shake,0,dt*1.8f); squash=Mathf.MoveTowards(squash,0,dt*1.3f); laugh=Mathf.MoveTowards(laugh,0,dt); if(!scripted) { bool here=sim.part==Part.King; bool winding=false; foreach(var b in sim.balls) if(b.on && b.wait>0) winding=true; mood=!here?Mood.Away:sim.mode is Mode.Aim or Mode.Finale || sim.mode==Mode.Fly?Mood.Stunned:winding||sim.slamLeft>0||sim.gold&&sim.goldT<.3f?Mood.WindUp:Mood.Guard; bigGoal=sim.phase>=3?1.62f:1.36f; }
        bool away=mood==Mood.Away, limp=mood is Mood.Stunned or Mood.Beaten, rage=sim.phase>=3 && !limp; shown=Mathf.MoveTowards(shown,away?0:1,dt*(away?3:1.3f)); bool seen=shown>.01f; if(root.gameObject.activeSelf!=seen) root.gameObject.SetActive(seen); if(!seen) return; big=Mathf.Lerp(big,bigGoal,1-Mathf.Exp(-3*dt)); float e=Mathf.SmoothStep(0,1,shown), breath=Mathf.Sin(age*(limp?1.6f:rage?6:3)); root.localPosition=new V(scripted?0:sim.kingX*(limp?.3f:1),0,15.2f)+offset; root.localScale=V.one*big; root.localRotation=Q.Euler(0,0,spin);
        lean=Mathf.Lerp(lean,mood==Mood.WindUp?13:0,1-Mathf.Exp(-9*dt)); var ball=stage.Ball; body.localPosition=new V((limp?.12f*Mathf.Sin(age*2.2f):.14f*Mathf.Sin(age*1.3f))+shake*.28f*Mathf.Sin(age*70),-4.4f*(1-e)+(limp?-.24f:0)+.04f*breath+(laugh>0?.12f*Mathf.Abs(Mathf.Sin(age*16)):0),0); body.localRotation=Q.Euler(limp?-9:lean,Mathf.Clamp(-ball.x*3,-14,14)*(limp?0:1),limp?9*Mathf.Sin(age*2.2f):2.5f*Mathf.Sin(age*1.3f)+shake*8*Mathf.Sin(age*52)); body.localScale=new V(1+squash+.018f*breath,1-squash*.8f-.022f*breath,1+squash);
        crown.localRotation=Q.Euler(limp?14:0,0,(limp?-16:0)+3*Mathf.Sin(age*2)+shake*20*Mathf.Sin(age*40)); bool open=mood==Mood.WindUp || limp || rage || laugh>0; smirk.gameObject.SetActive(!open); roar.gameObject.SetActive(open); roar.localScale=V.one*(limp?.72f:laugh>0?.9f+.15f*Mathf.Sin(age*20):1);
        for(int i=0;i<2;i++) { float s=i*2-1; dizzy[i].gameObject.SetActive(limp); dizzy[i].localRotation=Q.Euler(0,0,age*-260*s); pupils[i].gameObject.SetActive(!limp); pupils[i].localPosition=eyes[i].localPosition+new V(Mathf.Clamp((ball.x-root.localPosition.x)*.035f,-.11f,.11f),Mathf.Clamp((ball.y-1.8f)*.05f,-.09f,.09f),0); brows[i].localRotation=Q.Euler(0,0,s*(limp?-32:rage?17:laugh>0?-14:4+3*breath)); brows[i].localPosition=eyes[i].localPosition+V.up*(limp?.15f:rage?-.08f:laugh>0?.10f:0); }
        glare.SetColor("_Tint",Color.Lerp(glare.GetColor("_Tint"),rage?new Color(1.5f,.62f,.55f):Color.white,1-Mathf.Exp(-6*dt))); glare.SetFloat("_Emit",rage?.7f:.18f); skin.SetColor("_Tint",Color.Lerp(skin.GetColor("_Tint"),limp?new Color(.80f,.88f,1.1f):rage?new Color(1.32f,.70f,.80f):Color.white,1-Mathf.Exp(-4*dt))); Limbs(limp,rage,e,Mathf.Min(dt,.033f));
    }
    void Limbs(bool limp,bool rage,float e,float dt)
    {
        for(int i=0;i<6;i++)
        {
            var a=arms[i]; float side=i%2==0?-1:1, f=rage?1.7f:1; if(a.held) a.reach=(a.aim-root.localPosition)/big;      // 章魚王變大時，手還是要伸到球前面的那一點，手套也維持原來的大小
            float hand=scripted?1.05f/big:1; a.hand.localScale=new V(side<0?hand:-hand,hand,hand); if(a.gone>0) { a.gone+=dt; a.speed+=V.down*22*dt; a.glove+=a.speed*dt; a.card.SetActive(false); a.hand.localPosition=a.glove; a.hand.localRotation=Q.Euler(a.gone*500,a.gone*700,0); continue; } if(!a.card.activeSelf) a.card.SetActive(true);
            V home=body.localPosition, goal=a.guard+new V(.16f*Mathf.Sin(age*2.1f*f+a.phase),.20f*Mathf.Sin(age*2.7f*f+a.phase*2),.12f*Mathf.Cos(age*2+a.phase)); if(limp) goal=new V(side*(1.2f+.62f*(i/2)),.28f+.04f*Mathf.Sin(age*3+i),-1.3f-.35f*(i/2)); else if(mood==Mood.WindUp && i<2) goal=new V(side*2.0f+.12f*Mathf.Sin(age*30),3.9f,.2f); else if(laugh>0) goal=new V(side*(1.0f+.3f*(i/2)),1.2f-.3f*(i/2)+.15f*Mathf.Sin(age*18),-1.0f); a.reachTime-=dt; if(a.reachTime>0 && (!limp || a.reachTime>9)) goal=a.reach; goal=V.Lerp(new V(side*.6f,-1.2f,0),goal,e);
            float k=a.reachTime>0?420:limp?60:90; a.speed+=((goal-a.glove)*k-a.speed*(a.reachTime>0?30:limp?9:13))*dt; a.glove+=a.speed*dt; V p0=a.root+home, p3=a.glove, out1=new V(side*(1.1f+.3f*(i/2)),limp?-.2f:.9f-.55f*(i/2),-.55f), p1=p0+out1, p2=p3-new V(side*.75f,limp?-.25f:.75f*Mathf.Sin(age*1.9f+a.phase),-.35f), up=V.up;
            for(int r=0;r<Rings;r++) { float t=r/(Rings-1f), u=1-t; V c=u*u*u*p0+3*u*u*t*p1+3*u*t*t*p2+t*t*t*p3+new V(0,.07f*Mathf.Sin(t*9-age*5+a.phase)*t*u*4,0); V d=(3*u*u*(p1-p0)+6*u*t*(p2-p1)+3*t*t*(p3-p2)).normalized; V x=V.Cross(up,d).normalized; if(x.sqrMagnitude<.1f) x=V.right; V y=V.Cross(d,x); up=y; float rad=Mathf.Lerp(.36f,.15f,Mathf.Sqrt(t))*(1+.06f*(r&1)); for(int q=0;q<=Sides;q++) { float w=q*Mathf.PI*2/Sides; int m=r*(Sides+1)+q; a.n[m]=x*Mathf.Cos(w)+y*Mathf.Sin(w); a.v[m]=c+a.n[m]*rad; } }
            a.mesh.vertices=a.v; a.mesh.normals=a.n; a.hand.localPosition=p3; V dir=(p3-p2).normalized; a.hand.localRotation=Q.Euler(limp && a.reachTime<9?55:0,0,limp && a.reachTime<9?side*40:Mathf.Clamp(Mathf.Atan2(-dir.x,dir.y)*Mathf.Rad2Deg,-75,75)*(a.reachTime>9?.2f:1));
        }
    }
    void OnDestroy() { foreach(var a in arms) if(a!=null) Destroy(a.mesh); }
}
}
