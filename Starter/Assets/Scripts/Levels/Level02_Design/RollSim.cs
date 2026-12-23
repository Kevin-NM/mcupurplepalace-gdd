using System;
using System.Collections.Generic;
using System.Numerics;

namespace MingChuan.Level02_Design
{
    public enum RollNews { Pick, Bump, Bounce, Lose, Rescue, Stage, Gate, Won, Late, Land, Dash }
    public struct RollEvent { public RollNews what; public RollThing thing; public float power; public Vector3 at; }

    /// 一段開始時的樣子，時間到或中途離開都從這裡接回去。
    public sealed class RollSave { internal Vector3 pos; internal Quaternion rot; internal double volume; internal int stage,count,order; internal RollThing[] things; internal bool[] off; internal float left; public int Stage => stage; public float Size => (float)Math.Cbrt(volume); }

    /// 滾球的全部規則。單位是公尺與秒，固定每秒 120 步，畫面幾格都算出一樣的結果。
    public sealed class RollSim
    {
        public const float Step=1/120f; const int Shown=190; const float MaxSize=5.8f;
        public static readonly float[] Gain={.118f,.124f,.117f}, Limit={150,170,170}, Begin={.040f,0,0};
        /// 自由模式的調整。全部是 1 就是一般遊玩。grow 長大、rush 衝刺間隔、limit 時間、calm 時間停住。
        public float grow=1, rush=1, limit=1; public bool calm;
        public readonly RollWorld world; public readonly List<RollEvent> news=new();
        public Vector3 pos,was,vel; public Quaternion rot=Quaternion.Identity,rotWas=Quaternion.Identity; public float radius,lift,left; public double volume; public int stage,count; public bool won,late,grounded,frozen;
        public float dash,dashWait,stun; public Vector3 push; public float Size => radius*2; public float Goal => world.data.goals[stage]; public bool Open => (float)Math.Cbrt(volume)>=Goal;
        public readonly List<RollThing> stuck=new(); readonly List<RollThing> near=new(), movers=new(), falling=new(); readonly List<RollSolid> close=new();
        float rest,scan,liftSpeed,bumpWait,squeezed,trapClock,crumbClock,pressed; int order; Vector3 trapFrom; readonly List<RollThing> big=new(), small=new(); float pocketClock; Vector3 pocketFrom; readonly HashSet<(int,int)> pocket=new(); readonly Queue<(int,int)> edge=new(); readonly List<Vector3> crumbs=new();
        Vector3 hopFrom,hopTo; float hop=-1; public bool Hopping => hop>=0; public int rescues,bounces; readonly Random dice;
        public RollSim(RollWorld w,int seed=2) { world=w; dice=new Random(seed); Reset(); }

        public void Reset()
        {
            foreach(var t in world.things) { t.state=RollState.Down; t.pos=t.home; t.yaw=t.homeYaw; t.leg=0; t.wait=t.alarm=t.jolt=0; }
            foreach(var s in world.solids) s.off=false;
            volume=Math.Pow(Begin[0],3); radius=lift=Begin[0]/2; var p=world.data.start; pos=was=new(p[0],p[1]+radius,p[2]); vel=default; rot=rotWas=Quaternion.Identity; stage=count=order=0; left=Limit[0]*limit; stuck.Clear(); falling.Clear(); Settle();
        }
        void Settle()
        {
            movers.Clear(); foreach(var t in world.things) if(t.path!=null) movers.Add(t); crumbs.Clear(); crumbs.Add(pos); won=late=false; dash=dashWait=stun=liftSpeed=bumpWait=squeezed=trapClock=pressed=0; hop=-1; scan=0; rest=0; trapFrom=pos; news.Clear(); push=default; near.Clear(); close.Clear();
        }
        public RollSave Save()
        {
            var s=new RollSave{pos=pos,rot=rot,volume=volume,stage=stage,count=count,order=order,left=Limit[stage]*limit,things=new RollThing[world.things.Length],off=new bool[world.solids.Length]};
            for(int i=0;i<s.things.Length;i++) { var t=world.things[i]; s.things[i]=new RollThing{state=t.state==RollState.Falling?RollState.Down:t.state,pos=t.state==RollState.Falling?t.to:t.pos,yaw=t.yaw,leg=t.leg,dir=t.dir,rise=t.rise,reach=t.reach,turn=t.turn,order=t.order}; }
            for(int i=0;i<s.off.Length;i++) s.off[i]=world.solids[i].off; return s;
        }
        public void Load(RollSave s)
        {
            pos=was=s.pos; rot=rotWas=s.rot; vel=default; volume=s.volume; stage=s.stage; count=s.count; order=s.order; left=s.left; radius=lift=(float)Math.Cbrt(volume)/2; stuck.Clear(); falling.Clear();
            for(int i=0;i<s.things.Length;i++) { var t=world.things[i]; var q=s.things[i]; t.state=q.state; t.pos=q.pos; t.yaw=q.yaw; t.leg=q.leg; t.dir=q.dir; t.rise=q.rise; t.reach=q.reach; t.turn=q.turn; t.order=q.order; t.wait=t.alarm=t.jolt=0; if(t.state==RollState.Stuck) stuck.Add(t); }
            stuck.Sort((a,b)=>a.order-b.order); for(int i=0;i<s.off.Length;i++) world.solids[i].off=s.off[i]; Settle();
        }

        // ---------------------------------------------------------------- 手感：速度、重力都跟著球的大小走，每個尺度看起來一樣重
        public static float Pace(float size) => 3.42f*MathF.Pow(MathF.Max(size,.02f),.667f);
        public static float Gravity(float size) { float v=Pace(size); return v*v/(1.2f*size); }

        /// move 是世界方向（x、z），長度最多 1。
        public void Advance(float dt,Vector2 move,bool dashNow)
        {
            if(float.IsNaN(move.X+move.Y)) move=default; if(move.LengthSquared()>1) move=Vector2.Normalize(move); push=new(move.X,0,move.Y);
            if(dashNow && dashWait<=0 && push.LengthSquared()>.04f && hop<0 && !frozen) { dash=.55f; dashWait=2.4f*rush; vel+=Vector3.Normalize(push)*Pace(Size)*.55f; news.Add(new RollEvent{what=RollNews.Dash,at=pos}); }
            rest=MathF.Min(rest+dt,.14f); while(rest>=Step) { rest-=Step; Tick(); }
        }
        public float Blend => Math.Clamp(rest/Step,0,1);

        void Tick()
        {
            was=pos; rotWas=rot; if(frozen) return;
            if(!won && !late && !calm) { left-=Step; if(left<=0) { left=0; late=true; news.Add(new RollEvent{what=RollNews.Late}); } }
            dash=MathF.Max(0,dash-Step); dashWait=MathF.Max(0,dashWait-Step); stun=MathF.Max(0,stun-Step); bumpWait=MathF.Max(0,bumpWait-Step);
            Walkers(); Drops(); if(hop>=0) { Hop(); return; }
            // 球慢慢長到該有的大小；被夾住時先不長
            float goal=MathF.Min(MaxSize,(float)Math.Cbrt(volume))*.5f; if(squeezed<=0 || goal<radius) radius+=Math.Clamp(goal-radius,-radius*.8f*Step,radius*.45f*Step);
            if((scan-=Step)<=0) { scan=.1f; Look(); }
            float top=Pace(Size)*(dash>0?1.65f:1), g=Gravity(Size); bool drive=push.LengthSquared()>.0025f && !late; var flat=new Vector3(vel.X,0,vel.Z);
            var want=drive?push*top:default; float grip=(drive?Vector3.Dot(flat,push)<0?2.6f:1.75f:.95f)*Pace(Size)*(grounded?1:.35f)*(stun>0?.12f:1); var d=want-flat; float l=d.Length(); if(l>1e-6f) vel+=d*MathF.Min(1,grip*Step/l);
            vel.Y-=g*Step; float cap=top*2.6f; if(vel.LengthSquared()>cap*cap) vel*=cap/vel.Length();
            Support(); pos+=vel*Step; grounded=false; Collide(); Turn(pos-was); Watch(drive);
        }

        // ---------------------------------------------------------------- 碰撞
        void Look()
        {
            near.Clear(); close.Clear(); float far=radius*1.5f+Pace(Size)*.35f; foreach(var t in world.things) if(t.state==RollState.Down) { float r=far+t.bound; if((t.pos-pos).LengthSquared()<r*r) near.Add(t); }
            foreach(var s in world.solids) { float r=far+s.bound; if(!s.off && (s.box.c-pos).LengthSquared()<r*r) close.Add(s); }
        }

        /// 黏在外面的長東西輪到底下時會把球撐高，這就是顛簸。
        void Support()
        {
            var down=Vector3.Transform(-Vector3.UnitY,Quaternion.Conjugate(rot)); float h=radius;
            for(int i=Math.Max(0,stuck.Count-90);i<stuck.Count;i++) { var t=stuck[i]; if(t.rise+t.reach<radius*.05f) continue; if(Vector3.Dot(t.dir,down)<.2f) continue; h=MathF.Max(h,StuckBox(t).Reach(down)); }
            h=MathF.Min(h,radius*1.20f); float k=h>lift?900:420; liftSpeed+=((h-lift)*k-liftSpeed*2*MathF.Sqrt(k)*.9f)*Step; lift=Math.Clamp(lift+liftSpeed*Step,radius*.96f,radius*1.22f);
        }
        /// 黏在球上的東西，用球自己的座標（原點在球心）。
        public RollBox StuckBox(RollThing t) => RollBox.Make(t.dir*(radius*.93f+t.rise),t.Half,t.turn);

        void Collide()
        {
            float worst=0; Vector3 first=default; bool pinched=false; float speed=vel.Length();
            for(int pass=0;pass<4;pass++)
            {
                worst=0; bool any=false;
                foreach(var s in close)
                {
                    if(s.off || !s.box.Touch(pos,lift,out var n,out float deep)) continue; if(n.Y<.6f) { deep-=lift-radius; if(deep<=0) continue; }
                    any=true; Push(n,deep,s.wall||n.Y<.6f?.18f:0,pass==0?speed:0); if(n.Y<.5f) Pinch(n,ref first,ref pinched); worst=MathF.Max(worst,deep);
                }
                float m=world.Mound(pos.X,pos.Z,out var up); if(m>-1 && pos.Y-lift*up.Y<m) { float deep=(m-pos.Y)*up.Y+lift; if(deep>0) { any=true; Push(up,deep,0,pass==0?speed:0); } }
                for(int i=0;i<near.Count;i++)
                {
                    var t=near[i]; if(t.state!=RollState.Down) continue; float r=lift*1.05f+t.bound; if((t.pos-pos).LengthSquared()>r*r) continue;
                    for(int b=0;b<t.kind.boxes.Length;b++)
                    {
                        bool floor=t.index==world.data.desk; if(!RollWorld.BoxOf(t,b).Touch(pos,floor?lift:Size>=t.Need?MathF.Max(lift,radius)*1.04f:radius*1.02f,out var n,out float deep)) continue; if(floor && n.Y<.6f) { deep-=lift-radius; if(deep<=0) continue; }
                        if(Size>=t.Need) { if(t.index==world.data.sculpture) Win(t); else Take(t); break; }
                        any=true; t.wait=MathF.Max(t.wait,.5f); Knock(t,n,pass==0); Push(n,deep*(t.path!=null?.5f:1),0,0); if(n.Y<.5f) Pinch(n,ref first,ref pinched); worst=MathF.Max(worst,deep);
                    }
                }
                if(!any || worst<radius*.004f) break;
            }
            if(pinched && worst>radius*.02f) squeezed+=Step*2; else squeezed=MathF.Max(0,squeezed-Step);
        }
        static void Pinch(Vector3 n,ref Vector3 first,ref bool pinched) { if(first==default) first=n; else if(Vector3.Dot(first,n)<-.35f) pinched=true; }
        void Push(Vector3 n,float deep,float bounce,float hit)
        {
            pos+=n*deep; float v=Vector3.Dot(vel,n); if(n.Y>.6f) { if(!grounded && hit>0 && v<-Pace(Size)*.55f) news.Add(new RollEvent{what=RollNews.Land,power=Math.Clamp(-v/Pace(Size),0,2),at=pos-n*radius}); grounded=true; }
            if(v<0) vel-=n*v*(1+(-v>Pace(Size)*.35f?bounce:0));
            if(hit>0 && n.Y<.5f && -v>Pace(Size)*.45f && bumpWait<=0) { bumpWait=.35f; news.Add(new RollEvent{what=RollNews.Bump,power=-v/Pace(Size),at=pos-n*radius}); }
        }

        /// 撞到還太大的東西：彈開、抖一下，撞得重會掉幾件。
        void Knock(RollThing t,Vector3 n,bool first)
        {
            float pace=Pace(Size),v=-Vector3.Dot(vel,n); if(n.Y>.7f || !first) return; if(t.index==world.data.desk && stage==0) return; pressed+=Step*2.5f;
            if(v<pace*.38f || bumpWait>0) { if(pressed>1.1f && bumpWait<=0) { pressed=0; bumpWait=1.4f; news.Add(new RollEvent{what=RollNews.Bounce,thing=t,power=.2f,at=pos-n*radius}); } return; }
            float power=Math.Clamp(v/pace,0,1.8f); var side=new Vector3(n.X,0,n.Z); side=side.LengthSquared()>1e-6f?Vector3.Normalize(side):Vector3.UnitX;
            vel+=side*(v+pace*(.42f+.30f*power)); vel.Y=MathF.Max(vel.Y,pace*(.16f+.12f*power)); stun=.22f+.10f*power; bumpWait=.55f; pressed=0; bounces++; t.jolt=1;
            news.Add(new RollEvent{what=RollNews.Bounce,thing=t,power=power,at=pos-n*radius}); if(power>.78f) Shed(side,power>1.2f?4:2);
        }

        // ---------------------------------------------------------------- 黏上、掉落
        void Take(RollThing t)
        {
            pocketClock=0; pocketFrom=pos; Bond(t); double n=t.Need; volume+=Gain[Math.Min(2,stage)]*grow*n*n*n*Math.Min(1,1.15*n/Math.Max(.01,Size)+.25); count++; news.Add(new RollEvent{what=RollNews.Pick,thing=t,power=t.Need/Size,at=pos+Vector3.Transform(t.dir,rot)*radius});
            foreach(var o in world.things) if(o.on==t.index && o.state==RollState.Down) { if(o.Need<=Size*1.3f) Take(o); else o.state=RollState.Gone; }
            if(t.index==world.data.desk) { foreach(var o in world.things) if(o.stage==0 && o.state==RollState.Down) { o.state=RollState.Gone; count++; } Off("desk"); Off("ramp"); }
            if(t.index==world.data.ramp) Off("ramp");
        }
        void Off(string group) { foreach(var s in world.solids) if(s.group==group) s.off=true; scan=0; }

        void Bond(RollThing t)
        {
            float a=t.yaw*(MathF.PI/180); var q=Quaternion.CreateFromAxisAngle(Vector3.UnitY,a); var mid=t.pos+Vector3.Transform(t.Center,q); var d=mid-pos; float l=d.Length(); d=l>radius*.05f?d/l:-Vector3.UnitY; var h=t.Half;
            // 太長的東西順著球面躺下來，只留一點翹出去
            int k=h.X>=h.Y && h.X>=h.Z?0:h.Y>=h.Z?1:2; float big=k==0?h.X:k==1?h.Y:h.Z; var axis=Vector3.Transform(k==0?Vector3.UnitX:k==1?Vector3.UnitY:Vector3.UnitZ,q); float up=Vector3.Dot(axis,d);
            if(big>radius*.30f && MathF.Abs(up)>.18f) { var to=axis-d*(up-.18f*MathF.Sign(up)); if(to.LengthSquared()>1e-5f) q=Between(axis,Vector3.Normalize(to))*q; }
            var b=RollBox.Make(default,h,q); float e=b.Reach(d); t.reach=e; t.rise=MathF.Min(e*.42f,radius*.30f); var back=Quaternion.Conjugate(rot); t.dir=Vector3.Normalize(Vector3.Transform(d,back)); t.turn=Quaternion.Normalize(back*q); t.state=RollState.Stuck; t.order=++order; stuck.Add(t);
            if(stuck.Count>Shown) { int worst=0; float least=9e9f; for(int i=0;i<stuck.Count/2;i++) { float s=stuck[i].size*(1+i*.004f); if(s<least) { least=s; worst=i; } } stuck[worst].state=RollState.Buried; stuck.RemoveAt(worst); }
        }
        static Quaternion Between(Vector3 a,Vector3 b) { float d=Vector3.Dot(a,b); if(d>.99999f) return Quaternion.Identity; var c=Vector3.Cross(a,b); if(c.LengthSquared()<1e-8f) return Quaternion.Identity; return Quaternion.CreateFromAxisAngle(Vector3.Normalize(c),MathF.Acos(Math.Clamp(d,-1,1))); }

        void Shed(Vector3 side,int many)
        {
            double floor=Math.Pow(stage==0?Begin[0]:world.data.goals[stage-1]*.98,3); int gone=0;
            for(int i=stuck.Count-1;i>=0 && gone<many && i>stuck.Count-26;i--)
            {
                var t=stuck[i]; if(t.Need>Size*.92f || t.path!=null || t.index==world.data.desk || t.index==world.data.ramp) continue; double back=Gain[Math.Min(2,stage)]*grow*Math.Pow(t.Need,3); if(volume-back<floor) continue;
                float turn=(float)(dice.NextDouble()*2.2-1.1),far=radius*(2.2f+1.6f*(float)dice.NextDouble()); var go=new Vector3(side.X*MathF.Cos(turn)-side.Z*MathF.Sin(turn),0,side.X*MathF.Sin(turn)+side.Z*MathF.Cos(turn)); var to=pos+go*far; if(!Ground(to,t,out to)) continue;
                volume-=back; count--; gone++; stuck.RemoveAt(i); t.from=pos+Vector3.Transform(t.dir,rot)*radius; t.to=to; t.fly=0; t.state=RollState.Falling; t.yaw=(float)dice.NextDouble()*360; t.on=-1; falling.Add(t);
            }
            if(gone>0) news.Add(new RollEvent{what=RollNews.Lose,power=gone,at=pos});
        }
        /// 掉下來的位置要在同一塊地上、不在牆或別的東西裡面。
        bool Ground(Vector3 p,RollThing t,out Vector3 foot)
        {
            foot=p; float r=MathF.Min(t.size,radius); float floor=Floor(p.X,p.Z,pos.Y+radius); if(floor<pos.Y-radius*2.2f) return false; foot=new(p.X,floor,p.Z); var c=foot+Vector3.UnitY*(r+.002f);
            foreach(var s in world.solids) if(!s.off && s.box.Touch(c,r*.9f,out var n,out _) && n.Y<.6f) return false;
            foreach(var o in world.things) if(o.state==RollState.Down && (o.pos-foot).LengthSquared()<(o.bound+r)*(o.bound+r)) for(int b=0;b<o.kind.boxes.Length;b++) if(RollWorld.BoxOf(o,b).Touch(c,r*.8f,out _,out _)) return false;
            return true;
        }
        /// 從 top 往下看到的地面高度。
        public float Floor(float x,float z,float top)
        {
            float best=-9; foreach(var s in world.solids)
            {
                if(s.off || s.wall || s.box.ay.Y<.5f) continue; var b=s.box; var p=b.c+b.ay*b.h.Y; float y=p.Y-((x-p.X)*b.ay.X+(z-p.Z)*b.ay.Z)/b.ay.Y; var d=new Vector3(x,y,z)-b.c;
                if(MathF.Abs(Vector3.Dot(d,b.ax))<=b.h.X && MathF.Abs(Vector3.Dot(d,b.az))<=b.h.Z && y<=top && y>best) best=y;
            }
            if(!Gone(world.data.desk)) for(int i=4;i<world.things[world.data.desk].kind.boxes.Length;i++) { var b=RollWorld.BoxOf(world.things[world.data.desk],i); float y=b.c.Y+b.h.Y; if(MathF.Abs(x-b.c.X)<=b.h.X && MathF.Abs(z-b.c.Z)<=b.h.Z && y<=top && y>best) best=y; }
            float m=world.Mound(x,z,out _); return m<=top?MathF.Max(best,m):best;
        }
        bool Gone(int i) => world.things[i].state!=RollState.Down;

        void Drops()
        {
            for(int i=falling.Count-1;i>=0;i--) { var t=falling[i]; t.fly+=Step/.55f; if(t.fly<1) { t.pos=Vector3.Lerp(t.from,t.to,t.fly)+Vector3.UnitY*(radius*1.5f*4*t.fly*(1-t.fly)); continue; } t.pos=t.to; t.state=RollState.Down; falling.RemoveAt(i); scan=0; }
        }

        // ---------------------------------------------------------------- 會動的東西沿著路線走，被球擋住就停，會怕的看到大球就跑
        void Walkers()
        {
            foreach(var t in movers)
            {
                if(t.state!=RollState.Down) continue; if(t.wait>0) { t.wait-=Step; continue; } bool scared=t.flee && Size>=t.Need && (t.pos-pos).LengthSquared()<MathF.Pow(Size*2.6f+1,2); if(scared) { if(t.alarm<=0) t.alarm=1; } else t.alarm=MathF.Max(0,t.alarm-Step*.5f);
                var to=t.path[t.leg]; var d=to-t.pos; d.Y=0; float l=d.Length(),go=t.speed*(scared?2.1f:1)*Step; if(l<=go) { t.leg=(t.leg+1)%t.path.Length; continue; } d/=l; t.pos+=d*go; t.pos.Y=t.stage==0?t.home.Y:MathF.Max(0,world.Mound(t.pos.X,t.pos.Z,out _));
                float yaw=MathF.Atan2(-d.X,-d.Z)*180/MathF.PI,turn=((yaw-t.yaw)%360+540)%360-180; t.yaw+=Math.Clamp(turn,-300*Step,300*Step);
            }
        }

        void Turn(Vector3 moved)
        {
            moved.Y=0; float l=moved.Length(); if(l<1e-8f) return; var axis=Vector3.Cross(Vector3.UnitY,moved/l); rot=Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis,l/MathF.Max(radius,.001f))*rot);
        }

        // ---------------------------------------------------------------- 分段、脫困
        void Win(RollThing t) { if(won) return; won=true; news.Add(new RollEvent{what=RollNews.Won,thing=t,at=pos}); }

        void Watch(bool drive)
        {
            if(!(pos.X+pos.Y+pos.Z+vel.X+vel.Y+vel.Z<1e9f && pos.X+pos.Y+pos.Z+vel.X+vel.Y+vel.Z>-1e9f)) { pos=was=crumbs[^1]; vel=default; rot=Quaternion.Identity; radius=(float)Math.Cbrt(volume)/2; lift=radius; liftSpeed=0; Rescue(); return; }
            foreach(var t in near) if(t.jolt>0) t.jolt=MathF.Max(0,t.jolt-Step*1.4f);
            if(stage==0 && pos.Y<.42f+radius*.5f && pos.Z>-2.6f && grounded) Next(1);
            if(stage==1) { bool open=Size>=world.data.goals[1]; foreach(var s in world.solids) if(s.group=="door" && s.off!=open) { s.off=open; scan=0; if(open) news.Add(new RollEvent{what=RollNews.Gate}); } if(pos.Z>10.4f+radius*1.15f) { foreach(var s in world.solids) if(s.group=="door") s.off=false; scan=0; Next(2); } }
            pressed=MathF.Max(0,pressed-Step);
            if(pos.Y<-1.2f || MathF.Abs(pos.X)>34 || pos.Z<-12 || pos.Z>72) { Rescue(); return; }
            // 每隔一小段路記下一個四周都空的位置
            if((crumbClock-=Step)<=0 && grounded && squeezed<=0) { crumbClock=.35f; if((pos-crumbs[^1]).LengthSquared()>radius*radius*2 && Clear(pos,radius*1.18f)) { crumbs.Add(pos); if(crumbs.Count>60) crumbs.RemoveAt(0); } }
            // 夾住超過一秒，或一直推卻四面都走不動，就跳出來
            if(squeezed>1.6f) { Rescue(); return; }
            if(!drive) { trapClock=0; trapFrom=pos; return; }
            // 推了八秒什麼都沒撿到：把走得到的範圍攤開來看，如果是圍起來的一小塊又沒東西可撿，也算困住
            if((pos-pocketFrom).LengthSquared()>radius*radius*400) { pocketFrom=pos; pocketClock=0; }      // 跑得遠就不可能被圍住，不必算
            pocketClock+=Step; if(pocketClock>8) { pocketClock=3; if(Pocketed()) { Rescue(true); return; } }
            trapClock+=Step; if((pos-trapFrom).LengthSquared()>radius*radius*.36f) { trapClock=0; trapFrom=pos; } else if(trapClock>1.3f) { trapClock=.5f; if(Caged()) Rescue(); }
        }
        void Next(int s) { stage=s; left=Limit[s]*limit; crumbs.Clear(); crumbs.Add(pos); news.Add(new RollEvent{what=RollNews.Stage,power=s}); }

        bool Clear(Vector3 p,float r) => Clear(p,r,world.things);
        bool Clear(Vector3 p,float r,IReadOnlyList<RollThing> among)
        {
            foreach(var s in world.solids) if(!s.off && (s.box.c-p).LengthSquared()<(s.bound+r)*(s.bound+r) && s.box.Touch(p,r,out var n,out _) && n.Y<.55f) return false;
            foreach(var t in among) if(t.state==RollState.Down && t.Need>Size && (t.pos-p).LengthSquared()<(t.bound+r)*(t.bound+r)) for(int b=0;b<t.kind.boxes.Length;b++) if(RollWorld.BoxOf(t,b).Touch(p,r,out var n,out _) && n.Y<.8f) return false;
            return true;
        }
        bool Caged() { for(int i=0;i<16;i++) { float a=i*MathF.PI/8; var p=pos+new Vector3(MathF.Cos(a),.12f,MathF.Sin(a))*radius*.75f; if(Clear(p,radius*.96f)) return false; } return true; }

        /// 從球的位置往外一格一格走；走得到的範圍不大，而且碰不到任何撿得起來的東西。
        bool Pocketed()
        {
            float g=radius*.6f; pocket.Clear(); edge.Clear(); edge.Enqueue((0,0)); pocket.Add((0,0)); big.Clear(); small.Clear(); float reach=radius*26; foreach(var t in world.things) if(t.state==RollState.Down && t.stage==stage && (t.pos-pos).LengthSquared()<(reach+t.bound)*(reach+t.bound)) (t.Need>Size?big:small).Add(t);
            while(edge.Count>0)
            {
                var (x,z)=edge.Dequeue(); if(pocket.Count>1100) return false; var here=pos+new Vector3(x*g,0,z*g); foreach(var t in small) if((t.pos-here).LengthSquared()<(t.bound+radius)*(t.bound+radius)) for(int b=0;b<t.kind.boxes.Length;b++) if(RollWorld.BoxOf(t,b).Touch(here,radius,out _,out _)) return false;
                for(int k=0;k<4;k++) { var c=(x+(k==0?1:k==1?-1:0),z+(k==2?1:k==3?-1:0)); if(pocket.Contains(c)) continue; if(!Clear(pos+new Vector3(c.Item1*g,radius*.06f,c.Item2*g),radius*1.03f,big)) continue; pocket.Add(c); edge.Enqueue(c); }
            }
            return true;
        }
        bool InPocket(Vector3 p) { float g=radius*.6f; return pocket.Contains(((int)MathF.Round((p.X-pos.X)/g),(int)MathF.Round((p.Z-pos.Z)/g))); }

        public void Rescue(bool boxed=false)
        {
            if(hop>=0) return; rescues++; squeezed=0; trapClock=pocketClock=0; if(!boxed) pocket.Clear(); float r=radius*1.10f; Vector3? spot=null;
            for(int i=crumbs.Count-1;i>=0 && spot==null;i--) if((crumbs[i]-pos).LengthSquared()>radius*radius*.5f && !InPocket(crumbs[i]) && Stand(crumbs[i],r,out var p)) spot=p;
            for(float d=radius*1.5f;spot==null && d<radius*40;d*=1.25f) for(int k=0;k<16 && spot==null;k++) { float a=k*MathF.PI/8+d; var c=crumbs[^1]+new Vector3(MathF.Cos(a)*d,0,MathF.Sin(a)*d); if(!InPocket(c) && Stand(c,r,out var p)) spot=p; }
            hopFrom=pos; hopTo=spot??Home(); hop=0; vel=default; news.Add(new RollEvent{what=RollNews.Rescue,at=pos});
        }
        Vector3 Home() { var p=stage==0?new Vector3(world.data.start[0],world.data.start[1],world.data.start[2]):stage==1?new Vector3(-2.5f,0,-1):new Vector3(0,0,13); return p+Vector3.UnitY*radius; }
        /// 這個位置站不站得住。在工作室脫困時只看地面，不會跳回桌上。
        bool Stand(Vector3 p,float r,out Vector3 at)
        {
            at=p; if(stage==0 && (p.X<-3.9f+radius || p.X>-1.1f-radius || p.Z<-5.95f+radius || p.Z>-4.45f-radius)) return false; if(stage==1 && (MathF.Abs(p.X)>9-radius || p.Z<-8+radius || p.Z>10-radius)) return false; if(stage==2 && (MathF.Abs(p.X)>26-radius || p.Z<10.4f+radius || p.Z>63-radius)) return false;
            float f=Floor(p.X,p.Z,stage==0?1.2f:stage==1?.5f:MathF.Max(1.3f,p.Y)); if(f<-1 || stage==0 && f<.7f) return false; at=new(p.X,f+radius*1.01f,p.Z); return Clear(at,r);
        }
        void Hop()
        {
            hop+=Step/.62f; float t=MathF.Min(1,hop); pos=Vector3.Lerp(hopFrom,hopTo,t)+Vector3.UnitY*(4*t*(1-t)*radius*2.4f); Turn((hopTo-hopFrom)*Step); if(hop<1) return; hop=-1; pos=hopTo; vel=default; lift=radius; liftSpeed=0; grounded=true; trapFrom=pos; scan=0; news.Add(new RollEvent{what=RollNews.Land,power=.8f,at=pos-Vector3.UnitY*radius});
        }
    }
}
