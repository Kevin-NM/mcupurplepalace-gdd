using TMPro;
using UnityEngine;

namespace MingChuan.CampusCore
{
    public sealed class CampusZoneEntrance : MonoBehaviour, IClickable
    {
        CampusZoneRegistry registry;
        ZoneRuntimeData zone;
        Material tint,veil;
        GameObject barrier;
        ParticleSystem mist;
        Transform seal;
        TextMeshPro caption;
        float burst=-5;
        public bool CanClick=>!PlayerContext.PanelOpen && PlayerContext.Zone==PalaceId.None;
        public string Prompt=>zone.state==ZoneState.Locked ? "查看封鎖" :
            (zone.state==ZoneState.Purified ? "重玩" : "挑戰")+zone.name;
        public void OnClick(Vector3 point)=>registry.Enter(zone);

        public void Bind(CampusZoneRegistry owner,ZoneRuntimeData data)
        {
            registry=owner;
            zone=data;
            var p=data.location;
            float yaw=0;
            switch(data.id)
            {
                case ZoneId.Soccer: p=new(-2.9f,13); yaw=-90; break;
                case ZoneId.Garden: p=new(-7.5f,39.5f); break;
                case ZoneId.Gate: p=new(-1.45f,.7f); yaw=180; break;
                case ZoneId.Side: p=new(-17,.7f); yaw=180; break;
                case ZoneId.Stop: p.x+=1; yaw=-90; break;
                case ZoneId.Housing: p+=new Vector2(3,3.7f); yaw=-90; break;
                case ZoneId.Dorm: p.x+=2.8f; yaw=-90; break;
                case ZoneId.Technology: case ZoneId.Society: p.x-=3.2f; yaw=90; break;
                case ZoneId.Teaching: p.x+=6.8f; yaw=90; break;
                default: p.y-=data.id==ZoneId.Gym ? 4.1f : 3.1f; break;
            }
            transform.SetPositionAndRotation(new(p.x,CampusArchitecture.Grade(p.y),p.y),Quaternion.Euler(0,yaw,0));
            data.spawn=transform.position-transform.forward*2.65f;
            data.spawn.y=CampusArchitecture.Grade(data.spawn.z)+.09f;
            data.yaw=yaw;
            tint=new Material(Resources.Load<Material>("FogPaper"));
            seal=new GameObject("封印").transform;
            seal.SetParent(transform,false);
            seal.localPosition=Vector3.up*1.45f;
            for(int i=0;i<8;i++)
            {
                var shard=GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.GetComponent<Collider>().enabled=false;
                shard.transform.SetParent(seal,false);
                shard.transform.localRotation=Quaternion.Euler(0,0,i*45);
                shard.transform.localPosition=shard.transform.up*.45f;
                shard.transform.localScale=new(.33f,.08f,.1f);
                shard.GetComponent<Renderer>().sharedMaterial=tint;
            }
            var box=gameObject.AddComponent<BoxCollider>();
            box.center=Vector3.up*1.42f;
            box.size=new(1.15f,1.85f,.17f);
            if (PlayerContext.Root && PlayerContext.Root.TryGetComponent<CharacterController>(out var player))
                Physics.IgnoreCollision(box,player);
            caption=new GameObject("區域").AddComponent<TextMeshPro>();
            caption.transform.SetParent(transform,false);
            caption.transform.localPosition=Vector3.up*2.32f;
            caption.font=owner.Font;
            caption.alignment=TextAlignmentOptions.Center;
            caption.fontSize=2;
            caption.rectTransform.sizeDelta=new(3.6f,.7f);
            BuildMist();
            owner.OnZoneStateChanged+=Refresh;
            Refresh(data);
        }

        void BuildMist()
        {
            barrier=GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.GetComponent<Collider>().enabled=false;
            barrier.transform.SetParent(transform,false);
            barrier.transform.localPosition=Vector3.up*1.28f;
            barrier.transform.localScale=new(1.65f,2.56f,.04f);
            veil=new Material(Resources.Load<Material>("FogVeil"));
            veil.SetColor("_BaseColor",new Color(.44f,.13f,.77f,.52f));
            barrier.GetComponent<Renderer>().sharedMaterial=veil;
            mist=new GameObject("紫霧紙屑").AddComponent<ParticleSystem>();
            mist.transform.SetParent(transform,false);
            mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=mist.main;
            main.startLifetime=2.4f;
            main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(.04f,.15f);
            main.gravityModifier=-.09f;
            var shape=mist.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new(2.4f,.2f,.72f);
            var renderer=mist.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=barrier.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterial=tint;
        }

        void Refresh(ZoneRuntimeData z)
        {
            if (z!=zone) return;
            bool clean=z.state==ZoneState.Purified;
            barrier.SetActive(z.state==ZoneState.Locked);
            if (clean)
            {
                burst=Time.time;
                mist.Stop();
                mist.Emit(48);
            }
            else mist.Play();
            foreach(Transform shard in seal)
                shard.localScale=clean ? new(.21f,.48f,.08f) : new(.33f,.08f,.1f);
            caption.text=z.name+"\n"+(clean ? "已淨化" : z.state==ZoneState.Locked ? "紫霧封鎖" : "進入挑戰");
            tint.SetColor("_BaseColor",clean ? new Color(.24f,1,.67f) : new Color(.62f,.27f,1));
        }

        void Update()
        {
            float t=Time.time;
            seal.localRotation=Quaternion.Euler(0,0,t*24);
            seal.localScale=Vector3.one*(1+.06f*Mathf.Sin(t*3)+Mathf.Max(0,1-(t-burst)/1.5f));
            if (PlayerContext.Root) caption.transform.rotation=PlayerContext.Root.rotation;
        }

        void OnDestroy()
        {
            if (registry) registry.OnZoneStateChanged-=Refresh;
            if (tint) Destroy(tint);
            if (veil) Destroy(veil);
        }
    }
}
