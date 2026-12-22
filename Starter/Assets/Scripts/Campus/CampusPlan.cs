using System;
using UnityEngine;

namespace MingChuan.CampusCore
{
    /// 校園配置。座標、門口、碰撞與高度都來自 tools/library_art/campus_map.py，不要在這裡手改數字。
    [Serializable]
    internal sealed class CampusPlan
    {
        [Serializable] internal struct Hit { public float x,y,z,w,d,h,yaw,r; public int soft; }
        [Serializable] internal struct Door { public int id; public float x,y,z,face,sx,sz,bx,bz,bw,bd,reach; public string title; }
        [Serializable] internal struct Spot { public float x,y; }
        [Serializable] internal struct Plant { public string k; public float x,y,z,s,a; }
        [Serializable] internal sealed class Green { public Plant[] trees=null,woods=null; }

        public int x0=0,z0=0,nx=0,nz=0;
        public Hit[] hits=null;
        public Door[] doors=null;
        public Spot[] road=null;
        internal float[] heights;
        internal Green green;

        static CampusPlan loaded;
        internal static CampusPlan Load()
        {
            if(loaded!=null) return loaded;
            loaded=JsonUtility.FromJson<CampusPlan>(Resources.Load<TextAsset>("CampusLayout").text);
            loaded.green=JsonUtility.FromJson<Green>(Resources.Load<TextAsset>("CampusTreesPlan").text);
            var raw=Resources.Load<TextAsset>("CampusHeights").bytes;
            loaded.heights=new float[raw.Length/4];
            Buffer.BlockCopy(raw,0,loaded.heights,0,raw.Length);
            return loaded;
        }

        internal Door At(ZoneId id) => doors[(int)id-1];

        /// 地面高度，和走路用的碰撞網格同一組三角形。
        internal float Height(float x,float z)
        {
            float u=Mathf.Clamp(x-x0,0,nx-1.001f),v=Mathf.Clamp(z-z0,0,nz-1.001f);
            int i=(int)u,j=(int)v;
            u-=i; v-=j;
            float a=heights[j*nx+i],b=heights[j*nx+i+1],c=heights[(j+1)*nx+i],d=heights[(j+1)*nx+i+1];
            return u>v ? a+(b-a)*u+(d-b)*v : a+(d-c)*u+(c-a)*v;
        }

        /// 找得到地、也容得下人嗎？舊存檔和卡住時都問這裡。
        internal bool Free(Vector3 p,out Vector3 feet)
        {
            feet=p;
            if(p.x<-54.5f || p.x>32.4f || p.z<-15 || p.z>140.6f) return false;
            float ground=Height(p.x,p.z);
            if(!Physics.Raycast(new Vector3(p.x,Mathf.Max(p.y,ground)+1.2f,p.z),Vector3.down,out var hit,3.5f,~0,QueryTriggerInteraction.Ignore)) return false;
            if(Mathf.Abs(hit.point.y-ground)>1.3f) return false;
            feet=hit.point+Vector3.up*.05f;
            foreach(var c in Physics.OverlapCapsule(feet+Vector3.up*.45f,feet+Vector3.up*1.45f,.34f,~0,QueryTriggerInteraction.Ignore))
                if(!PlayerContext.IsPlayer(c) && !c.GetComponent<CampusZoneEntrance>() && !c.attachedRigidbody) return false;
            return true;
        }

        /// 舊配置的存檔（version 1）只看當時離哪一棟最近，改站到那一棟門口。
        static readonly Vector2[] Old={new(13,32),new(-24,44),new(9,45),new(-8,14),new(-6.5f,31),new(-7.5f,45),new(-5,57),new(8,24),new(-16,55),
            new(11,12),new(-5,61),new(-21,25),new(-22,13),new(-7.5f,40),new(-18.65f,14),new(-17,-1),new(0,-1)};
        internal static ZoneId OldPlace(Vector3 p)
        {
            int best=16;
            for(int i=0;i<Old.Length;i++) if((Old[i]-new Vector2(p.x,p.z)).sqrMagnitude<(Old[best]-new Vector2(p.x,p.z)).sqrMagnitude) best=i;
            return (ZoneId)(best+1);
        }
    }
}
