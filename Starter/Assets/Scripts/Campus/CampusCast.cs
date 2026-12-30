using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace MingChuan.CampusCore
{
    /// 各關的朋友。還沒淨化時被困在紫霧泡泡裡，淨化後在門口做自己的事。要加新角色就在 Roster 加一列。
    internal sealed class CampusCast : MonoBehaviour
    {
        internal enum Act { Shove, Roll, Cook, Keep, Run, Perch, Stamp, Push, Surf, Judge, Lecture, Haunt, Direct, Wade, Fold }
        /// 模型名稱在 Allies.fbx（tools/library_art/gate.py 的 allies）。side 是門口左右、away 是離門多遠。
        internal readonly struct Role
        {
            internal readonly ZoneId id; internal readonly string part; internal readonly Act act; internal readonly float scale,side,away,top; internal readonly string line,prop;
            internal Role(ZoneId id,string part,Act act,float scale,float side,float away,float top,string line,string prop=null) { this.id=id; this.part=part; this.act=act; this.scale=scale; this.side=side; this.away=away; this.top=top; this.line=line; this.prop=prop; }
        }
        internal static readonly Role[] Roster={
            new(ZoneId.Info,"Friend01",Act.Shove,.78f,-3.6f,4.8f,2.0f,"我是「我」。把字推一推，道理就不一樣了。","Friend01_Tile"),
            new(ZoneId.Design,"Friend02",Act.Roll,.78f,3.9f,4.2f,2.0f,"靈感會越滾越大喔，小心別被捲進來！","Friend02_Ball"),
            new(ZoneId.Dining,"Ally03",Act.Cook,.66f,3.5f,3.0f,2.2f,"上菜囉，盤子滑過去，接好！","Friend03_Plate"),
            new(ZoneId.Soccer,"Ally04",Act.Keep,.62f,-4.4f,3.0f,2.4f,"再來一球？我這次八隻手都用。"),
            new(ZoneId.Gym,"Ally05",Act.Run,.74f,4.6f,3.8f,2.2f,"呼、呼……第九十九圈！"),
            new(ZoneId.Library,"Ally06",Act.Perch,.62f,3.7f,2.6f,1.9f,"噓。燈亮了，可以慢慢看書。"),
            new(ZoneId.Tourism,"Ally07",Act.Stamp,.68f,-3.8f,3.0f,2.3f,"歡迎光臨，護照蓋好囉。"),
            new(ZoneId.Technology,"Ally08",Act.Push,.66f,-3.7f,3.6f,2.3f,"嗶。電池充飽，推土去。"),
            new(ZoneId.Network,"Ally09",Act.Surf,.70f,4.0f,3.6f,2.3f,"網路超順！浪頭來了！"),
            new(ZoneId.Society,"Ally10",Act.Judge,.76f,-3.6f,5.2f,2.2f,"本庭宣判：今天天氣很好。"),
            new(ZoneId.Teaching,"Ally11",Act.Lecture,.78f,3.0f,2.8f,2.6f,"教室數過了，這次沒有少一間。"),
            new(ZoneId.Dorm,"Ally12",Act.Haunt,.72f,3.0f,2.8f,2.2f,"昨晚敲門的不是我，是室友。"),
            new(ZoneId.Housing,"Ally13",Act.Direct,.72f,4.7f,4.6f,2.2f,"那箱小心！裡面是貓。"),
            new(ZoneId.Garden,"Ally14",Act.Wade,.72f,-4.4f,2.0f,2.0f,"四季都在，慢慢逛。"),
            new(ZoneId.Side,"Ally16",Act.Fold,.62f,6.2f,3.4f,1.7f,"摺好了，這次不會再散開。")
        };
        sealed class Friend
        {
            internal Role role; internal Transform root,body,bubble,prop; internal List<Material> skins; internal V home; internal float yaw,free,cheer,age; internal bool greeted;
        }
        readonly List<Friend> friends=new();
        CampusStage stage;
        CampusZones zones;
        CampusTalk talk;
        readonly Dictionary<string,(Mesh mesh,Material[] mats,Q turn)> molds=new();

        internal void Begin(CampusStage s,CampusZones z)
        {
            stage=s; zones=z; talk=gameObject.AddComponent<CampusTalk>();
            foreach(var box in new[]{"Allies","CampusCast"}) foreach(var f in Resources.Load<GameObject>(box).GetComponentsInChildren<MeshFilter>())
            {
                var m=f.GetComponent<MeshRenderer>().sharedMaterials; var p=new Material[m.Length];
                for(int i=0;i<m.Length;i++) p[i]=stage.Paper(m[i].name);
                molds[f.name]=(f.sharedMesh,p,Q.Euler(0,180,0)*f.transform.rotation);
            }
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere); var round=ball.GetComponent<MeshFilter>().sharedMesh; ball.SetActive(false); Destroy(ball);
            foreach(var r in Roster)
            {
                var front=zones.fronts[(int)r.id-1]; var f=new Friend{role=r,yaw=front.door.face+180};
                f.home=front.at+front.right*r.side+front.outward*r.away; f.home.y=stage.plan.Height(f.home.x,f.home.z)+.03f;
                f.root=stage.Group("Friend "+r.id,f.home,stage.world); f.body=Puppet(r.part,f.root); f.body.localScale=V.one*r.scale; f.skins=stage.Own(f.body,0);
                f.bubble=stage.Card("Bubble",round,stage.Film(3,Color.white),f.root).transform; f.bubble.localPosition=V.up*r.top*.55f; f.bubble.localScale=V.one*r.top*1.5f;
                f.age=(int)r.id*1.7f; if(r.prop!=null) { f.prop=Puppet(r.prop,f.root); f.prop.localScale=V.one*r.scale; f.skins.AddRange(stage.Own(f.prop,0)); } friends.Add(f);
            }
        }

        internal Transform Puppet(string part,Transform parent)
        {
            var (mesh,mats,turn)=molds[part]; var pivot=new GameObject(part).transform; pivot.SetParent(parent,false);
            var g=new GameObject("Paper",typeof(MeshFilter),typeof(MeshRenderer)).transform; g.SetParent(pivot,false); g.localRotation=turn;
            if(!part.Contains('_')) g.localPosition=V.up*Mathf.Max(0,-mesh.bounds.min.y);        // 02 的狐狸原點在身體中央，墊到腳踩地
            g.GetComponent<MeshFilter>().sharedMesh=mesh; var r=g.GetComponent<MeshRenderer>(); r.sharedMaterials=mats; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            return pivot;
        }

        static float Hop(float k) => Mathf.Floor(k)+Mathf.SmoothStep(0,1,Mathf.Clamp01((k-Mathf.Floor(k))*2.2f));
        internal static bool Flat(Act a) => a is Act.Roll or Act.Stamp or Act.Judge or Act.Lecture or Act.Haunt or Act.Direct;
        internal void Cheer(ZoneId id) { foreach(var f in friends) if(f.role.id==id) f.cheer=3.4f; }
        internal bool Greet(Transform who,float up,string line) { if(talk.Busy) return false; talk.Say(who,up,line); return true; }

        void Update()
        {
            if(!stage.Awake_) return;
            float dt=Time.deltaTime; var player=PlayerContext.Root?PlayerContext.Root.position:V.down*99;
            foreach(var f in friends)
            {
                float wake=zones.fronts[(int)f.role.id-1].wake; f.free=Mathf.MoveTowards(f.free,wake>.3f?1:0,wake>.3f?dt*2.2f:9);
                foreach(var m in f.skins) if(m.HasFloat("_Hold")) m.SetFloat("_Hold",Mathf.Lerp(.72f,0,f.free));
                bool held=f.free<1; f.bubble.gameObject.SetActive(held); f.cheer=Mathf.Max(0,f.cheer-dt);
                if(f.prop) f.prop.gameObject.SetActive(!held);
                if(held)
                {
                    float grow=1+f.free*.6f; f.bubble.localScale=V.one*f.role.top*1.5f*grow; f.bubble.localPosition=V.up*(f.role.top*.62f+.10f*Mathf.Sin(Time.time*.9f+f.age)); f.bubble.localRotation=Q.Euler(0,Time.time*9,0);
                    f.body.localPosition=V.up*(.16f*f.role.top+.10f*Mathf.Sin(Time.time*.9f+f.age)); f.root.rotation=Q.Euler(0,f.yaw,0); f.root.position=f.home; if(Flat(f.role.act)) f.body.rotation=CampusLife.Paper(f.home,f.yaw,Q.Euler(0,f.body.eulerAngles.y,0),dt)*Q.Euler(0,0,6*Mathf.Sin(Time.time*.6f+f.age)); else f.body.localRotation=Q.Euler(0,14*Mathf.Sin(Time.time*.5f+f.age),6*Mathf.Sin(Time.time*.6f+f.age)); continue;
                }
                f.age+=dt; float t=f.age; V p=V.zero; V e=V.zero; float s=1; var face=f.yaw; float d=V.Distance(player,f.root.position);
                switch(f.role.act)
                {
                    case Act.Shove:
                    {
                        // 一格一格把「路」推過去，再繞到另一頭推回來
                        float c=Mathf.Repeat(t*.55f,6); float way=c<3?1:-1,k0=c<3?Hop(c):3-Hop(c-3),block=-1.2f+.8f*k0; f.prop.localPosition=new V(block,0,0); p=new V(block-way*.98f,.07f*Mathf.Abs(Mathf.Sin(t*9)),0); face=f.yaw+(way>0?-90:90); e.x=5;
                        if(c is >2.8f and <3.0f or >5.8f) p.y+=.8f; break;
                    }
                    case Act.Roll: { float a=t*.55f; var q=new V(Mathf.Cos(a)*1.25f,0,Mathf.Sin(a)*.95f); var go=new V(-Mathf.Sin(a),0,Mathf.Cos(a)*.76f).normalized; p=q+V.up*.06f*Mathf.Abs(Mathf.Sin(t*8)); f.prop.localPosition=q+go*1.02f+V.up*.68f; f.prop.localRotation=Q.AngleAxis(dt*52,V.Cross(V.up,go))*f.prop.localRotation; face=f.yaw+Mathf.Atan2(-go.x,-go.z)*Mathf.Rad2Deg; break; }
                    case Act.Cook: { float c=Mathf.Repeat(t,2.6f)/2.6f; e.z=9*Mathf.Sin(t*4.2f); p.y=.05f*Mathf.Abs(Mathf.Sin(t*4.2f)); f.prop.localPosition=new V(-.6f-2.6f*Mathf.Sin(c*Mathf.PI),.92f,.75f); f.prop.localRotation=Q.Euler(0,t*220,0); break; }
                    case Act.Keep: p.x=1.0f*Mathf.Sin(t*1.5f); p.y=.24f*Mathf.Abs(Mathf.Sin(t*3)); e.z=-10*Mathf.Cos(t*1.5f); break;
                    case Act.Run: { float a=t*1.3f; p=new V(Mathf.Cos(a)*1.5f,.20f*Mathf.Abs(Mathf.Sin(t*6)),Mathf.Sin(a)*1.1f); face=-a*Mathf.Rad2Deg+180; s=1+.06f*Mathf.Sin(t*12); break; }
                    case Act.Perch: e.y=26*Mathf.Round(Mathf.Sin(t*.7f)*1.2f); p.y=.03f*Mathf.Sin(t*2); break;
                    case Act.Stamp: { float c=Mathf.Repeat(t,2.2f); e.x=c<.25f?-14*Mathf.Sin(c/.25f*Mathf.PI):0; p.y=c<.25f?.12f*Mathf.Sin(c/.25f*Mathf.PI):0; e.z=3*Mathf.Sin(t); break; }
                    case Act.Push: { float c=Mathf.PingPong(t*.8f,2.4f)-1.2f; p.x=c; face=f.yaw+(Mathf.Repeat(t*.8f,4.8f)<2.4f?-90:90); e.x=2*Mathf.Sin(t*14); break; }
                    case Act.Surf: { p=new V(1.4f*Mathf.Sin(t*.9f),.35f+.16f*Mathf.Sin(t*2.7f),.5f*Mathf.Cos(t*.9f)); e.z=-14*Mathf.Cos(t*.9f); break; }
                    case Act.Judge: { float c=Mathf.Repeat(t,2.8f); p.y=c<.4f?.16f*Mathf.Sin(c/.4f*Mathf.PI):0; e.x=c>.4f&&c<.6f?9:0; break; }
                    case Act.Lecture: p.x=.9f*Mathf.Sin(t*.6f); e.z=4*Mathf.Sin(t*2.4f); p.y=.05f*Mathf.Abs(Mathf.Sin(t*2.4f)); break;
                    case Act.Haunt: p=new V(.7f*Mathf.Sin(t*.8f),.22f+.14f*Mathf.Sin(t*1.7f),0); e.z=8*Mathf.Sin(t*1.1f); break;
                    case Act.Direct: e.y=22*Mathf.Sin(t*1.8f); p.y=.10f*Mathf.Abs(Mathf.Sin(t*3.6f)); break;
                    case Act.Wade: e.x=Mathf.Repeat(t,5)<1?20*Mathf.Sin(Mathf.Repeat(t,5)*Mathf.PI):0; p.x=.4f*Mathf.Sin(t*.4f); break;
                    case Act.Fold: p.y=.45f+.25f*Mathf.Sin(t*2.2f); e.z=7*Mathf.Sin(t*2.2f); break;
                }
                if(d<4.2f && f.role.act is not (Act.Shove or Act.Roll or Act.Run)) { var to=player-f.root.position; face=Mathf.LerpAngle(face,Mathf.Atan2(-to.x,-to.z)*Mathf.Rad2Deg,.85f); }
                if(f.cheer>0) { p.y+=.55f*Mathf.Abs(Mathf.Sin(t*8)); e.z+=10*Mathf.Sin(t*8); }
                s*=1+.012f*Mathf.Sin(t*3);
                f.body.localPosition=p; f.root.rotation=Q.Euler(0,f.yaw,0);
                if(Flat(f.role.act)) { var q=CampusLife.Paper(f.root.position,face+e.y,Q.Euler(0,f.body.eulerAngles.y,0),dt); f.body.rotation=q*Q.Euler(e.x,0,e.z); }
                else f.body.localRotation=Q.Slerp(f.body.localRotation,Q.Euler(e.x,Mathf.DeltaAngle(f.yaw,face)+e.y,e.z),1-Mathf.Exp(-9*dt));
                f.body.localScale=new V(2-s,s,2-s)*f.role.scale; f.root.position=f.home;
                if(d<3.6f && !f.greeted && !PurificationDirector.Playing) f.greeted=Greet(f.root,f.role.top+.28f,f.role.line);
                else if(d>9) f.greeted=false;
            }
        }
    }
}
