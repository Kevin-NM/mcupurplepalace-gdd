using UnityEngine;

/// 04 與 05 共用的小熊主角。零件為剛體，動作全部由程式擺出。
internal sealed class BearRig : MonoBehaviour
{
    readonly Transform[] arms=new Transform[2], legs=new Transform[2];
    Transform body, head, scarf;
    float phase, squash, squashSpeed, kick=1, hurt=1, air, yaw;
    internal float charge;
    /// 09 踩光纖衝浪板：surf 是站姿比重，bank 是左右壓板的角度。
    internal float surf, bank;
    /// 09 衝刺：race 壓低身體、兩手往後收，預設 0。
    internal float race;
    internal bool cheering;
    /// 10 法庭：slam 雙手拍桌、point 右手往前指人，預設 0 不影響其他關。
    internal float slam, point;
    /// 15 候車亭：hail 右手高舉攔車，預設 0。
    internal float hail;
    /// 17 正門：grip 是右手握著大紅筆，swing 由 0 到 1 是一次揮擊，預設 0。
    internal float grip, swing;
    /// 05 體育館：tuck 縮成一球翻滾，reach 雙手往上伸直（抓單槓、灌籃），預設 0。
    internal float tuck, reach;
    internal Transform Head => head;
    internal Transform Body => body;
    internal Transform Arm(int i) => arms[i];

    internal void Build(PaintedStage stage)
    {
        stage.Load("Bear");
        body=stage.Take("Bear_Body",transform);
        head=stage.Take("Bear_Head",body);
        stage.Take("Bear_Collar",body);
        scarf=stage.Take("Bear_Scarf",body);
        for(int i=0;i<2;i++)
        {
            arms[i]=stage.Take("Bear_Arm"+"LR"[i],body);
            legs[i]=stage.Take("Bear_Leg"+"LR"[i],transform);
        }
        rest=body.localPosition;
    }
    Vector3 rest;

    internal void Kick() => kick=0;
    internal void Hurt() => hurt=0;
    /// 正值拉長、負值壓扁，之後彈回。
    internal void Bounce(float amount) => squashSpeed+=amount*16;

    internal void Pose(float run,bool grounded,float rise,float dt)
    {
        phase+=dt*(5+11*run);
        kick=Mathf.Min(1,kick+dt*2.4f);
        hurt=Mathf.Min(1,hurt+dt*1.3f);
        air=Mathf.MoveTowards(air,grounded?0:1,dt*8);
        // 阻尼彈簧讓起跳與落地有彈性。
        squashSpeed+=(-260*squash-17*squashSpeed)*dt;
        squash=Mathf.Clamp(squash+squashSpeed*dt,-.34f,.34f);
        float swing=Mathf.Sin(phase)*run*(1-air), idle=Mathf.Sin(Time.time*2.4f);
        float up=Mathf.Clamp(rise*.07f,-1,1);
        float twist=0, lean=10*run*(1-air), bob=Mathf.Abs(Mathf.Cos(phase))*.085f*run*(1-air)+.012f*idle*(1-run);
        Vector3 armL=new(55*swing,0,-8-4*idle), armR=new(-55*swing,0,8+4*idle), legL=new(-52*swing,0,0), legR=new(52*swing,0,0);
        if(air>0)
        {
            armL=Vector3.Lerp(armL,new(-34,0,-(92+26*up)+14*Mathf.Sin(Time.time*22)),air);
            armR=Vector3.Lerp(armR,new(-34,0,92+26*up+14*Mathf.Sin(Time.time*22+1)),air);
            legL=Vector3.Lerp(legL,new(-46,0,0),air);
            legR=Vector3.Lerp(legR,new(34,0,0),air);
            lean-=8*up*air;
        }
        float roll=0;
        if(surf>0)
        {
            float s=Mathf.Sin(Time.time*3.1f), w=Mathf.Sin(Time.time*4.3f);
            armL=Vector3.Lerp(armL,new(-14+6*s,0,-66+bank*.5f+8*w-14*air),surf);
            armR=Vector3.Lerp(armR,new(-14-6*s,0,66+bank*.5f-8*w+14*air),surf);
            legL=Vector3.Lerp(legL,new(-8,0,-11),surf);
            legR=Vector3.Lerp(legR,new(8,0,11),surf);
            lean=Mathf.Lerp(lean,9-10*up*air,surf);
            twist=Mathf.Lerp(twist,-14,surf);
            if(race>0) { armL=Vector3.Lerp(armL,new(44+5*w,0,-34+bank*.6f),race*(1-air)); armR=Vector3.Lerp(armR,new(40-5*w,0,38+bank*.6f),race*(1-air)); lean+=17*race*(1-air); twist-=10*race; bob-=.055f*race; }
            roll=bank*surf;
            bob+=(-.05f+.012f*s)*surf;
        }
        if(charge>0)
        {
            legR=new(62*charge,0,8*charge); armL=new(-58*charge,0,-38*charge); armR=new(50*charge,0,34*charge);
            lean=-11*charge; twist=24*charge;
        }
        if(kick<1)
        {
            float k=kick<.28f?kick/.28f:1-(kick-.28f)/.72f;
            k=Mathf.SmoothStep(0,1,k);
            legR=new(-104*k,0,0); legL=new(14*k,0,0); armL=new(58*k,0,-50*k); armR=new(-66*k,0,42*k);
            lean=-17*k; twist=-30*k; bob+=.11f*k;
        }
        if(cheering)
        {
            float j=Mathf.Abs(Mathf.Sin(Time.time*6.5f));
            bob=.42f*j; armL=new(-30,0,-116+20*Mathf.Sin(Time.time*13)); armR=new(-30,0,116+20*Mathf.Sin(Time.time*13));
            legL=new(-20*j,0,-8*j); legR=new(-20*j,0,8*j); twist=15*Mathf.Sin(Time.time*3.2f); lean=-6;
        }
        if(point>0) { armR=Vector3.Lerp(armR,new(-92,0,6),point); lean=Mathf.Lerp(lean,-5,point); twist=Mathf.Lerp(twist,-12,point); }
        if(hail>0) { armR=Vector3.Lerp(armR,new(-20,0,124+17*Mathf.Sin(Time.time*24)),hail); armL=Vector3.Lerp(armL,new(10,0,-34),hail); lean=Mathf.Lerp(lean,-7,hail); bob+=.07f*hail; }
        if(slam>0) { armL=Vector3.Lerp(armL,new(-64,0,-14),slam); armR=Vector3.Lerp(armR,new(-64,0,14),slam); lean=Mathf.Lerp(lean,24,slam); bob-=.05f*slam; }
        if(tuck>0) { armL=Vector3.Lerp(armL,new(-96,0,18),tuck); armR=Vector3.Lerp(armR,new(-96,0,-18),tuck); legL=Vector3.Lerp(legL,new(-92,0,0),tuck); legR=Vector3.Lerp(legR,new(-92,0,0),tuck); lean=Mathf.Lerp(lean,26,tuck); }
        if(reach>0) { float w=6*Mathf.Sin(Time.time*5); armL=Vector3.Lerp(armL,new(0,0,-168),reach); armR=Vector3.Lerp(armR,new(0,0,168),reach); legL=Vector3.Lerp(legL,new(-18+w,0,-4),reach); legR=Vector3.Lerp(legR,new(-10-w,0,4),reach); lean=Mathf.Lerp(lean,0,reach); }
        if(grip>0)
        {
            float g=Mathf.Clamp01(swing), k=g<.22f?-Mathf.SmoothStep(0,1,g/.22f):g<.5f?Mathf.Lerp(-1,1,(g-.22f)/.28f):Mathf.Lerp(1,0,Mathf.SmoothStep(0,1,(g-.5f)/.5f)), w=g>0 && g<1?Mathf.Min(1,Mathf.Min(g*9,(1-g)*4)):0;
            armR=Vector3.Lerp(Vector3.Lerp(armR,new(-38,0,16),grip*.8f),new(-84,-88*k,0),w); armL=Vector3.Lerp(armL,new(-50,-70*k,0),w*.8f);
            twist=Mathf.Lerp(twist,-52*k,w); lean=Mathf.Lerp(lean,14,w*Mathf.Clamp01(k)); bob+=.05f*w;
        }
        float spin=hurt<1?360*Mathf.SmoothStep(0,1,hurt)*2:0;
        if(hurt<1) { armL=new(0,0,-120); armR=new(0,0,120); lean=18*Mathf.Sin(hurt*20)*(1-hurt); bob+=.5f*Mathf.Sin(hurt*Mathf.PI); }
        yaw=Mathf.LerpAngle(yaw,twist,1-Mathf.Exp(-20*dt));
        body.localPosition=rest+Vector3.up*bob;
        body.localRotation=Quaternion.Euler(lean,yaw+spin,3*swing+roll);
        head.localRotation=Quaternion.Euler(-lean*.6f+2*idle,-yaw*.55f,-4*swing);
        arms[0].localRotation=Quaternion.Euler(armL); arms[1].localRotation=Quaternion.Euler(armR);
        for(int i=0;i<2;i++)
        {
            legs[i].localRotation=Quaternion.Euler(0,spin,0)*Quaternion.Euler(i==0?legL:legR);
            legs[i].localPosition=new(legs[i].localPosition.x,rest.y-.05f+bob+(i==0?Mathf.Max(0,swing):Mathf.Max(0,-swing))*.10f,legs[i].localPosition.z);
        }
        float flutter=Mathf.Clamp01(run+air+.15f);
        scarf.localRotation=Quaternion.Euler(Mathf.Lerp(-52,6,flutter)-26*up*air+9*Mathf.Sin(Time.time*15)*flutter,7*Mathf.Sin(Time.time*6),0);
        transform.localScale=new Vector3(1-squash*.55f,1+squash,1-squash*.55f)*size;
    }
    internal float size=1;
}
