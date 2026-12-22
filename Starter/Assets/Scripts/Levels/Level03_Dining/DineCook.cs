using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level03_Dining
{
/// 主角：校園門口那位飯糰主廚 Ally03。換吧台是一小跳，滑盤子時整個身體跟著甩出去，出錯時頭上會多東西或少一塊。
internal sealed class DineCook
{
    DineHall hall; Transform root, body, whole, bitten, hat, bell; readonly Transform[] arms=new Transform[2], feet=new Transform[2]; readonly System.Collections.Generic.Dictionary<string,Transform> faces=new(); string face; Transform wear; string wearing;
    V at, from; float hop=1, throw_, grab, squash, squashSpeed, age, mood, ring, missing, wall, yaw=48; string look="CookCalm"; internal bool party; const float K=.60f; internal V At => root.localPosition; internal V Hand => root.localPosition+new V(-.55f,.95f,-.15f); internal V Crown => root.localPosition+V.up*1.75f;

    internal void Build(DineHall h)
    {
        hall=h; root=h.Group("Cook",V.zero); body=h.Group("Body",V.zero,root); body.localScale=V.one*K; whole=h.Part("Cook_Body",body); bitten=h.Part("CookBit",body); hat=h.Part("Cook_Hat",body); arms[0]=h.Part("Cook_ArmL",body); arms[1]=h.Part("Cook_ArmR",body); for(int i=0;i<2;i++) feet[i]=h.Part("Cook_Foot",body,i==1);
        foreach(var f in new[]{"CookCalm","CookHappy","CookOops","CookDizzy","CookGrit"}) { faces[f]=h.Part(f,body,false,false); faces[f].gameObject.SetActive(false); } bell=h.Part("Bell",root.parent); bell.localPosition=new V(8.0f,.94f,-3.1f); bell.localScale=V.one*1.25f; Clean(); at=from=h.CookAt(h.sim.lane); root.localPosition=at;
    }
    void Face(string f) { if(face==f) return; if(face!=null) faces[face].gameObject.SetActive(false); face=f; faces[f].gameObject.SetActive(true); }
    internal void Feel(string f,float seconds) { look=f; mood=seconds; }
    internal void Clean() { Wear(null); missing=0; mood=0; bitten.gameObject.SetActive(false); whole.gameObject.SetActive(true); }
    void Wear(string part) { if(wear) hall.GiveBack(wearing,wear); wear=null; wearing=part; if(part==null) return; wear=hall.Borrow(part,body); wear.localPosition=new V(0,part=="SplatRice"?2.06f:2.24f,0); wear.localScale=V.one*1.75f; }

    internal void Jump() { from=root.localPosition; from.y=0; hop=0; squashSpeed+=3; }
    internal void Wall(float way) { wall=way*.5f; squashSpeed-=2; }
    internal void Throw() { throw_=1; squashSpeed-=5.5f; if(mood<=0) Feel("CookGrit",.28f); }
    internal void Catch(bool fine) { grab=1; squashSpeed-=fine?6:3; Feel("CookHappy",fine?.9f:.4f); }
    internal void Ring() { ring=1; squashSpeed+=5; Feel("CookGrit",.6f); }
    /// 送錯的餐飛回來扣在頭上。
    internal void Splat(Dish d) { Wear(d switch{Dish.Rice=>"SplatRice",Dish.Noodle=>"SplatNoodle",_=>"SplatTea"}); hat.gameObject.SetActive(false); squashSpeed-=9; Feel("CookDizzy",1.5f); missing=1.5f; }
    /// 被咬掉一角。
    internal void Bitten() { bitten.gameObject.SetActive(true); whole.gameObject.SetActive(false); squashSpeed-=8; Feel("CookOops",1.6f); missing=1.9f; }
    internal void Sorry() => Feel("CookOops",1.3f);

    internal void Tick(float dt)
    {
        age+=dt; at=hall.CookAt(hall.sim.lane); if(party) at=new V(.8f,DineHall.Top,hall.RowDepth(2)); hop=Mathf.Min(1,hop+dt/(party?.6f:.115f)); throw_=Mathf.MoveTowards(throw_,0,dt/.24f); grab=Mathf.MoveTowards(grab,0,dt/.26f); ring=Mathf.MoveTowards(ring,0,dt/.5f); mood-=dt; wall=Mathf.MoveTowards(wall,0,dt*4);
        if(missing>0) { missing-=dt; if(missing<=0) { if(wear || bitten.gameObject.activeSelf) PaintedStage.Burst(hall.dust,root.position+V.up*1.5f,8); Clean(); } } hat.gameObject.SetActive(!wear);
        squashSpeed+=(-300*squash-17*squashSpeed)*dt; squash=Mathf.Clamp(squash+squashSpeed*dt,-.30f,.30f); float e=1-(1-hop)*(1-hop); var p=V.Lerp(from,at,e); p.y+=Mathf.Sin(hop*Mathf.PI)*(party?2.2f:.42f); if(hop>=1) p=at+V.up*(party?.30f*Mathf.Abs(Mathf.Sin(age*8.4f)):.035f*Mathf.Abs(Mathf.Sin(age*4.2f)));
        root.localPosition=p+new V(-.34f*Mathf.Sin(throw_*Mathf.PI)-.10f*grab,0,wall*-.25f); yaw=Mathf.LerpAngle(yaw,party?0:46-24*grab,1-Mathf.Exp(-14*dt)); root.localRotation=Q.Euler(0,yaw,0); body.localRotation=Q.Euler(16*Mathf.Sin(throw_*Mathf.PI)-(ring>0?10*Mathf.Sin(ring*12):0),party?20*Mathf.Sin(age*4.2f):0,(hop<1?-12*Mathf.Sign(at.z-from.z):party?10*Mathf.Sin(age*8.4f):2.4f*Mathf.Sin(age*2.1f))+(mood>0 && look=="CookDizzy"?11*Mathf.Sin(age*13):0)); body.localScale=new V(1-squash*.5f,1+squash,1-squash*.5f)*K;
        // 左手甩盤子，右手拿飯匙；接碗時兩手往前
        arms[0].localRotation=Q.Euler(party?-40*Mathf.Sin(age*8.4f):-104*Mathf.Sin(throw_*Mathf.PI)-70*Mathf.Sin(grab*Mathf.PI)+8*Mathf.Sin(age*2.6f),0,0); arms[1].localRotation=Q.Euler(party?40*Mathf.Sin(age*8.4f):-60*Mathf.Sin(grab*Mathf.PI)+(ring>0?-90*Mathf.Sin(ring*Mathf.PI):0),0,-10*Mathf.Sin(age*2.6f)); for(int i=0;i<2;i++) feet[i].localPosition=new V((i==0?1:-1)*.34f,.24f+(hop<1?.10f:0),0); hat.localRotation=Q.Euler(-squash*30,0,5*Mathf.Sin(age*2.1f)+squash*40);
        bell.localRotation=Q.Euler(0,0,ring>0?14*Mathf.Sin(ring*50)*ring:0); Face(mood>0?look:party?"CookHappy":"CookCalm");
    }
}
}
