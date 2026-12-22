using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level03_Dining
{
/// 一位客人的樣子：走路、接盤子、吃、開心離開，或是等太久撲上來咬人。做什麼由規則決定，這裡只管演。
internal sealed class DineGuest
{
    internal string name; internal Transform root; GuestKind kind; DineHall hall; Transform body, head; readonly Transform[] arms=new Transform[2], legs=new Transform[2], fedArms=new Transform[2]; Transform fed, sticks, hold; string held;
    readonly System.Collections.Generic.Dictionary<string,Transform> faces=new(); string face; readonly Transform[] bubble=new Transform[2]; readonly MeshFilter[] print=new MeshFilter[2]; readonly MeshRenderer[] ink=new MeshRenderer[2]; Transform tick, glow;
    Guest g; float age, phase, pop, squash, squashSpeed, yaw, lastX, moved, showX, shake; int mode; float clock; bool seated; float delay; GuestState was; int ate; bool Big => kind==GuestKind.Ghost;
    internal float Tall => Big?2.25f:kind==GuestKind.Runner?1.62f:name=="Rabbit"?1.78f:1.45f; internal bool Finished => mode==1 && clock>1.3f;

    internal void Build(DineHall h,string n,GuestKind k)
    {
        hall=h; name=n; kind=k; root=h.Group("Guest "+n,V.zero); body=h.Group("Body",V.zero,root); age=Random.Range(0,9f);
        if(k==GuestKind.Runner) { var r=h.Part("Runner",body); r.localPosition=V.zero; r.localScale=V.one*.60f; }
        else if(k==GuestKind.Ghost)
        {
            h.Part("Ghost_Body",body); fed=h.Part("GhostFed",body); fed.gameObject.SetActive(false); head=h.Group("Face",V.zero,body); foreach(var f in new[]{"GhostHungry","GhostChew","GhostHappy"}) Face(f,f);
            for(int i=0;i<2;i++) { arms[i]=h.Part("Ghost_Arm",body,i==1); fedArms[i]=h.Part("GhostArmFed",body,i==1); fedArms[i].gameObject.SetActive(false); } sticks=h.Part("Ghost_Sticks",arms[0]); sticks.localPosition=V.zero;
        }
        else
        {
            h.Part(n+"_Body",body); head=h.Part(n+"_Head",body); foreach(var f in new[]{"FaceCalm","FaceHungry","FaceHappy","FaceChew","FaceShock"}) Face(f,f); for(int i=0;i<2;i++) { arms[i]=h.Part(n+"_Arm",body,i==1,false); legs[i]=h.Part(n+"_Leg",root,i==1,false); }
        }
        for(int i=0;i<2;i++) { var c=h.Card("Order",h.cells[0],h.order[0]); bubble[i]=c.transform; bubble[i].SetParent(root.parent,false); print[i]=c.GetComponent<MeshFilter>(); ink[i]=c.GetComponent<MeshRenderer>(); c.SetActive(false); } tick=h.Card("Tick",h.cells[3],h.tick).transform; tick.gameObject.SetActive(false); glow=h.Card("Hurry",h.Square(1),h.hot).transform; glow.gameObject.SetActive(false);
    }
    void Face(string key,string part) { var f=hall.Part(part,head,false,false); f.localPosition=V.zero; f.gameObject.SetActive(false); faces[key]=f; }
    void Mood(string s) { if(face==s || faces.Count==0) return; if(face!=null) faces[face].gameObject.SetActive(false); face=s; faces[s].gameObject.SetActive(true); }

    internal void Enter(Guest who)
    {
        g=who; mode=0; seated=false; clock=0; pop=0; ate=who.eaten; was=who.state; squash=squashSpeed=0; phase=0; yaw=-42; lastX=showX=who.x; root.gameObject.SetActive(true); root.localScale=V.one; body.localScale=V.one; body.localRotation=Q.identity; Dress(false); Pick(null); Mood(Big?"GhostHungry":"FaceCalm"); hall.Nudge(who.lane,6);
    }
    internal void Leave() { g=null; Pick(null); root.gameObject.SetActive(false); for(int i=0;i<2;i++) bubble[i].gameObject.SetActive(false); tick.gameObject.SetActive(false); glow.gameObject.SetActive(false); }
    void Dress(bool full) { if(!Big) return; fed.gameObject.SetActive(full); body.GetChild(0).gameObject.SetActive(!full); for(int i=0;i<2;i++) { arms[i].gameObject.SetActive(!full); fedArms[i].gameObject.SetActive(full); } }
    /// 手上拿著的東西。
    void Pick(string part)
    {
        if(held==part) return; if(hold) hall.GiveBack(held,hold); hold=null; held=part; if(part==null) return; hold=hall.Borrow(part,body);
    }

    // ---------------------------------------------------------------- 不歸規則管的演出
    internal void Sit(V at,float turn) { seated=true; mode=2; root.localPosition=at; yaw=turn; Mood("FaceChew"); foreach(var q in root.GetComponentsInChildren<Renderer>(true)) q.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; foreach(var l in legs) l.localRotation=Q.Euler(80,0,0); clock=Random.Range(0,5f); root.gameObject.SetActive(true); }
    internal void Dance(V at,float wait) { mode=3; delay=wait; root.localPosition=at; yaw=-14; Dress(true); Mood(Big?"GhostHappy":"FaceHappy"); root.gameObject.SetActive(true); root.localScale=V.zero; }
    /// 等太久：撲到廚師身上咬一口。
    internal void Pounce() { mode=1; clock=0; Mood(Big?"GhostHungry":"FaceHungry"); for(int i=0;i<2;i++) bubble[i].gameObject.SetActive(false); tick.gameObject.SetActive(false); glow.gameObject.SetActive(false); from=root.localPosition; } V from;
    internal void Refuse() { shake=1.1f; squashSpeed-=4; }
    internal V HeadAt => root.localPosition+V.up*Tall;

    internal void Tick(float dt)
    {
        age+=dt; clock+=dt; squashSpeed+=(-260*squash-15*squashSpeed)*dt; squash=Mathf.Clamp(squash+squashSpeed*dt,-.32f,.32f);
        if(mode==1) { Bite(dt); return; } if(mode==2) { Dine(dt); return; } if(mode==3) { Cheer(dt); return; } if(g==null) return;
        showX=Mathf.Abs(showX-g.x)>1.5f?g.x:Mathf.Lerp(showX,g.x,1-Mathf.Exp(-30*dt)); float step=showX-lastX; lastX=showX; moved=Mathf.Lerp(moved,dt>0?Mathf.Clamp(Mathf.Abs(step)/dt,0,4):0,1-Mathf.Exp(-12*dt));
        if(g.state!=was || g.eaten!=ate) { if(g.state==GuestState.Push) { squashSpeed-=Big?3.5f:7; Pick(DineHall.Full(g.Want)); } if(g.eaten!=ate && g.state is GuestState.Walk or GuestState.Leave) { Pick(null); squashSpeed+=4; pop=0; if(Big && g.eaten>=2) { Dress(true); PaintedStage.Burst(hall.mist,root.position+V.up,16); PaintedStage.Burst(hall.sparks,root.position+V.up*1.6f,14); } } was=g.state; ate=g.eaten; }
        bool walk=g.state==GuestState.Walk, bell=hall.sim.ringing>0 && walk, near=walk && g.x<3.4f; float want=g.state switch{GuestState.Walk=>-42,GuestState.Push=>-52,GuestState.Eat=>-16,GuestState.Leave=>62,_=>0}; if(bell || shake>0) want=-20; yaw=Mathf.LerpAngle(yaw,want,1-Mathf.Exp(-9*dt)); shake=Mathf.MoveTowards(shake,0,dt);
        string mood=Big?(g.state is GuestState.Push or GuestState.Eat?"GhostChew":g.state==GuestState.Leave?"GhostHappy":"GhostHungry"):shake>0?"FaceShock":g.state switch{GuestState.Push=>g.t<.16f?"FaceShock":"FaceHappy",GuestState.Eat=>"FaceChew",GuestState.Leave=>"FaceHappy",_=>bell?"FaceHappy":near?"FaceHungry":"FaceCalm"}; Mood(mood);
        float side=DineHall.Behind+(g.state is GuestState.Push or GuestState.Eat or GuestState.Leave?.16f:0); var at=hall.At(g.lane,showX,side,0); at.x=5.2f-showX;
        phase+=dt*(g.state==GuestState.Push?0:4+moved*(kind==GuestKind.Runner?6.5f:7.5f)); float pace=g.state==GuestState.Push?0:Mathf.Clamp01(moved*1.6f), hop=Mathf.Abs(Mathf.Sin(phase))*(Big?.10f:kind==GuestKind.Runner?.17f:.085f)*pace, sway=Mathf.Sin(phase)*pace;
        float lean=g.state==GuestState.Push?-22*(1-Mathf.Clamp01(g.t/.48f)):near?9:4*pace; if(kind==GuestKind.Runner && walk) lean=17*pace; float rock=bell?9*Mathf.Sin(age*7):shake>0?13*Mathf.Sin(shake*32):4*sway; if(near && !bell) rock+=2.6f*Mathf.Sin(age*31);
        if(Big) { hop+=.05f*Mathf.Sin(age*2.4f)+.05f; }
        root.localPosition=at+V.up*(hop+(bell?.06f*Mathf.Abs(Mathf.Sin(age*7)):0)); root.localRotation=Q.Euler(0,yaw,0); body.localRotation=Q.Euler(lean,0,rock); float s=1+squash; root.localScale=new V(1-squash*.5f,s,1-squash*.5f)*(Big?1:1.04f);
        if(head && !Big) head.localRotation=Q.Euler(g.state==GuestState.Eat?9*Mathf.Sin(age*17):0,yaw<-30?18:0,shake>0?0:-rock*.4f);
        bool carry=hold; for(int i=0;i<2;i++)
        {
            float k=i==0?1:-1; if(legs[i]) legs[i].localRotation=Q.Euler(42*Mathf.Sin(phase)*k*pace-(g.state==GuestState.Push?34:0),0,0); var a=Big?(fed.gameObject.activeSelf?fedArms[i]:arms[i]):arms[i]; if(!a) continue;
            float swing=Big?(g.state==GuestState.Eat?18*Mathf.Sin(age*16+i*3):walk?-14-10*Mathf.Sin(age*3+i*2):0):carry?-68+(g.state==GuestState.Eat?10*Mathf.Sin(age*17+i*3):0):g.state==GuestState.Leave?-150+18*Mathf.Sin(age*12+i):near?-74+14*Mathf.Sin(age*14+i*3):bell?-120+30*Mathf.Sin(age*7+i*3):-34*Mathf.Sin(phase)*k*pace; a.localRotation=Q.Euler(swing,0,0);
        }
        if(hold) { hold.localPosition=Big?new V(0,.98f,-.86f):kind==GuestKind.Runner?new V(0,.86f,-.82f):new V(0,.60f,-.52f); hold.localRotation=Q.Euler(0,age*20,0); hold.localScale=V.one*(Big?1.05f:.86f)*(g.state==GuestState.Eat && !Big?1:1); if(g.state==GuestState.Eat && Mathf.Repeat(age,.17f)<dt) PaintedStage.Burst(hall.crumbs,root.TransformPoint(hold.localPosition+V.up*.25f),2); }
        Order(dt,walk,near);
    }

    /// 頭上的點餐泡泡。餐已經在路上就變暗並打勾；快走到底時發紅跳動。餓鬼學長的第二份排在後面小小的。
    void Order(float dt,bool on,bool near)
    {
        pop=Mathf.MoveTowards(pop,on?1:0,dt*(on?5:9)); bool due=on && hall.sim.Coming(g); int left=g.Needs-g.eaten;
        for(int i=0;i<2;i++)
        {
            bool show=pop>.01f && i<left; if(bubble[i].gameObject.activeSelf!=show) bubble[i].gameObject.SetActive(show); if(!show) continue; var d=i==0?g.Want:g.second; print[i].sharedMesh=hall.cells[(int)d]; ink[i].sharedMaterial=i==0?(due?hall.orderDue[0]:hall.order[0]):hall.order[0]; ink[i].sortingOrder=i==0?2:1;
            float k=pop<1?1+.35f*Mathf.Sin(pop*Mathf.PI):1; float size=(i==0?1.18f*(due?.86f:1)*(near && !due?1+.09f*Mathf.Sin(age*13):1):.74f)*k*Mathf.Clamp01(pop*1.6f); var up=hall.view.transform.localRotation*V.up; var right=V.right; bubble[i].localPosition=root.localPosition+V.up*(Tall+.02f)+(i==0?V.up*.03f*Mathf.Sin(age*3):right*-.72f+up*.30f); bubble[i].rotation=hall.view.transform.rotation; bubble[i].localScale=V.one*size;
        }
        bool hurry=near && !due && pop>.5f; if(glow.gameObject.activeSelf!=hurry) glow.gameObject.SetActive(hurry); if(hurry) { glow.rotation=hall.view.transform.rotation; glow.localPosition=bubble[0].localPosition+hall.view.transform.localRotation*new V(0,.62f,.05f); glow.localScale=V.one*(2.5f+.5f*Mathf.Sin(age*13)); }
        bool check=due && pop>.5f; if(tick.gameObject.activeSelf!=check) tick.gameObject.SetActive(check); if(check) { tick.rotation=hall.view.transform.rotation; tick.localPosition=bubble[0].localPosition+hall.view.transform.localRotation*new V(.30f,.52f,-.02f); tick.localScale=V.one*.46f; }
    }

    void Bite(float dt)
    {
        var c=hall.cook.At; var to=c+new V(-.42f,.62f,-.28f); float t=clock;
        if(t<.34f) { float k=t/.34f; root.localPosition=V.Lerp(from,to,k)+V.up*(1.1f*4*k*(1-k)*.8f); body.localRotation=Q.Euler(-30+80*k,0,0); }
        else { root.localPosition=to+V.up*.03f*Mathf.Sin(age*40); body.localRotation=Q.Euler(48+10*Mathf.Sin(age*26),0,8*Mathf.Sin(age*17)); Mood(Big?"GhostChew":"FaceChew"); if(Mathf.Repeat(age,.09f)<dt) PaintedStage.Burst(hall.crumbs,root.position+V.up*.9f,4); }
        yaw=Mathf.LerpAngle(yaw,-70,1-Mathf.Exp(-12*dt)); root.localRotation=Q.Euler(0,yaw,0); root.localScale=V.one*Mathf.Clamp01((1.3f-t)*8)*(Big?.8f:1.04f); for(int i=0;i<2;i++) if(arms[i]) arms[i].localRotation=Q.Euler(-86,0,0); if(t>1.18f && t-dt<=1.18f) PaintedStage.Burst(hall.dust,root.position+V.up*.5f,10);
    }
    void Dine(float dt) { float e=Mathf.Repeat(clock,4.2f); bool chew=e<2.8f; Mood(hall.mendGoal>0?"FaceHappy":chew?"FaceChew":"FaceHappy"); root.localRotation=Q.Euler(0,yaw,0); body.localRotation=Q.Euler(6+(chew?4*Mathf.Sin(clock*12):0),0,3*Mathf.Sin(clock*2)); head.localRotation=Q.Euler(chew?8+8*Mathf.Sin(clock*12):-6,0,0); for(int i=0;i<2;i++) arms[i].localRotation=Q.Euler(chew?-60+14*Mathf.Sin(clock*12+i*3):-36,0,0); }
    void Cheer(float dt)
    {
        if(clock<delay) return; float t=clock-delay, k=Mathf.Clamp01(t*4); root.localScale=V.one*(k<1?k*(1+.4f*Mathf.Sin(k*Mathf.PI)):1); float beat=age*8.4f; root.localPosition=new V(root.localPosition.x,.22f*Mathf.Abs(Mathf.Sin(beat)),root.localPosition.z); root.localRotation=Q.Euler(0,yaw+16*Mathf.Sin(age*3),0); body.localRotation=Q.Euler(0,0,9*Mathf.Sin(beat)); for(int i=0;i<2;i++) { var a=Big?fedArms[i]:arms[i]; if(a) a.localRotation=Q.Euler(Big?-60+30*Mathf.Sin(beat+i*3):-155+22*Mathf.Sin(beat+i*3),0,0); }
    }
}
}
