using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level15_Stop
{
/// 把時間切成拍子的小工具：動作在拍點上彈到位，不在拍子之間慢慢滑。
internal static class Beat
{
    internal static float Clamp(double t) => Mathf.Clamp01((float)t);
    /// 0→1，衝過頭再彈回。
    internal static float Snap(double t) { float x=Clamp(t)-1; return 1+x*x*(2.7f*x+1.7f); }
    internal static float Smooth(double t) => Mathf.SmoothStep(0,1,(float)t);
    /// 拍點當下是 1，很快衰減。
    internal static float Pulse(double beat,float fall=5) => Mathf.Exp(-fall*(float)(beat-System.Math.Floor(beat)));
    internal static float Since(double t,float fall=5) => t<0?0:Mathf.Exp(-fall*(float)t);
}

/// 一台有臉的公車。所有姿勢都由「現在是這班車的第幾拍」和判定結果算出，不累積時間，倒回去重唱也不會亂。
internal sealed class BusActor
{
    internal const float Lane=2.72f, Ground=-.14f, Door=1.75f, Gone=15.5f;
    static readonly V[] Gaze={new V(.74f,0,-.67f).normalized,new V(.80f,0,.60f).normalized};
    readonly StopStage stage; internal readonly int kind; internal readonly Transform root; readonly Transform car;
    readonly Transform[] eye=new Transform[2], lid=new Transform[2], door=new Transform[2]; readonly List<(Transform t,float r)> wheels=new();
    readonly Transform driver, tongue, tail, wag, fold, side, face; readonly GameObject[] bulbs=new GameObject[2]; readonly Light lamp; readonly Transform[] halo=new Transform[2];
    internal BusRun run; internal double beat; float lastX; bool honked;
    internal bool Free => run==null;
    internal V Driver => driver.position;
    internal float X => root.localPosition.x;

    internal BusActor(StopStage s,Transform set,int k,bool masked)
    {
        stage=s; kind=k; root=s.Group("Bus "+k,V.zero); car=s.Group("Car",V.zero,root);
        var parts=new List<Transform>(); string head=$"Bus{(k==Kind.Mask?Kind.Ghost:k)}_"; foreach(Transform c in set) if(c.name.StartsWith(head) || masked && c.name.StartsWith("Mask_")) parts.Add(c);
        foreach(var c in parts)
        {
            var p=new GameObject(c.name).transform; p.SetParent(car,false); p.position=c.position; c.SetParent(p,true); string n=c.name.StartsWith("Mask_")?c.name:c.name[head.Length..];
            switch(n)
            {
                case "Eye0" or "Eye1": eye[n[3]-'0']=p; break;
                case "Lid0" or "Lid1": lid[n[3]-'0']=p; break;
                case "Door0" or "Door1": door[n[4]-'0']=p; break;
                case "Driver": driver=p; break;
                case "Tongue": tongue=p; break;
                case "Tail": tail=p; break;
                case "Wag": wag=p; break;
                case "Fold": fold=p; break;
                case "Mask_Side": side=p; break;
                case "Mask_Face": face=p; break;
                case "Bulbs0" or "Bulbs1": bulbs[n[5]-'0']=p.gameObject; break;
                default: if(n.StartsWith("Wheel")) wheels.Add((p,p.localPosition.y)); break;
            }
        }
        if(tail && wag) wag.SetParent(tail,true); if(tail && wheels.Count>2) wheels[2].t.SetParent(tail,true);
        bool ghost=k is Kind.Ghost or Kind.Mask; var c0=ghost?new Color(.60f,1,.42f):new Color(1,.80f,.46f);
        lamp=s.Lamp("Headlight",LightType.Point,new V(2.7f,.9f,-.9f),c0,ghost?7:9,7,root);
        for(int i=0;i<2;i++) { halo[i]=s.Halo(root,c0*(ghost?.34f:.42f)); halo[i].localPosition=eye[i].localPosition+Gaze[i]*.34f; halo[i].localScale=V.one*1.5f; }
        root.gameObject.SetActive(false);
    }

    internal void Show(BusRun r) { run=r; honked=false; lastX=-20; root.gameObject.SetActive(true); }
    internal void Hide() { run=null; root.gameObject.SetActive(false); }

    /// 喇叭幾聲就往前彈幾步；聽到招手才衝進站。
    float Come(float b)
    {
        var h=run.plan.horns; int n=0; foreach(var t in h) if(t.b<run.WaveBeat-.01f) n++;
        float from=-12.5f, x=from; for(int i=0;i<n;i++) { float to=n==1?-5.0f:Mathf.Lerp(-8.1f,-4.8f,i/(n-1f)); float gap=(i+1<n?h[i+1].b:run.WaveBeat)-h[i].b; if(b>=h[i].b) x=Mathf.LerpUnclamped(x,to,Beat.Snap((b-h[i].b)/Mathf.Min(.7f,gap*.85f))); }
        return x;
    }
    float ComeHop(float b) { float v=0; foreach(var t in run.plan.horns) if(b>=t.b && t.b<run.WaveBeat-.01f) v=Mathf.Max(v,Mathf.Sin(Mathf.PI*Beat.Clamp((b-t.b)/.42f))); return v; }

    internal void Tick(double now,float dt)
    {
        beat=now; float b=(float)(now-run.at), x, hop=ComeHop(b)*(kind==Kind.Mini?.34f:.13f), nose=0, squash=0, open=0, lidA=8, look=0; float stop=run.WaveBeat+1; var w=run.Stopper;
        double L=run.plan.taps.Count>0?run.plan.taps[^1].b:0; float leave=run.Gold?12.6f:(float)L+.85f; bool hold=run.Hold; float lick=0, sulk=0;
        if(hold)
        {
            x=Come(b);
            if(run.caught)
            {
                float c=Mathf.Max((float)(run.caughtAt-run.at),2); if(b>c) x=Mathf.Lerp(Come(c),Door,Beat.Smooth((b-c)/Mathf.Max(.3f,4-c))); squash=-.10f*Beat.Since(b-4)*(b>4?1:0); lick=Beat.Snap((b-4)/.25f)*(b>4?1:0)*(1-Beat.Clamp((b-5.6f)/.3f)); open=b>3.7f?Beat.Snap((b-3.7f)/.3f)*(1-Beat.Clamp((b-5.9f)/.3f)):0;
                if(b>6.2f) x=Mathf.Lerp(Door,Gone+6,Mathf.Pow(Beat.Clamp((b-6.2f)/2.0f),2)); lidA=b>4?-34:-10;
            }
            else { sulk=Beat.Clamp((b-3.9f)/.3f); if(b>4) { float q=b-4; int step=Mathf.FloorToInt(q); x+=step*2.6f+2.6f*Beat.Snap((q-step)/.45f)*(q>0?1:0); hop=.05f*Mathf.Sin(Mathf.PI*Beat.Clamp((q-step)/.45f)); if(q>5) x+=(q-5)*(q-5)*4; } lidA=Mathf.Lerp(-6,42,sulk); nose=5*sulk; }
        }
        else if(run.zoomed)
        {
            float z=(float)(run.zoomAt-run.at), q=b-z; x=Come(b); if(q>0) x=Mathf.Lerp(Come(z),Gone+14,Mathf.Pow(Beat.Clamp(q/1.7f),1.5f)); nose=q>0?-7*Beat.Since(q,1.5f):0; lidA=q>0?30:4; squash=q>0?.10f:0; hop+=q>0?.10f*Mathf.Abs(Mathf.Sin(q*14)):0;
        }
        else
        {
            x=Come(b); float go=w!=null && w.Hit?Mathf.Max((float)(w.pressed-run.at),run.WaveBeat-.38f):run.Gold && w is {grade:Grade.Miss}?run.WaveBeat+.38f:99;
            if(b>=go)
            {
                float t=Beat.Clamp((b-go)/(stop-go)); x=Mathf.Lerp(Come(go),Door+.30f,1-Mathf.Pow(1-t,2.2f)); if(b>stop) x=Door+.30f*(1-Beat.Snap((b-stop)/.35f));
                nose=b<stop?4*t:7*Beat.Since(b-stop,7); squash=b>=stop?-.12f*Beat.Since(b-stop,6)*Mathf.Cos((b-stop)*17):.05f; bool rough=w!=null && w.grade==Grade.Off; if(rough) nose*=1.9f;
                open=b>stop-.05f?Beat.Snap((b-stop+.05f)/.3f):0; lidA=rough?26:6; look=b>stop?1:0;
                foreach(var n in run.taps) if(n.grade==Grade.Miss) { float q=(float)(beat-n.beat); if(q>.3f && q<1.0f) open*=.02f; }
            }
            else if(b>run.WaveBeat) lidA=-20;
            if(b>leave-.55f) open*=1-Beat.Clamp((b-leave+.55f)/.25f);
            if(b>leave) { float q=b-leave; squash=q<.35f?-.10f*Mathf.Sin(Mathf.PI*q/.35f):.04f; float u=Mathf.Max(0,q-.22f); bool cruise=run.Gold && !stage.Left; x=Door+(cruise?.92f*(u<1.6f?u*u/3.2f:u-.8f):Mathf.Pow(u/1.35f,2)*(Gone-Door)); nose=-5*Beat.Since(q-.22f,1.6f)*(q>.22f?1:0); look=0; hop=.05f*Mathf.Abs(Mathf.Sin(q*9)); }
        }
        // 每響一聲喇叭，眼睛瞪大、身體一縮
        float horn=0; foreach(var t in run.plan.horns) if(b>=t.b) horn=Mathf.Max(horn,Beat.Since(b-t.b,6)); squash-=.05f*horn; lidA=Mathf.Lerp(lidA,-34,horn*(sulk>0?0:1)); squash+=.022f*Beat.Pulse(beat);
        float blink=(float)((beat+kind*1.3f)%7); if(blink<.16f && horn<.3f) lidA=70;
        root.localPosition=new V(x,Ground,Lane); car.localPosition=V.up*hop; car.localRotation=Quaternion.Euler(0,0,-nose); car.localScale=new V(1-squash*.35f,1+squash,1);
        foreach(var (t,r) in wheels) { t.localRotation=Quaternion.Euler(0,0,-(x/r)*Mathf.Rad2Deg); }
        for(int i=0;i<2;i++)
        {
            float turn=look*(i==0?26:0); eye[i].localRotation=Quaternion.Euler(0,turn,0); lid[i].localRotation=Quaternion.AngleAxis(lidA,V.Cross(V.up,Gaze[i]));
            door[i].localRotation=Quaternion.Euler(0,(i==0?1:-1)*open*98,0); halo[i].gameObject.SetActive(lidA<55);
        }
        float nod=Beat.Pulse(beat,4); driver.localRotation=Quaternion.Euler(0,0,sulk>0?-16*sulk:(Mathf.Floor((float)beat)%2==0?1:-1)*7*nod); driver.localPosition=home(driver)+V.down*(.05f*nod+.10f*sulk);
        if(tongue) { tongue.gameObject.SetActive(lick>.02f); tongue.localScale=V.one*Mathf.Max(.02f,lick*1.5f); tongue.localRotation=Quaternion.Euler(0,0,7*Mathf.Sin(b*22)*lick); }
        if(tail) { float late=Mathf.Clamp((x-lastX)/Mathf.Max(dt,.001f)*.05f,-1,1); tail.localRotation=Quaternion.Euler(0,3.5f*late+1.5f*Mathf.Sin(b*Mathf.PI),1.2f*Mathf.Sin(b*Mathf.PI)); if(wag) wag.localRotation=Quaternion.Euler((Mathf.Floor(b*2)%2==0?1:-1)*30*Beat.Pulse(b*2,2),0,0); }
        if(side)
        {
            float f=b-2, drop=b<2?0:Beat.Clamp(f/.45f); drop*=drop; float bounce=f>.45f && f<.8f?.10f*Mathf.Sin(Mathf.PI*(f-.45f)/.35f):0; float left=1-Beat.Smooth((b-(run.caught?3.0f:4.0f))/.5f); side.gameObject.SetActive(left>.03f); side.localScale=V.one*Mathf.Max(.03f,left); face.gameObject.SetActive(b<3.4f);
            float tilt=b<2?2.5f*Mathf.Sin(b*9):0; side.localRotation=Quaternion.Euler(-(drop-bounce)*88,0,tilt); face.localRotation=Quaternion.Euler(0,0,-(drop-bounce)*88);
            if(b<2) for(int i=0;i<2;i++) halo[i].gameObject.SetActive(false); if(b>=2 && !honked) { honked=true; stage.Unmask(root.localPosition+new V(-1,.2f,-1.6f)); }
        }
        for(int i=0;i<2;i++) if(bulbs[i]) bulbs[i].SetActive((Mathf.FloorToInt((float)beat*2)&1)==i);
        lamp.intensity=(kind is Kind.Ghost or Kind.Mask?6:8)*(x>-11 && x<9?1:0)*(1+.5f*horn); lastX=x;
    }
    readonly Dictionary<Transform,V> homes=new(); V home(Transform t) { if(!homes.TryGetValue(t,out var v)) homes[t]=v=t.localPosition; return v; }

    /// 跑出畫面後就還給舞台。
    internal bool Over => !run.Gold && beat>run.End+2.5 || beat>run.End-1.5 && X>Gone-1;
}
}
