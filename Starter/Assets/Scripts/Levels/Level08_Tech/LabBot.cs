using UnityEngine;

namespace MingChuan.Level08_Tech
{
internal enum Kind { Push, Spin, Ram, Core }
internal enum Mode { Parked, Roam, Dizzy, Notice, Charge, Stunned, Hooked, Escape, Off, Fixed, Gather }
internal enum Act { Run, Warn, Surge, Tired, Stagger }

/// 三台被紫電池弄壞的玩具機器人。拔河時牠們會掙扎：亂跑、暴衝、喘氣，各有各的脾氣。
internal sealed class LabBot : MonoBehaviour
{
    internal Kind kind;
    internal Mode mode=Mode.Parked;
    internal Act act;
    internal Vector3 pos, vel, heading, home;
    internal float yaw, force, actTime, modeTime, spin, progress, strain;
    internal int notch, side=1;
    internal Transform cell, root, body;
    internal Vector3 socket, axis;
    internal bool infected=true, cellIn=true;
    internal string title;
    Transform head, extraA, extraB, extraC, brush, plow, axleF, axleB, armL, armR, tray, tracks, eyeCard;
    Material eyes;
    TechLab lab;
    float blink, bob, lean, shake, roll, cellOut, faceKick, wheel;
    int face=0, faceHold=-1;
    internal float radius => kind==Kind.Ram?.78f:kind==Kind.Spin?.74f:.62f;
    internal bool Hooked => mode==Mode.Hooked;

    internal void Build(TechLab stage,Kind k)
    {
        lab=stage; kind=k;
        root=stage.Group(k+" bot",Vector3.zero);
        transform.SetParent(root,false);
        switch(k)
        {
            case Kind.Push:
                title="阿推";
                tracks=stage.Take("Push_Tracks",root); body=stage.Take("Push_Body",root); head=stage.Take("Push_Head",body);
                armL=stage.Take("Push_ArmL",body); armR=stage.Take("Push_ArmR",body); tray=stage.Take("Push_Tray",body);
                socket=new(0,.36f,-.335f); axis=new Vector3(0,.28f,-1).normalized;
                Face(head,new(0,.27f,.335f),.52f,.37f);
                break;
            case Kind.Spin:
                title="轉轉";
                brush=stage.Take("Spin_Brush",root); body=stage.Take("Spin_Body",root); head=stage.Take("Spin_Head",body);
                socket=new(0,.405f,-.36f); axis=new Vector3(0,.80f,-.62f).normalized;
                Face(head,new(0,.34f,.255f),.36f,.22f);
                break;
            case Kind.Ram:
                title="衝衝";
                axleF=stage.Take("Ram_AxleF",root); axleB=stage.Take("Ram_AxleB",root); body=stage.Take("Ram_Body",root); head=stage.Take("Ram_Head",body); plow=stage.Take("Ram_Plow",body);
                socket=new(0,.34f,-.645f); axis=new Vector3(0,.22f,-1).normalized;
                Face(head,new(0,.23f,.36f),.56f,.29f);
                break;
        }
        rest=body.localPosition;
        headRest=head.localPosition;
    }
    Vector3 rest, headRest;

    void Face(Transform parent,Vector3 p,float w,float h)
    {
        eyes=lab.Glow(8,new Color(1.2f,.4f,1.5f),lab.faces[0]);
        eyeCard=lab.Card("Eyes",lab.Sheet(new(w/2,-h/2,0),new(-w/2,-h/2,0),new(-w/2,h/2,0),new(w/2,h/2,0)),eyes,parent).transform;
        eyeCard.localPosition=p;
    }

    /// 插好一顆電池：紫的會害牠發瘋，金的讓牠醒過來。
    internal void Plug(Transform c,bool good)
    {
        cell=c;
        c.SetParent(body,false);
        c.localScale=Vector3.one;
        cellIn=true; infected=!good; cellOut=0;
        progress=0; notch=0; strain=0;
        Seat(0);
    }

    void Seat(float out_)
    {
        if(!cell || !cellIn) return;
        var up=Vector3.up-Vector3.Dot(Vector3.up,axis)*axis;
        cell.localPosition=socket+axis*(out_-.02f);
        cell.localRotation=Quaternion.LookRotation(-up.normalized,axis);
    }

    /// 磁束要抓的位置：電池尾端。
    internal Vector3 Grip => cell ? cell.position+cell.up*.42f*cell.lossyScale.y : body.position;
    internal Vector3 Back => Quaternion.Euler(0,yaw,0)*Vector3.back;

    internal void Place(Vector3 p,float facing)
    {
        pos=p; yaw=facing; vel=Vector3.zero; home=p;
        root.localPosition=pos; root.localRotation=Quaternion.Euler(0,yaw,0);
    }

    internal void Set(Mode m) { mode=m; modeTime=0; }

    internal void Show(int f,float seconds=0) { face=f; faceHold=seconds>0?f:-1; faceKick=seconds; }

    /// 鉤住時每幀決定牠想往哪裡跑、用多大力。n 是玩家指向牠的方向。
    internal void Drive(Vector3 n,float dt,bool boss)
    {
        actTime-=dt;
        if(actTime<=0) Next(boss);
        Vector3 t=Vector3.Cross(Vector3.up,n);
        float angle=kind switch { Kind.Spin => 68, Kind.Ram => 18, Kind.Core => 0, _ => 32 };
        if(act==Act.Run && kind==Kind.Spin && actTime<.45f) angle=8;  // 換邊前會先頓一下
        Vector3 want=Quaternion.AngleAxis(angle*side,Vector3.up)*n;
        if(kind==Kind.Core) want=(n+t*side*(boss?swing:0)).normalized;
        // 撞到牆就換一邊跑。
        Vector3 probe=pos+want*1.1f;
        if(kind!=Kind.Core && lab.Collide(ref probe,radius)>=0 && act!=Act.Stagger) { side=-side; want=Quaternion.AngleAxis(Mathf.Max(angle,55)*side,Vector3.up)*n; }
        heading=Vector3.Slerp(heading.sqrMagnitude>.1f?heading:want,want,1-Mathf.Exp(-6*dt)).normalized;
        float base_=kind switch { Kind.Push => 12.5f, Kind.Spin => 13.5f, Kind.Ram => 15, _ => 15 };
        float surge=kind switch { Kind.Push => 27, Kind.Spin => 27, Kind.Ram => 29, _ => 30 };
        force=act switch { Act.Run => base_, Act.Warn => base_*.55f, Act.Surge => surge, Act.Tired => 3.5f, _ => 0 };
        Show(act==Act.Surge?4:act==Act.Warn?2:act==Act.Tired?5:act==Act.Stagger?7:strain>.5f?3:2);
    }
    internal float swing;

    void Next(bool boss)
    {
        // 跑、預告、暴衝、再跑、喘氣，順序帶一點隨機。
        switch(act)
        {
            case Act.Run:
                if(kind==Kind.Spin && Random.value<.55f) { side=-side; actTime=Random.Range(1.3f,2.0f); return; }
                act=cycle++%2==0?Act.Warn:Act.Tired;
                actTime=act==Act.Warn?.55f:Random.Range(1.5f,1.9f);
                break;
            case Act.Warn: act=Act.Surge; actTime=kind==Kind.Ram?1.05f:.9f; break;
            // 第一段被拔出來時會發火暴衝一次，之後才喘氣：一路硬拉到底一定會撞上暴衝。
            case Act.Stagger when notch==1 && kind!=Kind.Core: act=Act.Warn; actTime=.55f; cycle=1; break;
            case Act.Surge: act=Act.Run; actTime=Random.Range(1.4f,2.2f); if(Random.value<.5f) side=-side; break;
            default: act=Act.Run; actTime=Random.Range(1.6f,2.4f); if(Random.value<.4f) side=-side; break;
        }
        if(boss && act==Act.Tired) actTime*=.8f;
    }
    int cycle;

    internal void Hook()
    {
        Set(Mode.Hooked);
        act=Act.Run; actTime=Random.Range(1.0f,1.6f); cycle=Random.Range(0,2); side=Random.value<.5f?1:-1; heading=Vector3.zero;
    }

    internal void Stagger(float t) { act=Act.Stagger; actTime=t; }

    /// 沒被鉤住時自己的行動。player 是玩家位置，回傳 true 代表撞到玩家。
    internal bool Wander(Vector3 player,float dt,out int pillar)
    {
        pillar=-1;
        modeTime+=dt;
        Vector3 to=player-pos; to.y=0;
        float dist=to.magnitude;
        switch(mode)
        {
            case Mode.Roam when kind==Kind.Push:
            {
                // 沿著測試場的圈巡邏，玩家走到前面時會轉身把背藏起來。
                float a=modeTime*.62f;
                var goal=new Vector3(Mathf.Sin(a)*2.4f,0,8.6f+Mathf.Cos(a)*2.4f);
                Steer(goal-pos,1.6f,dt);
                float face=Mathf.Atan2(vel.x,vel.z)*Mathf.Rad2Deg;
                if(dist<4.5f && Vector3.Dot(Quaternion.Euler(0,yaw,0)*Vector3.forward,to/dist)>-.2f) face=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
                if(vel.sqrMagnitude>.04f || dist<4.5f) yaw=Mathf.MoveTowardsAngle(yaw,face,dt*58);
                Show(dist<4.5f?2:0);
                break;
            }
            case Mode.Roam when kind==Kind.Spin:
            {
                // 一邊旋轉一邊直直衝，撞牆反彈，轉太久就暈。
                if(heading.sqrMagnitude<.1f) heading=Quaternion.Euler(0,Random.Range(0,360f),0)*Vector3.forward;
                spin=Mathf.MoveTowards(spin,900,dt*900);
                var next=pos+heading*3.3f*dt; int hit=lab.Collide(ref next,radius);
                if(hit>=0) { heading=Quaternion.Euler(0,Random.Range(100f,260f),0)*heading; lab.sparks.transform.position=lab.transform.TransformPoint(next+Vector3.up*.3f); lab.sparks.Emit(6); bump=true; }
                vel=(next-pos)/Mathf.Max(dt,1e-4f); pos=next;
                yaw+=spin*dt;
                Show(4);
                if(modeTime>5.2f) Set(Mode.Dizzy);
                if(dist<radius+.45f) { modeTime=Mathf.Min(modeTime,4); return true; }
                break;
            }
            case Mode.Dizzy:
                spin=Mathf.MoveTowards(spin,0,dt*700);
                yaw+=spin*dt;
                vel=Vector3.MoveTowards(vel,Vector3.zero,dt*6); pos+=vel*dt; lab.Collide(ref pos,radius);
                Show(7);
                if(modeTime>3.8f) { Set(Mode.Roam); heading=Vector3.zero; }
                break;
            case Mode.Roam when kind==Kind.Ram:
                Steer(home-pos,1.2f,dt);
                yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg,dt*120);
                Show(2);
                if(modeTime>1.0f && dist<12) Set(Mode.Notice);
                break;
            case Mode.Notice:
                // 鎖定玩家，原地刨地之後直線衝過去。
                vel=Vector3.zero;
                yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg,dt*(modeTime<.7f?200:40));
                Show(4);
                if(modeTime>1.05f) { heading=Quaternion.Euler(0,yaw,0)*Vector3.forward; Set(Mode.Charge); }
                break;
            case Mode.Charge:
            {
                float speed=Mathf.Min(8.6f,modeTime*22);
                var next=pos+heading*speed*dt; int hit=lab.Collide(ref next,radius);
                vel=heading*speed; pos=next;
                Show(4);
                if(dist<radius+.5f) { Set(Mode.Roam); home=pos; vel=Vector3.zero; return true; }
                if(hit>=0 && modeTime>.15f) { pillar=hit; Set(Mode.Stunned); stunFor=hit<4?5.0f:1.1f; vel=-heading*2.5f; }
                break;
            }
            case Mode.Stunned:
                vel=Vector3.MoveTowards(vel,Vector3.zero,dt*5); pos+=vel*dt; lab.Collide(ref pos,radius);
                Show(7);
                if(modeTime>stunFor) { Set(Mode.Roam); home=pos; }
                break;
            case Mode.Escape:
                // 斷線後先逃開一段，再回去做自己的事。
                Steer(-to,kind==Kind.Push?2.6f:3.4f,dt);
                yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(vel.x,vel.z)*Mathf.Rad2Deg,dt*240);
                Show(2);
                if(modeTime>1.3f) { Set(kind==Kind.Spin?Mode.Dizzy:Mode.Roam); home=pos; if(kind==Kind.Spin) modeTime=1.6f; }
                break;
            case Mode.Off:
                vel=Vector3.MoveTowards(vel,Vector3.zero,dt*6); pos+=vel*dt; lab.Collide(ref pos,radius);
                Show(6);
                break;
            case Mode.Fixed:
            {
                // 修好之後在自己的位置附近晃，看到玩家會開心。
                var goal=home+new Vector3(Mathf.Sin(modeTime*.4f+(int)kind),0,Mathf.Cos(modeTime*.33f+(int)kind))*.8f;
                Steer(goal-pos,1.0f,dt);
                if(kind==Kind.Spin) yaw+=dt*90;
                else yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg,dt*90);
                Show(dist<3.5f?9:8);
                break;
            }
            case Mode.Gather:
                Steer(home-pos,2.4f,dt);
                if((home-pos).magnitude<.15f) yaw=Mathf.MoveTowardsAngle(yaw,0,dt*180);
                else yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(vel.x,vel.z)*Mathf.Rad2Deg,dt*240);
                Show(8);
                break;
        }
        return false;
    }
    internal bool bump;
    float stunFor;

    void Steer(Vector3 d,float speed,float dt)
    {
        d.y=0;
        var want=d.magnitude>.08f?d.normalized*Mathf.Min(speed,d.magnitude*3):Vector3.zero;
        vel=Vector3.MoveTowards(vel,want,dt*6);
        pos+=vel*dt;
        lab.Collide(ref pos,radius);
    }

    internal bool Stunned => mode==Mode.Stunned || mode==Mode.Dizzy;

    /// 動作與表情。pull 是拔出的程度，tension 是磁束的張力 0..1。
    internal void Pose(float dt,float tension)
    {
        root.localPosition=pos;
        root.localRotation=Quaternion.Euler(0,yaw,0);
        float speed=new Vector2(vel.x,vel.z).magnitude, t=Time.time;
        wheel+=speed*dt*3.2f*(Vector3.Dot(vel,Quaternion.Euler(0,yaw,0)*Vector3.forward)>=0?1:-1);
        bool hooked=mode==Mode.Hooked;
        float target=hooked?(act==Act.Surge?18:act==Act.Tired?-6:10)*Mathf.Clamp01(tension*1.5f):mode==Mode.Charge?14:mode==Mode.Off?-14:0;
        lean=Mathf.Lerp(lean,target,1-Mathf.Exp(-6*dt));
        shake=Mathf.Lerp(shake,hooked?(act==Act.Surge?1:act==Act.Warn?.6f:tension*.5f):mode==Mode.Notice?.7f:0,1-Mathf.Exp(-10*dt));
        bob=Mathf.Abs(Mathf.Sin(t*(hooked?11:6)))*(speed>.3f||hooked?.035f:.012f);
        float jitter=shake*(Mathf.PerlinNoise(t*30,(int)kind)-.5f);
        roll=Mathf.Lerp(roll,hooked?side*8*(act==Act.Run?1:0):0,1-Mathf.Exp(-5*dt));
        // 身體往前傾，背上的電池往後被拉。
        body.localPosition=rest+Vector3.up*(bob+(mode==Mode.Off?-.06f:0))+new Vector3(jitter*.06f,0,0);
        body.localRotation=Quaternion.Euler(-lean+jitter*6,(kind==Kind.Spin?0:jitter*10),roll+jitter*5);
        float tired=hooked&&act==Act.Tired?1:mode==Mode.Off?1.4f:0;
        head.localPosition=headRest+Vector3.down*.05f*tired;
        head.localRotation=Quaternion.Euler(lean*.4f+12*tired+shake*8*Mathf.Sin(t*41),shake*14*Mathf.Sin(t*23),mode==Mode.Dizzy||mode==Mode.Stunned?14*Mathf.Sin(t*5):0);
        if(kind==Kind.Spin)
        {
            body.localRotation=Quaternion.Euler(-lean*.5f+jitter*6,0,roll*.6f+jitter*5);
            brush.localRotation=Quaternion.Euler(0,t*(spin>10?spin*1.6f:speed>.2f||hooked?500:60),0);
            head.localScale=new Vector3(1,1+.08f*Mathf.Sin(t*(mode==Mode.Dizzy?7:14))*(mode==Mode.Dizzy||hooked?1:.3f),1);
            if(mode==Mode.Dizzy) head.localRotation=Quaternion.Euler(18*Mathf.Sin(t*3.3f),t*-200,18*Mathf.Cos(t*3.3f));
        }
        if(kind==Kind.Ram)
        {
            axleF.localRotation=axleB.localRotation=Quaternion.Euler(wheel*Mathf.Rad2Deg/1.0f*(hooked?2.5f:1),0,0);
            plow.localRotation=Quaternion.Euler(mode==Mode.Charge?-8:0,0,0);
            if(mode==Mode.Notice && Random.value<dt*14) { lab.steam.transform.position=root.TransformPoint(new Vector3(0,.3f,-.9f)); lab.steam.Emit(2); }
        }
        if(kind==Kind.Push)
        {
            float swing=Mathf.Sin(t*(hooked?13:4))*(hooked?32:speed*8);
            armL.localRotation=Quaternion.Euler(hooked?-40+swing:swing,0,hooked?-30:0);
            armR.localRotation=Quaternion.Euler(hooked?-40-swing:-swing,0,hooked?30:0);
            tray.localRotation=Quaternion.Euler(hooked?6*Mathf.Sin(t*17):0,0,0);
        }
        if(hooked && act==Act.Surge && Random.value<dt*10) { lab.steam.transform.position=root.TransformPoint(new Vector3(0,.5f,-.6f)); lab.steam.Emit(1); }
        // 電池慢慢被拔出來，暴衝時抖。
        cellOut=Mathf.Lerp(cellOut,progress*.26f+(hooked?.02f+.015f*tension:0),1-Mathf.Exp(-12*dt));
        Seat(cellOut+(hooked?.012f*Mathf.Sin(t*47)*tension:0));
        // 眨眼與表情。
        faceKick-=dt;
        int f=faceKick>0&&faceHold>=0?faceHold:face;
        blink-=dt;
        if(blink<-.12f) blink=Random.Range(2f,4.5f);
        if(blink<0 && (f==0||f==8||f==2)) f=1;
        eyes.SetTexture("_BaseMap",lab.faces[f]);
        Color c=infected?new Color(1.25f,.38f,1.55f):new Color(.45f,1.35f,1.3f);
        if(f==6) c*=.25f;
        eyes.SetColor("_Color",c*(.9f+.1f*Mathf.Sin(t*9)));
    }
}
}
