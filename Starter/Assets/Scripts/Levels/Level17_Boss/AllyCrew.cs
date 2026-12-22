using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level17_FinalBoss
{
/// 已經淨化的各區派來的朋友，還有全校的紙飛機。來幾區就站幾位，空位由同學補上。
internal sealed class AllyCrew : MonoBehaviour
{
    internal sealed class Friend { internal ZoneId? zone; internal Transform body; internal V home, from; internal float late, age=-1, hop, seed, size, yaw; internal bool here; internal Color tint; }
    sealed class Flyer { internal Transform t; internal Renderer r; internal TrailRenderer trail; internal V a, b, c, d; internal Func<V> goal; internal float time, life, wait; internal bool busy, trailOn; internal Action land; internal V last; }
    internal readonly List<Friend> friends=new(); readonly List<Flyer> planes=new(); GateStage stage; GateSounds sound; Arsenal arms; float age; internal float cheer; internal Func<V> escort; internal Func<Q> facing=()=>Q.identity; internal int zones;
    static readonly Color[] Tints={new(.30f,.62f,1),new(1,.46f,.70f),new(1,.70f,.32f),new(.66f,.42f,1),new(1,.52f,.22f),new(.92f,.76f,.40f),new(.40f,.86f,.92f),new(.36f,.90f,.66f),new(.36f,.98f,1),new(.72f,.52f,.36f),new(.96f,.92f,.72f),new(.62f,.66f,1),new(.98f,.84f,.36f),new(.60f,.92f,.42f),new(1,.86f,.24f),new(1,.40f,.36f)};
    internal static readonly string[] Lines={"資訊封包車　封包準時送達！","狐小紅　這張一定要拍好看一點！","飯糰師傅　打完請你喝珍奶！","章魚守門員　這球我讓你射！","籃球仔　地板交給我，你專心打！","貓頭鷹館長　今天准你大聲！","海關喵　這位巨獸，證件不符！","阿推　嗶！回收大型廢紙！","路由小子　全校連線完成！","烏龜法官　本庭宣判：有罪！","羊教授　這題……我也想當掉它。","室友鬼與阿橘　怪談社前來助陣！","一鵝學長　呱，這箱我來搬！","阿鷺　四季都站在你這邊。","末班車司機　最後一班，開往勝利！","大紙鶴　摺過的路，我帶你飛。"};
    Material[] coats;

    internal void Build(GateStage s,GateSounds a,Arsenal w,CampusZoneRegistry registry)
    {
        stage=s; sound=a; arms=w; s.Bring("Allies"); var come=new List<ZoneId>(); if(registry) foreach(var z in registry.zones) if(z.state==ZoneState.Purified && z.id!=ZoneId.Gate) come.Add(z.id); zones=come.Count;
        // 前排站地上（左邊讓開，不擋住校名），來得多就爬上校名牆頂和警衛亭屋頂，再多才往兩側排
        var seats=new List<V>{Polar(36,13.7f),Polar(-63,13.7f),Polar(49,13.7f),Polar(-73,13.7f),Polar(62,13.7f),new(-14.4f,5.24f,14.1f),new(-9.3f,5.24f,14.1f),new(7.1f,6.95f,13.5f),new(-11.9f,5.24f,14.1f),new(12.2f,6.95f,13.5f),new(-6.7f,5.24f,14.1f),Polar(75,13.7f),Polar(-84,13.7f),Polar(88,14.2f)};
        come.Sort((x,y)=>Tall(x).CompareTo(Tall(y))); int seat=0;
        foreach(var z in come)
        {
            if(z==ZoneId.Stop) { Add("Ally15",z,new V(17.6f,0,11.2f),1.0f,38); continue; }
            if(z==ZoneId.Side) { Add("Ally16",z,new V(-10.5f,11.6f,18),1.9f,-14); continue; }
            Add($"Ally{(int)z:00}",z,seats[seat],(Tall(z)>1?1.08f:1.18f)*(seats[seat].y>1?1.12f:1)); seat++;
        }
        for(int k=0;seat<seats.Count && friends.Count<Mathf.Max(11,zones);k++) Add("Kid"+k%5,null,seats[seat++],.98f);
        for(int i=1;i<=16;i++) s.Hide($"Ally{i:00}"); for(int i=0;i<5;i++) s.Hide("Kid"+i);
        coats=new Material[16]; for(int i=0;i<16;i++) { coats[i]=s.Own(s.Paint("LibPaper")); coats[i].SetColor("_Tint",Tints[i]); coats[i].SetFloat("_Emit",.30f); }
        for(int i=0;i<96;i++) { var f=new Flyer{t=s.Copy("Plane",transform)}; f.r=f.t.GetComponentInChildren<Renderer>(); if(i<48) f.trail=w.Trail(f.t,new Color(1.1f,.95f,.7f,.75f),.26f,.24f); f.t.gameObject.SetActive(false); planes.Add(f); }
        Away();
    }
    static int Tall(ZoneId z) => z is ZoneId.Soccer or ZoneId.Teaching or ZoneId.Technology?2:z is ZoneId.Gym or ZoneId.Side or ZoneId.Library?1:0;
    static V Polar(float deg,float r) => new(Mathf.Sin(deg*Mathf.Deg2Rad)*r,0,Mathf.Cos(deg*Mathf.Deg2Rad)*r);
    void Add(string part,ZoneId? z,V at,float size,float turn=0)
    {
        var f=new Friend{zone=z,home=at,size=size,seed=friends.Count*1.37f,tint=z==null?Color.white:Tints[(int)z.Value-1]}; f.body=stage.Copy(part,transform); f.yaw=turn!=0?turn:Mathf.Atan2(at.x,at.z+3)*Mathf.Rad2Deg*.62f; f.from=at+new V(at.x,0,-6).normalized*16+V.up*2; friends.Add(f);
    }
    internal void Away() { foreach(var f in friends) { f.here=false; f.age=-1; f.body.gameObject.SetActive(false); } foreach(var p in planes) Rest(p); escort=null; cheer=0; }
    /// 直接全員到齊（重試時不重看進場）。
    internal void Assemble() { foreach(var f in friends) { f.here=true; f.age=9; f.body.gameObject.SetActive(true); } }
    /// 一位一位進場，回傳總共要多久。
    internal float March() { float gap=friends.Count>11?.27f:.42f; for(int i=0;i<friends.Count;i++) { friends[i].late=i*gap; friends[i].age=-1-i*gap; } return friends.Count*gap+1; }
    internal Action<Friend> Arrived;

    static void Rest(Flyer p) { p.busy=false; p.goal=null; p.land=null; p.t.gameObject.SetActive(false); }
    Flyer Free(bool trailed) { foreach(var p in planes) if(!p.busy && p.trail==(trailed?p.trail:null)) { if(trailed && !p.trail) continue; return p; } foreach(var p in planes) if(!p.busy) return p; return null; }

    /// 朝一個會動的目標飛過去。sweep 決定繞多大一圈。
    internal void Launch(int owner,V from,Func<V> goal,float wait,float life,Action land,bool trailed=true)
    {
        var p=Free(trailed); if(p==null) { land?.Invoke(); return; } p.busy=true; p.a=from; V side=new V(from.x>=0?1:-1,0,0); p.b=from+V.up*UnityEngine.Random.Range(4f,9f)+side*UnityEngine.Random.Range(1f,6f)+V.back*UnityEngine.Random.Range(-2f,4f); p.goal=goal; p.c=UnityEngine.Random.insideUnitSphere*6+V.up*3+V.back*3; p.wait=wait; p.life=life; p.time=0; p.land=land; p.r.sharedMaterial=coats[Mathf.Abs(owner)%16]; p.last=from; p.t.localScale=V.one*UnityEngine.Random.Range(.95f,1.35f); if(p.trail) { p.trail.Clear(); p.trail.emitting=false; }
    }
    internal V Muzzle(int i) { var f=friends[i%friends.Count]; return f.home+V.up*2.4f; }
    internal int Owner(int i) { var f=friends[i%friends.Count]; return f.zone==null?i%16:(int)f.zone.Value-1; }

    internal void Tick(float dt)
    {
        age+=dt; cheer=Mathf.MoveTowards(cheer,0,dt*.35f);
        foreach(var f in friends)
        {
            if(f.age<-1) { f.age+=dt; if(f.age<-1) continue; f.age=0; f.body.gameObject.SetActive(true); }
            if(f.age<0) continue; f.age+=dt; float k=Mathf.Clamp01(f.age/.62f); f.hop=Mathf.MoveTowards(f.hop,0,dt*2.4f);
            if(k>=1 && !f.here) { f.here=true; f.hop=1; if(f.home.y<13) stage.Burst(stage.dust,f.home+V.up*.2f,8,.8f); stage.Burst(stage.stars,f.home+V.up*2,5,.6f); sound.Step("arrive",1+(int)f.seed%4,4,1,Mathf.Clamp(f.home.x/13f,-.85f,.85f)); Arrived?.Invoke(f); }
            float beat=age*(cheer>.05f?9.5f:3.1f)+f.seed, jump=Mathf.Abs(Mathf.Sin(beat))*(cheer>.05f?.42f:.07f)+.5f*Mathf.Sin(f.hop*Mathf.PI), sq=.06f*Mathf.Cos(beat*2)*(cheer>.05f?1.4f:.5f);
            f.body.localPosition=V.Lerp(f.from,f.home,k)+V.up*(4.5f*k*(1-k)*2+jump); f.body.localRotation=Q.Euler(0,f.yaw+(1-k)*360,(cheer>.05f?7:2)*Mathf.Sin(beat)); f.body.localScale=new V(1+sq,1-sq,1+sq)*f.size;
        }
        int n=0; foreach(var p in planes)
        {
            n++; if(!p.busy) { if(escort!=null && n<=42) Escort(p,n,dt); continue; }
            if((p.wait-=dt)>0) continue; if(!p.t.gameObject.activeSelf) { p.t.gameObject.SetActive(true); p.t.localPosition=p.a; if(p.trail) { p.trail.Clear(); p.trail.emitting=true; } }
            p.time+=dt; float t=Mathf.Clamp01(p.time/p.life), e=t*t*(1.6f-.6f*t), u=1-e; V end=p.goal(), c=end+p.c, at=u*u*u*p.a+3*u*u*e*p.b+3*u*e*e*c+e*e*e*end, d=at-p.last; p.last=at; p.t.localPosition=at; if(d.sqrMagnitude>1e-5f) p.t.localRotation=Q.LookRotation(d)*Q.Euler(0,0,Mathf.Sin(p.time*7+n)*26);
            if(t>=1) { var land=p.land; Rest(p); land?.Invoke(); }
        }
    }
    /// 最後一擊時，全校的紙飛機繞在金色大飛機旁邊。
    void Escort(Flyer p,int n,float dt)
    {
        if(!p.t.gameObject.activeSelf) { p.t.gameObject.SetActive(true); p.r.sharedMaterial=coats[n%16]; p.t.localScale=V.one*1.15f; p.last=p.t.localPosition=Muzzle(n)+V.up*3; if(p.trail) p.trail.Clear(); }
        float a=n*2.4f+age*(.7f+.03f*(n%9)), r=6.5f+1.9f*(n%5)+Mathf.Sin(age*1.3f+n); V goal=escort()+facing()*new V(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.62f+1.0f,3+2.2f*(n%7)); p.t.localPosition=V.Lerp(p.t.localPosition,goal,1-Mathf.Exp(-(2.6f+.25f*(n%6))*dt)); V d=p.t.localPosition-p.last; p.last=p.t.localPosition; if(d.sqrMagnitude>1e-4f) p.t.localRotation=Q.Slerp(p.t.localRotation,Q.LookRotation(d)*Q.Euler(0,0,20*Mathf.Sin(a)),1-Mathf.Exp(-9*dt));
    }
    internal void Dismiss() { escort=null; foreach(var p in planes) if(!p.busy) p.t.gameObject.SetActive(false); }
    internal int Flying { get { int n=0; foreach(var p in planes) if(p.busy) n++; return n; } }
}
}
