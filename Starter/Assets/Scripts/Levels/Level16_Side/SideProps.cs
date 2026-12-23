using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level16_Side
{
/// 一章裡會動的東西：影子、長長的貓、彈頁、推倒的紙板、踏板與畫片、探照燈籠、紙人、捲紙的霧、霧釘。位置都從規則讀，這裡只負責好看。
internal sealed class SideProps
{
    static readonly Color Dark=new(.10f,.12f,.30f,1), Rim=new(1,.80f,.30f,1);
    static readonly int Tint=Shader.PropertyToID("_Tint");
    readonly SideStage stage; readonly FoldTrip trip; readonly FoldWorld world; readonly Transform root;
    sealed class Shade { internal int[] blocks; internal Transform body, rim, steps; internal Vector4 now; internal float z; }
    sealed class Card { internal int block, gear; internal Transform t; internal float down, speed; }
    sealed class Spring { internal int block; internal Transform top, fold; internal float pop, speed; }
    sealed class Pane { internal Transform t; internal int gear; internal V home; internal V[] off; internal V at; }
    sealed class Lid { internal int block, gear; internal Transform t; internal float open, span; internal bool stair; }
    readonly List<Shade> shades=new(); readonly List<Card> cards=new(); readonly List<Spring> springs=new(); readonly List<Pane> panes=new(); readonly List<Lid> lids=new(); readonly List<Transform> pedals=new(), pins=new(), threads=new(), ghosts=new(); readonly List<(Transform t,float down,float side)> foes=new(); readonly List<(Transform eye,Transform beam)> eyes=new();
    internal readonly List<SideCat> cats=new(); internal Transform roll; Transform lamp; readonly float[] press=new float[8], pulled=new float[8];
    readonly Material shadeMat, rimMat, beamMat; float lampAt=2, rollShow;
    internal bool quiet;                              // 開場側門還完整、或已經在縫門時，霧釘和影子都收起來
    internal float seal=-1; internal int sealed_=-1;

    internal SideProps(SideStage s,FoldTrip t,Transform r)
    {
        stage=s; trip=t; world=t.world; root=r; var plan=t.plan; shadeMat=s.Mark(Dark,null,.35f); rimMat=s.Mark(Rim,null,1.1f); beamMat=s.Mark(new Color(1,.90f,.45f,.2f),null,1.0f);
        var named=new Dictionary<string,List<int>>();
        for(int i=0;i<world.blocks.Length;i++)
        {
            var b=world.blocks[i]; V foot=new((b.x0+b.x1)/2,b.y0,(b.z0+b.z1)/2);
            switch(b.look)
            {
                case "shadow": if(!named.TryGetValue(b.name,out var l)) named[b.name]=l=new(); l.Add(i); break;
                case "cat": cats.Add(new SideCat(s,r,new(b.x0,b.y1,b.z0),b.x1-b.x0)); break;
                case "spring": s.Item("SpringBase",foot); springs.Add(new Spring{block=i,top=s.Item("SpringTop",foot),fold=s.Item("SpringFold",foot)}); break;
                case "push": int g=world.GearOf(i); cards.Add(new Card{block=i,gear=g,t=s.Item(b.name,new(b.x0,b.y0,0)),down=world.now.step[g]}); break;
                case "lock": lids.Add(new Lid{block=i,gear=world.GearOf(i),t=s.Item("LockDoor",new(b.x0,b.y0,0)),open=world.now.step[world.GearOf(i)]}); break;
                case "plank": if(!b.name.EndsWith("Down")) lids.Add(new Lid{block=i,gear=world.GearOf(i),t=s.Item("Plank",new(b.x0,b.y1,(b.z0+b.z1)/2)),stair=true,span=(b.x1-b.x0)/6.8f,open=world.now.step[world.GearOf(i)]}); break;
            }
        }
        foreach(var l in named.Values)
        {
            var q=new Shade{blocks=l.ToArray(),z=world.blocks[l[0]].z0,body=s.Card("Shadow",s.Square(1),shadeMat,r).transform,rim=s.Card("Shadow rim",s.Square(1),rimMat,r).transform}; foreach(int i in l) if(world.Live(i)) q.now=Rect(i); shades.Add(q);
        }
        foreach(var p in plan.pedals) pedals.Add(s.Item("Pedal",new(p.x,p.y,p.z)));
        if(System.Array.Exists(plan.gears,g=>g.name=="lamp")) lamp=s.Item("LampCart",new(33,-.1f,7.2f));
        for(int i=0;i<plan.seals.Length;i++)
        {
            var q=plan.seals[i]; bool side=q.side==1; V at=new(q.x,q.y,q.z); var turn=Quaternion.Euler(0,side?90:0,0); var ghost=s.Item(side?"GhostHome":"GhostKey",at+(side?new V(9,0,0):new V(0,0,7))); ghost.localRotation=turn; ghosts.Add(ghost);
            // 每張畫片掛在不同的深度，換位置時左右、上下移動。
            string[] names=side?new[]{"PaneRoof","PaneSun"}:new[]{"PaneA","PaneB","PaneC"}; V[][] off=side?new[]{new[]{V.zero,new V(0,.5f,3.0f),new V(0,1.9f,-2.4f)},new[]{V.zero,new V(0,-1.6f,3.4f),new V(0,.9f,5.2f)}}:new[]{new[]{V.zero,new V(-1.8f,1.5f,0),new V(1.6f,-1.3f,0)},new[]{V.zero,new V(1.9f,1.4f,0),new V(.8f,-1.7f,0)},new[]{V.zero,new V(-2.4f,1.7f,0),new V(1.5f,.9f,0)}};
            for(int k=0;k<names.Length;k++) { V sun=side && k==1?new V(0,1.5f,-2.35f):V.zero; var pane=new Pane{t=s.Item(names[k],at),gear=world.Gear(q.gears[k]),home=at+sun+(side?new V(k*2.6f,0,0):new V(0,0,k*2.4f)),off=off[k]}; pane.t.localRotation=turn; pane.at=pane.home+pane.off[world.now.step[pane.gear]]; panes.Add(pane); }
        }
        foreach(var f in plan.foes) foes.Add((s.Item("Foe",new(f.x0,f.y,f.z)),world.FoeUp(foes.Count)?0:1,1));
        foreach(var e in plan.eyes) { var m=s.Sheet(new(-.5f,0,0),new(.5f,0,0),new(.12f,1,0),new(-.12f,1,0)); m.bounds=new Bounds(V.zero,V.one*500); eyes.Add((s.Item("Eye",new(e.x0,e.y,e.z)),s.Card("Beam",m,beamMat,r).transform)); }
        if(plan.rolls.Length>0) { roll=s.Item("Roll",V.zero); roll.gameObject.SetActive(false); }
        foreach(var p in plan.pins) { pins.Add(s.Item("Pin",new(p.x,p.y,p.z))); var line=s.Card("Fog thread",s.Square(1),s.Mark(new Color(.55f,.28f,.86f,.85f),null,.9f),r).transform; threads.Add(line); }
        for(int i=0;i<pins.Count;i++) pulled[i]=trip.pulled[i]?1:0;
    }
    Vector4 Rect(int i) { var b=world.blocks[i]; return new(b.x0,b.x1,b.y0,b.y1); }
    internal void Popped(float x) { foreach(var q in springs) if(Mathf.Abs((world.blocks[q.block].x0+world.blocks[q.block].x1)/2-x)<1.6f) { q.pop=.2f; q.speed=16; } }
    internal V Middle(int block) { var b=world.blocks[block]; return new((b.x0+b.x1)/2,(b.y0+b.y1)/2,(b.z0+b.z1)/2); }
    static float Ease(float a,float b,float r,float dt) => Mathf.Lerp(a,b,1-Mathf.Exp(-r*dt));

    /// fold 是現在壓得多平，who 是小熊的位置，warn 是被燈籠看到的程度。
    internal void Tick(float dt,float clock,V who,float fold)
    {
        var plan=trip.plan; bool flat=fold>.5f;
        // 影子：3D 只是布上一塊暗，2D 變成有金邊的地面。
        var ink=Dark; ink.a=Mathf.Lerp(.52f,1,fold); shadeMat.SetColor(Tint,ink); var gold=Rim; gold.a=fold*fold; rimMat.SetColor(Tint,gold);
        foreach(var q in shades)
        {
            foreach(int i in q.blocks) if(world.Live(i)) q.now=Vector4.Lerp(q.now,Rect(i),1-Mathf.Exp(-9*dt)); var n=q.now;
            q.body.localPosition=new((n.x+n.y)/2,(n.z+n.w)/2,q.z+.12f); q.body.localScale=new(n.y-n.x,n.w-n.z,1); q.rim.localPosition=new((n.x+n.y)/2,n.w-.05f,q.z+.10f); q.rim.localScale=new(n.y-n.x,.10f,1); q.body.gameObject.SetActive(!quiet); q.rim.gameObject.SetActive(!quiet);
        }
        foreach(var c in cats) c.Tick(dt,clock,fold,who);
        foreach(var q in springs)
        {
            q.speed+=((0-q.pop)*150-q.speed*9)*dt; q.pop=Mathf.Clamp(q.pop+q.speed*dt,0,2.6f); q.top.localPosition=new(q.top.localPosition.x,world.blocks[q.block].y0+q.pop,q.top.localPosition.z); q.fold.localScale=new(1,Mathf.Max(.02f,q.pop+.05f),1);
        }
        foreach(var c in cards)
        {
            bool gone=world.now.step[c.gear]!=0; if(gone && c.down<1) { c.speed+=dt*9; c.down+=c.speed*dt; if(c.down>=1) { c.down=1; if(c.speed>1) { c.speed*=-.22f; c.down=.999f; Slap?.Invoke(new(world.blocks[c.block].x0+3,world.blocks[c.block].y0,0)); } else c.speed=0; } } else if(!gone) c.down=c.speed=0;
            float lean=trip.body.pushing==c.block?.05f*Mathf.Sin(clock*50):0; c.t.localRotation=Quaternion.Euler(0,0,-90*Mathf.Clamp01(c.down+Mathf.Abs(lean)));
        }
        foreach(var q in lids)
        {
            q.open=Mathf.MoveTowards(q.open,world.now.step[q.gear],dt*1.1f); float k=Mathf.SmoothStep(0,1,q.open);
            if(q.stair) { q.t.gameObject.SetActive(k>.01f); q.t.localScale=new(Mathf.Max(.02f,k)*q.span,1,1); } else { q.t.gameObject.SetActive(k<.99f); q.t.localScale=new(1,Mathf.Max(.02f,1-k),1); q.t.localPosition=new(q.t.localPosition.x,world.blocks[q.block].y0+6.7f*k,0); }
        }
        for(int i=0;i<pedals.Count;i++) { var p=plan.pedals[i]; bool on=!trip.body.flat && trip.body.grounded && Mathf.Abs(who.x-p.x)<.75f && Mathf.Abs(who.z-p.z)<.75f; press[i]=Ease(press[i],on?1:0,18,dt); pedals[i].localScale=new(1,1-.6f*press[i],1); pedals[i].localRotation=Quaternion.Euler(0,clock*24,0); }
        if(lamp) { int k=world.now.step[world.Gear("lamp")]; lampAt=Ease(lampAt,k,6,dt); lamp.localPosition=new(33,-.1f,Mathf.Lerp(5.2f,7.4f,lampAt/2)); }
        foreach(var q in panes) { q.at=V.Lerp(q.at,q.home+q.off[world.now.step[q.gear]],1-Mathf.Exp(-7*dt)); q.t.localPosition=q.at+V.up*(1-fold)*.05f*Mathf.Sin(clock*1.6f+q.home.z+q.home.x); float s=1+(sealed_>=0 && plan.seals[sealed_].gears.Length>0 && seal<1 && seal>=0?.14f*Mathf.Sin(Mathf.PI*seal):0); q.t.localScale=V.one*s; }
        if(seal>=0) seal+=dt*1.6f;
        for(int i=0;i<foes.Count;i++)
        {
            var (t,down,side)=foes[i]; bool up=world.FoeUp(i); var f=plan.foes[i]; float x=world.FoeX(i); if(up) { down=0; if(Mathf.Abs(x-t.localPosition.x)>.001f) side=Mathf.Sign(x-t.localPosition.x); t.localPosition=new(x,f.y+.06f*Mathf.Abs(Mathf.Sin(clock*7)),f.z); } else down=Mathf.Min(1,down+dt*2.6f*(.3f+down));
            t.localRotation=Quaternion.Euler(90*down*down,0,up?4*Mathf.Sin(clock*7):0); foes[i]=(t,down,side);
        }
        for(int i=0;i<eyes.Count;i++)
        {
            var e=plan.eyes[i]; float x=world.EyeX(i), hot=Mathf.Clamp01(trip.seen/(FoldTrip.Seen*trip.patience)); var (eye,beam)=eyes[i]; eye.localPosition=new(x,e.y,e.z); eye.localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(clock*2)); beam.localPosition=new(x,-3,e.z+.3f); beam.localScale=new(e.w*2,e.y+4,1);
            beamMat.SetColor(Tint,Color.Lerp(new Color(1,.88f,.42f,Mathf.Lerp(.10f,.42f,fold)),new Color(1,.34f,.30f,.62f),hot));
        }
        if(roll)
        {
            rollShow=Mathf.MoveTowards(rollShow,trip.hunting?1:0,dt*(trip.hunting?3:.8f)); roll.gameObject.SetActive(rollShow>0); float ground=who.x>116?9.4f:4.6f; if(trip.hunting) roll.localPosition=new(trip.roll-2.2f,Ease(roll.localPosition.y<1?ground+2.7f:roll.localPosition.y,ground+2.7f,3,dt),0); else roll.localPosition+=new V(2.2f*dt,-14*dt*(1-rollShow),0);
            roll.localRotation=Quaternion.Euler(0,0,-roll.localPosition.x*21);
        }
        for(int i=0;i<pins.Count;i++)
        {
            pulled[i]=Mathf.MoveTowards(pulled[i],trip.pulled[i]?1:0,dt*1.6f); float k=pulled[i]; var p=plan.pins[i]; pins[i].gameObject.SetActive(k<1 && !quiet); pins[i].localPosition=new(p.x,p.y+.10f*Mathf.Sin(clock*2.4f+i)+k*3,p.z); pins[i].localRotation=Quaternion.Euler(0,k*720,0); pins[i].localScale=V.one*(1.25f*(1-k*k));
            V a=pins[i].localPosition, b=SideGateGame.Gate+new V(-3+i*3,3.2f+.4f*i,0), d=b-a; threads[i].gameObject.SetActive(k<=0 && !quiet); threads[i].localPosition=(a+b)/2; threads[i].localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg); threads[i].localScale=new(new Vector2(d.x,d.y).magnitude,.09f,1);
        }
    }
    internal System.Action<V> Slap;
}

/// 摺摺：平常蜷成一張貓形紙片打瞌睡，書頁一壓平就把身體伸得好長好長，讓你從背上走過去。
internal sealed class SideCat
{
    readonly Transform root, head, body, tail, front, back, curl, line; internal V from; internal float length, reach; float meow;
    internal SideCat(SideStage s,Transform parent,V at,float long_)
    {
        from=at; length=long_; root=s.Group("Cat",at,parent); body=s.Item("CatBody",V.zero,root); tail=s.Item("CatTail",V.zero,root); back=s.Item("CatPaw",V.zero,root); front=s.Item("CatPaw",V.zero,root); head=s.Item("CatHead",V.zero,root); line=s.Card("Cat back",s.Square(1),s.Mark(new Color(1,.80f,.30f,1),null,1.6f),root).transform; curl=s.Item("CatCurl",new(-.9f,0,0),root);
    }
    internal void Set(V at,float long_) { from=at; length=long_; root.localPosition=at; }
    internal bool Tick(float dt,float clock,float fold,V who,bool always=false)
    {
        bool near=always || who.x>from.x-9 && who.x<from.x+length+7; float want=near?Mathf.SmoothStep(0,1,(fold-.15f)/.8f):0; reach=Mathf.MoveTowards(reach,want,dt*4.5f); bool on=reach>.02f; float l=Mathf.Max(.5f,length*reach), hop=.03f*Mathf.Sin(clock*5);
        line.localPosition=new(l/2,-.05f,-.14f); line.localScale=new(l,.10f,1); foreach(var t in new[]{body,tail,back,front,head,line}) t.gameObject.SetActive(on); curl.gameObject.SetActive(!on); curl.localScale=new V(1,1+.05f*Mathf.Sin(clock*2.2f),1);
        if(!on) return false; body.localPosition=new(0,0,0); body.localScale=new(l,1,1); tail.localPosition=new(.05f,-.12f,.02f); tail.localRotation=Quaternion.Euler(0,0,8*Mathf.Sin(clock*4)); back.localPosition=new(.28f,.02f,-.03f); front.localPosition=new(l-.75f,.02f,-.03f); head.localPosition=new(l-.25f,-1.02f+hop,-.12f); head.localRotation=Quaternion.Euler(0,0,3*Mathf.Sin(clock*3)); return true;
    }
}
}
