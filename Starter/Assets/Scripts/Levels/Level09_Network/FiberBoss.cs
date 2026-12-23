using UnityEngine;

namespace MingChuan.Level09_Network
{
/// 防火牆核心的樣子：磚角、火冠、會跟人的眼睛、兩隻磚拳，後面拖著一串鎖鏈。只照規則的狀態擺姿勢，不決定任何事。
internal sealed class FiberBoss : MonoBehaviour
{
    const float Size=1.9f;
    FiberWorld world;
    Transform root, head, jaw, heart, ring, bubble;
    readonly Transform[] eyes=new Transform[2], iris=new Transform[2], brows=new Transform[2], hands=new Transform[2], plates=new Transform[6], fires=new Transform[7], tail=new Transform[9];
    readonly Vector3[] flying=new Vector3[6];
    readonly float[] loose=new float[6];
    Material phase, shell, heartGlow, ringGlow;
    Light glow;
    Color shown=FiberWorld.Cyan;
    Vector3 seat;
    float age, hurt, roar, open, angry, low, wink, handUp, broken=-1, dizzy;
    int plateCount=6;
    internal Vector3 Middle => head.position;
    internal bool Active { get; private set; }

    internal void Build(FiberWorld w)
    {
        world=w;
        root=w.Group("Core body",Vector3.zero,transform);
        head=w.Group("Head",Vector3.zero,root);
        w.Copy("Foe_Head",head);
        jaw=w.Copy("Foe_Jaw",head); jaw.localPosition=new(0,-1.35f,.15f);
        phase=w.Tinted(FiberWorld.Cyan*.8f,2.6f);
        heartGlow=w.Tinted(new Color(1,.8f,.4f),2.4f);
        ringGlow=w.Tinted(FiberWorld.Cyan*.8f,2.2f);
        for(int i=0;i<2;i++)
        {
            float q=i*2-1;
            eyes[i]=w.Group("Eye",new(q*1.72f,1.30f,-2.72f),head);
            w.Copy("Foe_Eye",eyes[i]);
            iris[i]=w.Group("Iris",Vector3.zero,eyes[i]);
            Paint(w.Copy("Foe_Iris",iris[i]),phase); w.Copy("Foe_Pupil",iris[i]);
            brows[i]=w.Copy("Foe_Brow",head); brows[i].localPosition=new(q*1.72f,2.42f,-3.10f);
            hands[i]=w.Copy("Foe_Fist",root);
        }
        for(int i=0;i<7;i++) { fires[i]=w.Copy("Foe_Fire",head); float a=(i-3)*.36f; fires[i].localPosition=new(3.5f*Mathf.Sin(a),3.45f*Mathf.Cos(a)+.25f,.9f); fires[i].localRotation=Quaternion.Euler(0,0,-a*40); }
        heart=w.Copy("Foe_Heart",head); Paint(heart,heartGlow); heart.localPosition=new(0,-2.1f,-1.4f);
        ring=w.Group("Ring",new(0,.2f,1.2f),head); w.Copy("Foe_Ring",ring); Paint(w.Copy("Foe_RingGlow",ring),ringGlow);
        for(int i=0;i<6;i++) { plates[i]=w.Group("Plate",Vector3.zero,head); w.Copy("Foe_Plate",plates[i]); Paint(w.Copy("Foe_PlateGlow",plates[i]),phase); }
        bubble=w.Copy("Foe_Bubble",head); shell=w.Glow(14,FiberWorld.Cyan); Paint(bubble,shell);
        for(int i=0;i<tail.Length;i++) tail[i]=w.Copy("Foe_Tail",transform);
        PaintedStage.Shadows(transform,false);
        glow=w.Lamp("Core glow",LightType.Point,new(0,-1,-7),FiberWorld.Cyan,30,34,root);
        Show(false);
    }

    static void Paint(Transform t,Material m)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>(true)) { var a=new Material[r.sharedMaterials.Length]; System.Array.Fill(a,m); r.sharedMaterials=a; }
    }

    void Show(bool on)
    {
        Active=on;
        root.gameObject.SetActive(on);
        foreach(var t in tail) t.gameObject.SetActive(on);
    }

    internal void Appear() { broken=-1; plateCount=6; System.Array.Clear(loose,0,6); foreach(var p in plates) p.gameObject.SetActive(true); head.gameObject.SetActive(true); foreach(var h in hands) h.gameObject.SetActive(true); Show(true); roar=1; }
    internal void Leave() => Show(false);
    internal void Roar() => roar=1;
    internal void Hit() { hurt=1; wink=1; }
    internal void Flip() => wink=.6f;
    internal void Break() { broken=0; hurt=1; PaintedStage.Burst(world.shards,Middle,260); PaintedStage.Burst(world.smoke,Middle,60); PaintedStage.Burst(world.sparks,Middle,160); PaintedStage.Burst(world.data,Middle,200); }

    /// 少一片護甲：被光彈打飛。
    internal void Lose(int left)
    {
        while(plateCount>left) { plateCount--; loose[plateCount]=.001f; var p=plates[plateCount]; flying[plateCount]=(p.localPosition.normalized+Vector3.back*.3f)*9; PaintedStage.Burst(world.sparks,p.position,26); }
        hurt=Mathf.Max(hurt,.6f);
    }

    internal void Pose(FiberSim sim,FiberPath path,Vector3 player,float s,bool busy,float dt)
    {
        if(!Active) return;
        var f=sim.foe;
        age+=dt;
        hurt=Mathf.MoveTowards(hurt,0,dt*1.1f);
        roar=Mathf.MoveTowards(roar,0,dt*.7f);
        wink=Mathf.MoveTowards(wink,0,dt*2);
        float t=age;
        bool down=f.state==Foe.Dizzy;
        dizzy=Mathf.MoveTowards(dizzy,down?1:0,dt*2.5f);
        low=Mathf.Lerp(low,down?1:0,1-Mathf.Exp(-3.5f*dt));
        angry=Mathf.Lerp(angry,down?0:.6f+.4f*f.phase*.5f,1-Mathf.Exp(-4*dt));
        handUp=Mathf.Lerp(handUp,busy?1:0,1-Mathf.Exp(-6*dt));
        // 進場時從前方高處俯衝下來
        float come=f.state==Foe.Arrive?Mathf.SmoothStep(0,1,Mathf.Clamp01(f.t/1.5f)):1;
        float z=(f.state is Foe.Fight or Foe.Arrive?s+36:f.z)+5*low+(1-come)*70;
        var spot=path.Eval(z);
        float sway=(1-low)*(3.2f*Mathf.Sin(t*.9f)), up=Mathf.Lerp(8.6f+.7f*Mathf.Sin(t*1.7f),6.4f+.3f*Mathf.Sin(t*5),low)+(1-come)*46;
        root.localPosition=spot.On(sway,up);
        root.localRotation=spot.Turn();
        float shake=hurt*.35f*Mathf.Sin(t*60);
        var gaze=root.InverseTransformPoint(player);
        float pitch=Mathf.Clamp(Mathf.Atan2(gaze.y,-gaze.z)*Mathf.Rad2Deg*.5f,-22,16), yaw=Mathf.Clamp(Mathf.Atan2(-gaze.x,-gaze.z)*Mathf.Rad2Deg*.6f,-20,20);
        head.localRotation=Quaternion.Euler(pitch-14*roar*Mathf.Sin(Mathf.Clamp01(roar)*Mathf.PI)-24*Mathf.Sin(hurt*Mathf.PI)*hurt,yaw+dizzy*16*Mathf.Sin(t*3.1f),dizzy*13*Mathf.Cos(t*3.1f)-sway*1.4f+shake*20);
        head.localPosition=new Vector3(shake,shake*.5f,2.5f*hurt);
        head.localScale=Vector3.one*Size*(1+.025f*Mathf.Sin(t*2.6f)+.10f*hurt);

        shown=Color.Lerp(shown,FiberWorld.Phase(f.color),1-Mathf.Exp(-12*dt));
        float beat=.85f+.15f*Mathf.Sin(t*6);
        phase.SetColor("_Tint",shown*.8f*(1+wink)); phase.SetFloat("_Emit",2.6f*beat);
        ringGlow.SetColor("_Tint",shown*.8f);
        shell.SetColor("_Color",shown*(f.state==Foe.Fight||f.state==Foe.Arrive?.42f:1.25f*beat)*(1+2*wink)*(f.state is Foe.Struck or Foe.Broken?0:1));
        bubble.localScale=Vector3.one*(5.0f+.12f*Mathf.Sin(t*4)); bubble.localPosition=new(0,.2f,0);
        glow.color=shown; glow.intensity=26+30*wink;

        // 臉
        open=Mathf.Lerp(open,Mathf.Clamp01(roar*1.6f)*.9f+dizzy*.35f+(f.phase==2?.45f+.1f*Mathf.Sin(t*5):.08f+.05f*Mathf.Sin(t*2.2f)),1-Mathf.Exp(-10*dt));
        jaw.localRotation=Quaternion.Euler(-34*open,0,0); jaw.localPosition=new(0,-1.35f-.9f*open,.15f);
        heart.gameObject.SetActive(f.phase==2);
        heart.localRotation=Quaternion.Euler(0,t*90,0); heartGlow.SetFloat("_Emit",2.2f+1.6f*Mathf.Abs(Mathf.Sin(t*5)));
        for(int i=0;i<2;i++)
        {
            float q=i*2-1;
            iris[i].localRotation=dizzy>.3f?Quaternion.Euler(24*Mathf.Sin(t*9+i*2),24*Mathf.Cos(t*9+i*2),0):Quaternion.Euler(Mathf.Clamp(pitch*.9f,-20,20),Mathf.Clamp(yaw,-24,24),0);
            float blink=Mathf.Repeat(t+.1f*i,4.1f)<.12f||hurt>.45f?.12f:1;
            eyes[i].localScale=new Vector3(1,Mathf.Lerp(eyes[i].localScale.y,blink,1-Mathf.Exp(-30*dt)),1);
            brows[i].localRotation=Quaternion.Euler(0,0,q*Mathf.Lerp(-16,24,angry)); brows[i].localPosition=new(q*(1.72f-.12f*angry),2.62f-.42f*angry+.25f*hurt,-3.10f);
            // 拳頭：平常浮在兩側，砸地的時候高高舉起
            float swing=Mathf.Sin(Mathf.Clamp01(1-roar)*Mathf.PI)*roar*2;
            hands[i].localPosition=new(q*(11.2f+1.2f*Mathf.Sin(t*1.3f+i)-2*dizzy),-2.4f+1.1f*Mathf.Sin(t*1.9f+i*2)+9*handUp-2.5f*dizzy,-3.4f-6*swing);
            hands[i].localRotation=Quaternion.Euler(-18*swing*3,q*-14,q*(8+16*handUp)); hands[i].localScale=Vector3.one*1.65f;
        }
        for(int i=0;i<7;i++) fires[i].localScale=new Vector3(1,(.8f+.45f*Mathf.PerlinNoise(t*4,i*3.7f))*(1-.45f*dizzy)*(1+.5f*roar),1)*(i%2==0?.95f:.7f);
        ring.localRotation=Quaternion.Euler(0,0,t*22);
        for(int i=0;i<6;i++)
        {
            if(loose[i]>0)
            {
                loose[i]+=dt; flying[i]+=Vector3.down*14*dt; plates[i].localPosition+=flying[i]*dt; plates[i].localRotation*=Quaternion.Euler(300*dt,420*dt,0);
                if(loose[i]>1.4f) plates[i].gameObject.SetActive(false);
                continue;
            }
            float a=t*.7f+i*Mathf.PI/3;
            plates[i].localPosition=new(5.5f*Mathf.Cos(a),.2f+5.5f*Mathf.Sin(a),-1.6f);
            plates[i].localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
        }
        for(int i=0;i<tail.Length;i++)
        {
            float back=9+i*4.2f; var q=path.Eval(z+back);
            tail[i].localPosition=q.On(sway*Mathf.Max(0,1-i*.12f)+1.8f*Mathf.Sin(t*1.6f-i*.6f),up+1.2f*Mathf.Sin(t*2-i*.55f)+i*.35f);
            tail[i].localRotation=q.Turn()*Quaternion.Euler(0,0,t*30+i*24); tail[i].localScale=Vector3.one*(3.3f-i*.26f);
        }
        if(broken<0) return;
        broken+=dt;
        float grow=Mathf.Max(0,1+broken*1.6f-broken*broken*4.2f);
        head.localScale=Vector3.one*Size*grow;
        foreach(var h in hands) { h.localScale=Vector3.one*1.65f*Mathf.Clamp01(1.4f-broken); h.localPosition+=Vector3.down*broken*broken*14; }
        foreach(var q in tail) q.localScale*=Mathf.Clamp01(1.5f-broken*1.2f);
        if(broken>1.4f) Show(false);
    }
}
}
