using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level15_Stop
{
/// 排隊的紙片同學。每成功刷一次卡，最前面那位就跳上車，後面的人在拍點上補位。
internal sealed class StopFriend
{
    internal enum Act { Queue, Board, Splat, Gone }
    internal static readonly V DoorStep=new(BusActor.Door,.32f,BusActor.Lane-1.25f);
    readonly Transform root, sheet, head; readonly List<GameObject> faces=new(); readonly StopStage stage; readonly float size, seed;
    internal Act act; internal int slot; V from, to; double start; float spin, scared, joy, soot; int face=-1; bool thud;
    internal V At => root.localPosition;
    internal V Top => root.position+V.up*1.75f*size;

    internal StopFriend(StopStage s,string prefix,int index,float scale)
    {
        stage=s; size=scale; seed=index*1.37f; root=s.Group(prefix,V.zero); sheet=s.Group("Sheet",V.zero,root);
        Transform Part(string n,Transform p) { var t=s.Take(n,p); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet); head=Part(prefix+"_Head",sheet); for(int i=0;i<3;i++) faces.Add(Part(prefix+"_Face"+i,head).gameObject); root.localScale=V.one*size; Face(0); Place(index);
    }
    internal static V Slot(int i) => new(-1.42f-.92f*i,0,-1.02f+(i%2==0?0:.20f));
    internal void Place(int i) { slot=i; act=Act.Queue; from=to=Slot(i); start=-99; scared=joy=soot=spin=0; root.gameObject.SetActive(true); }
    void Face(int i) { if(i==face) return; face=i; for(int k=0;k<faces.Count;k++) faces[k].SetActive(k==i); }
    internal void Go(int i,double beat) { if(act==Act.Queue && i==slot) return; from=act==Act.Gone?new V(-9.4f,0,-1.0f):root.localPosition; if(act==Act.Gone) root.gameObject.SetActive(true); slot=i; to=Slot(i); start=beat; act=Act.Queue; }
    internal void Board(double beat,bool silly) { act=Act.Board; from=root.localPosition; start=beat; spin=silly?1:0; scared=0; }
    internal void Splat(double beat) { act=Act.Splat; from=root.localPosition; start=beat; thud=false; }
    internal void Scare(float beats) => scared=beats;
    internal void Cheer(float beats) => joy=beats;
    internal void Soot(float beats) { soot=scared=beats; }

    internal void Tick(double beat,float beats)
    {
        if(act==Act.Gone) return;
        scared-=beats; joy-=beats; soot-=beats; double q=beat-start; float pulse=Beat.Pulse(beat), tilt=(((int)System.Math.Floor(beat)+slot)&1)==0?1:-1, squash=.07f*pulse, turn=2.6f*tilt*pulse, roll=0; V p; V scale=V.one;
        if(act==Act.Board)
        {
            float t=Beat.Clamp(q/.80f); p=V.Lerp(from,DoorStep,t)+V.up*(1.75f*4*t*(1-t)); roll=spin>0?-540*t:-12*Mathf.Sin(Mathf.PI*t); scale=V.one*Mathf.Lerp(1,.62f,Beat.Smooth((t-.6f)/.4f)); if(t>=1) { act=Act.Gone; root.gameObject.SetActive(false); return; }
        }
        else if(act==Act.Splat)
        {
            var wall=DoorStep+new V(0,.1f,-.22f); float t=Beat.Clamp(q/.42f); p=V.Lerp(from,wall,t)+V.up*(1.3f*4*t*(1-t)); if(t>=1) { if(!thud) { thud=true; stage.Thud(root.position+V.up*.9f*size); } float s=Beat.Clamp((q-.42f)/.9f); scale=new V(1.26f-.2f*s,.84f+.1f*s,1); p+=V.down*(.42f*s*s); roll=9*Mathf.Sin((float)q*20)*Beat.Since(q-.42f,5); if(q>1.45f) { float back=Beat.Clamp((q-1.45f)/.75f); p=V.Lerp(p,Slot(slot),back)+V.up*(1.0f*4*back*(1-back)); scale=V.one; if(back>=1) { act=Act.Queue; from=to=Slot(slot); start=-99; } } }
        }
        else { float t=Beat.Snap(q/.42f), u=Beat.Clamp(q/.42f); p=V.LerpUnclamped(from,to,t)+V.up*(.30f*4*u*(1-u)); if(joy>0) { float j=Mathf.Abs(Mathf.Sin((float)beat*Mathf.PI)); p+=V.up*.34f*j; turn=8*tilt*j; } if(soot>0) turn+=5*Mathf.Sin((float)beat*24)*Mathf.Clamp01(soot); }
        root.localPosition=p; var to2=stage.view.transform.position-root.position; to2.y=0; root.rotation=Quaternion.LookRotation(-to2)*Quaternion.Euler(0,0,roll);
        root.localScale=V.Scale(V.one*size,scale); sheet.localScale=new V(1+squash*.5f,1-squash,1); sheet.localRotation=Quaternion.Euler(0,0,turn); head.localRotation=Quaternion.Euler(0,0,-turn*1.5f+1.5f*Mathf.Sin((float)beat*.8f+seed));
        Face(act==Act.Splat && q>.40f || scared>0?1:joy>0 || act==Act.Board?2:0);
    }
}
}
