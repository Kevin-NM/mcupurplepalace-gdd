using UnityEngine;

namespace MingChuan.Level08_Tech
{
/// 一台玩具機器人的樣子與動作。牠要做什麼由 TugBot 決定，這裡只負責演。
internal sealed class LabBot : MonoBehaviour
{
    internal TugBot b; internal Kind kind; internal Transform root, body, cell;
    Transform head, extra, brush, plow, axleF, axleB, armL, armR, tray, trolley, rope, drum, hook; readonly Transform[] claws=new Transform[3];
    Material eyes; TechLab lab; Vector3 socket, axis, rest, headRest;
    float blink, lean, shake, roll, cellOut, faceKick, wheel, drumAt, clawAt; int faceHold=-1; bool cellGood;

    internal void Build(TechLab stage,TugBot bot)
    {
        lab=stage; b=bot; kind=b.kind; root=stage.Group(kind+" bot",Vector3.zero); transform.SetParent(root,false);
        switch(kind)
        {
            case Kind.Push:
                stage.Take("Push_Tracks",root); body=stage.Take("Push_Body",root); head=stage.Take("Push_Head",body);
                armL=stage.Take("Push_ArmL",body); armR=stage.Take("Push_ArmR",body); tray=stage.Take("Push_Tray",body);
                socket=new(0,.36f,-.335f); axis=new Vector3(0,.28f,-1).normalized; Face(head,new(0,.27f,.335f),.52f,.37f); break;
            case Kind.Spin:
                brush=stage.Take("Spin_Brush",root); body=stage.Take("Spin_Body",root); head=stage.Take("Spin_Head",body);
                socket=new(0,.405f,-.36f); axis=new Vector3(0,.80f,-.62f).normalized; Face(head,new(0,.34f,.255f),.36f,.22f); break;
            case Kind.Ram:
                axleF=stage.Take("Ram_AxleF",root); axleB=stage.Take("Ram_AxleB",root); body=stage.Take("Ram_Body",root); head=stage.Take("Ram_Head",body); plow=stage.Take("Ram_Plow",body);
                socket=new(0,.34f,-.645f); axis=new Vector3(0,.22f,-1).normalized; Face(head,new(0,.23f,.36f),.56f,.29f); break;
            case Kind.Crane:
                body=stage.Take("Crane_Body",root); trolley=stage.Take("Crane_Trolley",root); rope=stage.Take("Crane_Rope",root); for(int i=0;i<3;i++) claws[i]=stage.Take("Crane_Claw"+i,body);
                head=stage.Group("Crane head",Vector3.zero,body); socket=new(0,.555f,0); axis=Vector3.up; Face(head,new(0,.24f,.385f),.56f,.34f);
                hook=stage.Copy("AnchorN",body); hook.localPosition=new(0,-.9f,0); hook.localRotation=Quaternion.Euler(90,0,0); hook.localScale=Vector3.one*.62f; break;
            case Kind.Flip:
                body=stage.Group("Flip body",Vector3.zero,root); stage.Take("Flip_Base",body); drum=stage.Take("Flip_Drum",body); head=stage.Take("Flip_Head",body);
                socket=new(0,1.0f,0); axis=Vector3.up; Face(head,new(0,1.20f,.785f),.44f,.27f); break;
        }
        rest=body.localPosition; headRest=head.localPosition; PaintedStage.Shadows(root,true);
    }

    void Face(Transform parent,Vector3 p,float w,float h)
    {
        eyes=lab.Glow(8,new Color(1.2f,.4f,1.5f),lab.faces[0]);
        lab.Card("Eyes",lab.Sheet(new(w/2,-h/2,0),new(-w/2,-h/2,0),new(-w/2,h/2,0),new(w/2,h/2,0)),eyes,parent).transform.localPosition=p;
    }

    void Battery()
    {
        // 規則說電池還在不在、是紫是金，畫面跟上
        if(cell && (!b.cellIn || cellGood==b.infected)) { Destroy(cell.gameObject); cell=null; }
        if(cell || !b.cellIn) return; cellGood=!b.infected; cell=lab.Copy(cellGood?"CellGood":"CellBad",body); cell.localScale=Vector3.one; PaintedStage.Shadows(cell,true); cellOut=0;
    }
    void Seat(float out_)
    {
        if(!cell) return; var up=Vector3.up-Vector3.Dot(Vector3.up,axis)*axis; if(up.sqrMagnitude<.01f) up=Vector3.back;
        cell.localPosition=socket+axis*(out_-.02f); cell.localRotation=Quaternion.LookRotation(-up.normalized,axis);
    }

    /// 磁束要抓的位置：電池尾端。
    internal Vector3 Grip => cell ? cell.position+cell.up*.42f*cell.lossyScale.y : body.position+Vector3.up*.3f;
    internal void Show(int f,float seconds) { faceHold=f; faceKick=seconds; }

    internal void Pose(float dt,bool hooked,float tension)
    {
        Battery();
        root.localPosition=TechLab.U(b.pos); root.localRotation=Quaternion.Euler(0,b.yaw,0);
        var vel=TechLab.U(b.vel); float speed=new Vector2(vel.x,vel.z).magnitude, t=Time.time; var act=b.act; var mode=b.mode; bool stunned=b.Stunned;
        wheel+=speed*dt*3.2f*(Vector3.Dot(vel,Quaternion.Euler(0,b.yaw,0)*Vector3.forward)>=0?1:-1);
        float target=hooked?(act==Act.Surge?18:act==Act.Tired?-6:10)*Mathf.Clamp01(tension*1.5f):mode==Mode.Charge?14:mode==Mode.Off?-14:0; if(kind==Kind.Crane||kind==Kind.Flip) target*=.5f;
        lean=Mathf.Lerp(lean,target,1-Mathf.Exp(-6*dt));
        shake=Mathf.Lerp(shake,hooked?(act==Act.Surge?1:act==Act.Warn?.6f:tension*.5f):mode==Mode.Notice?.7f:b.Flipping&&mode==Mode.Roam?.4f:0,1-Mathf.Exp(-10*dt));
        float bob=Mathf.Abs(Mathf.Sin(t*(hooked?11:6)))*(speed>.3f||hooked?.035f:.012f), jitter=shake*(Mathf.PerlinNoise(t*30,(int)kind)-.5f);
        roll=Mathf.Lerp(roll,hooked?b.side*8*(act==Act.Run?1:0):0,1-Mathf.Exp(-5*dt));
        // 身體往前傾，背上的電池往後被拉。
        body.localPosition=rest+Vector3.up*(kind==Kind.Crane?0:bob+(mode==Mode.Off?-.06f:0))+new Vector3(jitter*.06f,0,0);
        body.localRotation=Quaternion.Euler(-lean+jitter*6,kind==Kind.Spin?0:jitter*10,roll+jitter*5);
        float tired=hooked&&act==Act.Tired?1:mode==Mode.Off?1.4f:0;
        if(kind!=Kind.Crane && kind!=Kind.Flip) { head.localPosition=headRest+Vector3.down*.05f*tired; head.localRotation=Quaternion.Euler(lean*.4f+12*tired+shake*8*Mathf.Sin(t*41),shake*14*Mathf.Sin(t*23),stunned?14*Mathf.Sin(t*5):0); }
        switch(kind)
        {
            case Kind.Spin:
                body.localRotation=Quaternion.Euler(-lean*.5f+jitter*6,0,roll*.6f+jitter*5);
                brush.localRotation=Quaternion.Euler(0,t*(b.spin>10?b.spin*1.6f:speed>.2f||hooked?500:60),0);
                head.localScale=new Vector3(1,1+.08f*Mathf.Sin(t*(mode==Mode.Dizzy?7:14))*(mode==Mode.Dizzy||hooked?1:.3f),1);
                if(mode==Mode.Dizzy) head.localRotation=Quaternion.Euler(18*Mathf.Sin(t*3.3f),t*-200,18*Mathf.Cos(t*3.3f)); break;
            case Kind.Ram:
                axleF.localRotation=axleB.localRotation=Quaternion.Euler(wheel*Mathf.Rad2Deg*(hooked?2.5f:1),0,0); plow.localRotation=Quaternion.Euler(mode==Mode.Charge?-8:0,0,0);
                if(mode==Mode.Notice && Random.value<dt*14) lab.Puff(lab.steam,root.TransformPoint(new Vector3(0,.3f,-.9f)),2); break;
            case Kind.Push:
                float swing=Mathf.Sin(t*(hooked?13:4))*(hooked?32:speed*8);
                armL.localRotation=Quaternion.Euler(hooked?-40+swing:swing,0,hooked?-30:0); armR.localRotation=Quaternion.Euler(hooked?-40-swing:-swing,0,hooked?30:0);
                tray.localRotation=Quaternion.Euler(hooked?6*Mathf.Sin(t*17):0,0,0); break;
            case Kind.Crane:
                float up=lab.RailAt(b.room)-b.pos.Y; trolley.localPosition=new(0,up,0); trolley.localRotation=Quaternion.Euler(0,-b.yaw,0); rope.localPosition=new(0,.62f,0); rope.localScale=new(1,Mathf.Max(.05f,up-.62f),1); rope.localRotation=body.localRotation;
                body.localRotation=Quaternion.Euler(-lean+jitter*6+(speed>.1f?-4*vel.z:0),jitter*10,Mathf.Clamp(-vel.x*4,-16,16)+roll*.5f); clawAt=Mathf.Lerp(clawAt,b.prey!=null&&b.lift>.95f||b.prey is { carried: true }?-26:mode==Mode.Notice?18*Mathf.Sign(Mathf.Sin(t*22)):mode==Mode.Stoop||hooked?24:mode==Mode.Fixed?-20:0,1-Mathf.Exp(-14*dt));
                for(int i=0;i<3;i++) { float a=(90+i*120)*Mathf.Deg2Rad; claws[i].localRotation=Quaternion.AngleAxis(clawAt,new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a))); }
                hook.gameObject.SetActive(b.room==Room.Well && mode==Mode.Fixed); break;
            case Kind.Flip:
                float goal=b.pole==0?0:180; drumAt=Mathf.MoveTowardsAngle(drumAt,goal,dt*900); drum.localRotation=Quaternion.Euler(0,drumAt+(b.Flipping&&mode!=Mode.Fixed?16*Mathf.Sin(t*34):0)+(mode==Mode.Fixed?t*40:0),0);
                head.localPosition=headRest+Vector3.down*.05f*tired; head.localRotation=Quaternion.Euler(6*tired+shake*6*Mathf.Sin(t*41),0,stunned?14*Mathf.Sin(t*5):0); break;
        }
        if(hooked && act==Act.Surge && Random.value<dt*10) lab.Puff(lab.steam,root.TransformPoint(new Vector3(0,.5f,-.6f)),1);
        // 電池慢慢被拔出來，暴衝時抖。
        cellOut=Mathf.Lerp(cellOut,b.progress*.26f+(hooked?.02f+.015f*tension:0),1-Mathf.Exp(-12*dt)); Seat(cellOut+(hooked?.012f*Mathf.Sin(t*47)*tension:0));
        // 眨眼與表情。
        faceKick-=dt; int f=faceKick>0&&faceHold>=0?faceHold:b.face; blink-=dt; if(blink<-.12f) blink=Random.Range(2f,4.5f); if(blink<0 && (f==0||f==8||f==2)) f=1;
        eyes.SetTexture("_BaseMap",lab.faces[f]); Color c=b.infected?new Color(1.25f,.38f,1.55f):new Color(.45f,1.35f,1.3f); if(f==6) c*=.25f; eyes.SetColor("_Color",c*(.9f+.1f*Mathf.Sin(t*9)));
    }
}
}
