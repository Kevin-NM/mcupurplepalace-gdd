using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Random=UnityEngine.Random;

namespace MingChuan.CampusCore
{
    /// 17 區在校園裡的樣子：門上的紫霧、結晶、屋頂的主題裝置，以及被困住與放出來的朋友。
    internal sealed class CampusZones : MonoBehaviour
    {
        internal sealed class Front
        {
            internal ZoneId id;
            internal CampusPlan.Door door;
            internal V at,outward,right;
            internal Material veil;
            internal readonly List<(Transform t,float far,float spin)> shards=new();
            internal float wake;                                      // 0 被紫霧佔著，1 完全醒來
            internal bool clean,open=true;
            internal ParticleSystem burst;
        }
        internal readonly Front[] fronts=new Front[17];
        CampusStage stage;
        CampusZoneRegistry registry;
        CampusGadgets gadgets;
        CampusCast cast;
        ParticleSystem confetti,dust;
        readonly HashSet<ZoneId> staged=new();
        AudioSource voice;
        Renderer film;
        AudioClip chime;

        internal void Begin(CampusStage owner)
        {
            stage=owner;
            for(int i=0;i<17;i++)
            {
                var d=stage.plan.doors[i];
                var f=fronts[i]=new Front{id=(ZoneId)(i+1),door=d,at=new V(d.x,d.y,d.z)};
                f.outward=Q.Euler(0,d.face,0)*V.forward; f.right=Q.Euler(0,d.face,0)*V.left;
                if(stage.parts.TryGetValue($"Z{i+1:00}_Veil",out var veil))
                {
                    f.veil=stage.Own(stage.Paper("LibCampVeil"));
                    veil.GetComponent<Renderer>().sharedMaterial=f.veil;
                    if(i==16) film=veil.GetComponent<Renderer>();
                }
                for(int k=0;k<8;k++)
                {
                    var p=stage.Pivot($"Z{i+1:00}_Fog{k}");
                    if(p) f.shards.Add((p,V.Distance(p.position,f.at),Random.Range(-40f,40f)));
                }
            }
            confetti=stage.Puffs("Confetti",new Color(1,.9f,.7f),3.2f,.16f,7,.35f,"LibCard");
            dust=stage.Puffs("Fog dust",new Color(.62f,.30f,1f),1.6f,.9f,4,-.05f);
            gadgets=gameObject.AddComponent<CampusGadgets>(); gadgets.Begin(stage,this);
            cast=gameObject.AddComponent<CampusCast>(); cast.Begin(stage,this);
            voice=gameObject.AddComponent<AudioSource>(); voice.playOnAwake=false; voice.volume=.5f;
            chime=StageSound.Make("campus wakes",2.4f,(t,n)=>.16f*(StageSound.Pluck(t,0,523,3)+StageSound.Pluck(t,.12f,659,3)+StageSound.Pluck(t,.24f,784,3)+StageSound.Pluck(t,.40f,1047,2.2f))+.10f*n*Mathf.Exp(-t*3));
        }

        internal void Listen(CampusZoneRegistry r)
        {
            registry=r;
            r.OnZoneStateChanged+=Changed;
            foreach(var z in r.zones) Apply(z.id,z.state==ZoneState.Purified,true);
            foreach(var z in r.zones) fronts[(int)z.id-1].open=z.state!=ZoneState.Locked;
        }

        /// 只換外觀、不碰進度：封面照存檔的紀錄佈置校園。
        internal void Preview(int mask)
        {
            int n=0; for(int i=1;i<=17;i++) if((mask&(1<<i))!=0) n++;
            foreach(var f in fronts) { bool clean=(mask&(1<<(int)f.id))!=0; Apply(f.id,clean,true); f.open=f.id!=ZoneId.Gate || clean || !registry || n>=registry.requiredPurifiedForBoss; }
        }
        /// 外觀回到目前的遊戲進度。
        internal void Sync()
        {
            if(!registry) return;
            foreach(var z in registry.zones) { Apply(z.id,z.state==ZoneState.Purified,true); fronts[(int)z.id-1].open=z.state!=ZoneState.Locked; }
        }

        void OnDestroy() { if(registry) registry.OnZoneStateChanged-=Changed; if(chime) Destroy(chime); }

        void Changed(ZoneRuntimeData z)
        {
            var f=fronts[(int)z.id-1];
            f.open=z.state!=ZoneState.Locked;
            bool now=registry.Restoring;
            if(z.state!=ZoneState.Purified) { staged.Remove(z.id); Apply(z.id,false,true); return; }
            if(now) { Apply(z.id,true,true); return; }
            if(f.clean || staged.Contains(z.id)) return;               // 02、03 的演出已經從傳送門開始
            staged.Add(z.id);
            if(!PurificationDirector.Begin(z.id)) Apply(z.id,true,false);
        }

        /// 演出走到爆開的那一刻。
        internal void Purify(ZoneId id)
        {
            staged.Add(id);
            Apply(id,true,false);
            var f=fronts[(int)id-1];
            PaintedStage.Burst(dust,f.at+V.up*1.8f+f.outward*.6f,60);
            PaintedStage.Burst(confetti,f.at+V.up*3.2f+f.outward*1.6f,70);
            if(!Application.isBatchMode) voice.PlayOneShot(chime);
            cast.Cheer(id);
        }

        void Apply(ZoneId id,bool clean,bool now)
        {
            var f=fronts[(int)id-1];
            f.clean=clean;
            if(now) f.wake=clean?1:0;
            stage.fog.Set(id,clean,now);
            if(!now) return;
            foreach(var (t,_,_) in f.shards) { t.gameObject.SetActive(!clean); t.localScale=V.one; t.localRotation=Q.identity; }
        }

        /// 淨化演出的鏡位：門口正前方偏一側，退到看得見屋頂裝置。
        internal (V eye,V look) Vantage(ZoneId id)
        {
            var f=fronts[(int)id-1];
            (float back,float side,float up,float high)=id switch
            {
                ZoneId.Info=>(17,-7,4.2f,8.5f), ZoneId.Design=>(18,6,4.6f,9), ZoneId.Dining=>(17,-7,4.4f,8), ZoneId.Soccer=>(13,9,5.5f,3.4f),
                ZoneId.Gym=>(17,8,4.4f,8), ZoneId.Library=>(18,7,5.2f,10), ZoneId.Tourism=>(16,-8,4.2f,9), ZoneId.Technology=>(17,9,4,10.5f),
                ZoneId.Network=>(19,-8,5,8), ZoneId.Society=>(18,-7,4.2f,9.5f), ZoneId.Teaching=>(17,7,4.2f,11), ZoneId.Dorm=>(16,-8,4.2f,8.5f),
                ZoneId.Housing=>(18,6,4.2f,9.5f), ZoneId.Garden=>(9,-5,3.6f,4), ZoneId.Stop=>(14,-6,3.4f,3.4f), ZoneId.Side=>(15,5,3.4f,4.6f), _=>(17,4,3.6f,3.8f)
            };
            // 同一組鏡位試幾個變化，挑樹葉擋最少的
            var look=f.at+V.up*high*.72f; var eye=f.at; float least=float.MaxValue;
            foreach(float s in new[]{1f,-1f,.45f,-.45f,1.35f}) foreach(float b in new[]{0f,-2.5f,-5f,2f})
            {
                var p=f.at+f.outward*(back+b)+f.right*side*s+V.up*up; p.y=Mathf.Max(p.y,stage.plan.Height(p.x,p.z)+2.2f);
                float cost=Mathf.Abs(b)*.25f+(s==1?0:s==-1?.4f:.9f);
                foreach(var t in stage.plan.green.trees)
                {
                    var c=new V(t.x,t.y+4.6f*t.s,t.z); float k=Mathf.Clamp01(V.Dot(c-p,look-p)/(look-p).sqrMagnitude),d=V.Distance(c,V.Lerp(p,look,k)),r=2.9f*t.s+.4f;
                    if(k<.8f && d<r) cost+=(r-d)*(k<.25f?6:2.2f);
                }
                if(cost<least) { least=cost; eye=p; }
            }
            return (eye,look);
        }

        void Update()
        {
            if(!stage.Awake_) return;
            float dt=Time.deltaTime;
            foreach(var f in fronts)
            {
                f.wake=Mathf.MoveTowards(f.wake,f.clean && stage.fog.Reached(f.id,4)?1:f.clean?f.wake:0,dt*.8f);
                if(f.veil) f.veil.SetFloat("_State",f.clean?2:f.open?1:0);
                if(f.id==ZoneId.Gate && film) film.enabled=!f.clean;
                if(!f.clean) continue;
                foreach(var (t,far,spin) in f.shards)
                {
                    if(!t.gameObject.activeSelf || !stage.fog.Reached(f.id,far*.8f)) continue;
                    float k=t.localScale.x-dt*2.6f;
                    if(k>.02f) { t.localScale=V.one*k; t.Rotate(0,spin*dt*6,0); }
                    else { t.gameObject.SetActive(false); PaintedStage.Burst(dust,t.position+V.up*.6f,10); }
                }
            }
        }
    }
}
