using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

namespace MingChuan.CampusCore
{
    /// 主校園的舞台：載入模型、換上會被紫霧侵蝕的材質、鋪碰撞、種樹。關卡進行中整個收起來。
    internal sealed class CampusStage : PaintedStage
    {
        internal static CampusStage Instance { get; private set; }
        internal CampusPlan plan;
        internal CampusFog fog;
        internal SoundBoard sound;
        internal Transform world;                                   // 看得到的東西，關卡或宮殿內會關掉
        internal readonly Dictionary<string,Transform> parts=new();
        readonly Dictionary<string,Material> papers=new();
        internal T Hold<T>(T item) where T:UnityEngine.Object => Keep(item);
        internal bool Awake_ => world && world.gameObject.activeSelf;

        void Awake()
        {
            Instance=this;
            transform.position=V.zero;
            plan=CampusPlan.Load();
            world=Group("World",V.zero);
            soft=Resources.Load<Texture2D>("LibSoft");
            Solid();
            fog=gameObject.AddComponent<CampusFog>();
            fog.Begin(plan);
            sound=SoundBoard.Open(transform,"Campus"); gameObject.AddComponent<CampusSteps>().stage=this;
            foreach(var n in new[]{"CampusLand","CampusYard","CampusFar","CampusBeds"}) Bring(n);
            for(int i=1;i<=17;i++) Bring($"CampusZ{i:00}");
            Plant();
            gameObject.AddComponent<CampusDaylight>();
            gameObject.AddComponent<CampusZones>().Begin(this);
            gameObject.AddComponent<CampusLife>().Begin(this);
        }

        protected override void OnDestroy() { if(Instance==this) Instance=null; base.OnDestroy(); }

        // ---------------------------------------------------------------- 材質
        static readonly string[] Kinds={"","LibCampWin","LibCampLamp","LibCampLeaf","LibCampPetal","LibCampGrass","LibCampGround","LibCampFar","LibCampCrystal","LibCampFibre","LibCampWater","LibCampCloud","LibCampTown"};
        internal Material Paper(string name)
        {
            if(papers.TryGetValue(name,out var m)) return m;
            if(name=="LibCampVeil") return papers[name]=Film(0,Color.white);
            var like=Paint(name);
            m=Keep(new Material(Resources.Load<Shader>("LibraryCampus")));
            foreach(var p in new[]{"_Spec","_Gloss","_Metal","_Emit","_Rim"}) m.SetFloat(p,like.GetFloat(p));
            var map=like.GetTexture("_BaseMap");
            if(map) m.SetTexture("_BaseMap",map);
            m.SetFloat("_Hold",-1);
            int kind=Mathf.Max(0,Array.IndexOf(Kinds,name));
            m.SetFloat("_Kind",kind);
            switch(name)
            {
                case "LibCampGround":
                    m.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibMeadow1"));
                    m.SetTexture("_Mask",Mask());
                    m.SetTexture("_Road",Resources.Load<Texture2D>("LibStopRoad"));
                    m.SetTexture("_Pave",Resources.Load<Texture2D>("LibPaver"));
                    m.SetTexture("_Slab",Resources.Load<Texture2D>("LibSlab"));
                    m.SetFloat("_Spec",.05f);
                    break;
                case "LibCampSign": m.SetFloat("_Spec",.10f); m.SetFloat("_Emit",.10f); break;
                case "LibGateName": m.SetFloat("_Emit",.30f); m.SetFloat("_Spec",.5f); break;
                case "LibCampLeaf": case "LibCampGrass": case "LibCampPetal": m.SetFloat("_Spec",.03f); m.SetFloat("_Rim",.35f); break;
                case "LibGlow": m.SetFloat("_Emit",.42f); break;
                case "LibRoofTile": m.SetFloat("_Spec",.35f); m.SetFloat("_Gloss",30); break;
                case "LibGlobe": m.SetFloat("_Emit",.12f); break;
            }
            return papers[name]=m;
        }

        internal Material Film(float mode,Color color)
        {
            var m=Keep(new Material(Resources.Load<Shader>("LibraryCampusVeil")));
            m.SetFloat("_Mode",mode); m.SetColor("_Color",color); m.SetFloat("_State",1);
            return m;
        }

        Texture2D Mask()
        {
            var t=Keep(new Texture2D(1024,2048,TextureFormat.RGBA32,true,true){name="Campus ground plan",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=8});
            t.SetPixelData(Resources.Load<TextAsset>("CampusGround").bytes,0);
            t.Apply(true,true);
            return t;
        }

        /// 同一個零件自己拿一份材質，單獨控制生病的程度。
        internal List<Material> Own(Transform t,float hold)
        {
            var made=new Dictionary<Material,Material>();
            foreach(var r in t.GetComponentsInChildren<Renderer>(true))
            {
                var ms=r.sharedMaterials;
                for(int i=0;i<ms.Length;i++)
                {
                    if(!made.TryGetValue(ms[i],out var mine)) { made[ms[i]]=mine=Own(ms[i]); if(mine.HasFloat("_Hold")) mine.SetFloat("_Hold",hold); }
                    ms[i]=mine;
                }
                r.sharedMaterials=ms;
            }
            return made.Values.ToList();
        }

        /// 共用角色（小熊）在校園裡也要用會被紫霧影響的材質。
        internal override Transform Load(string resource) => Bring(resource);

        internal Transform Bring(string resource,Transform parent=null)
        {
            var prefab=Resources.Load<GameObject>(resource);
            if(!prefab) { Debug.LogWarning("Campus model missing: "+resource); return null; }
            var t=Instantiate(prefab,parent?parent:world).transform;
            t.localPosition=V.zero;
            t.localRotation=Quaternion.Euler(0,180,0)*t.localRotation;
            foreach(var r in t.GetComponentsInChildren<Renderer>())
            {
                var m=r.sharedMaterials;
                for(int i=0;i<m.Length;i++) m[i]=Paper(m[i].name);
                r.sharedMaterials=m;
                string n=r.name;
                bool flat=n.StartsWith("Ground") || n.StartsWith("Plaza") || n.StartsWith("Grass") || n.StartsWith("Bloom") || n.StartsWith("Lawns") || n.StartsWith("Ridge") || n.StartsWith("Cloud") || n.StartsWith("Town") || n.StartsWith("Rainbow") || n.EndsWith("Veil") || n.EndsWith("Water");
                r.shadowCastingMode=flat?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
                parts[n]=r.transform;
            }
            return t;
        }

        /// 把匯入的零件換到沒有旋轉的支點底下，之後可以直接用校園座標轉它。
        internal Transform Pivot(string name)
        {
            if(!parts.TryGetValue(name,out var part)) return null;
            if(part.parent && part.parent.name==name+" pivot") return part.parent;
            var pivot=new GameObject(name+" pivot").transform;
            pivot.SetParent(world,false);
            pivot.position=part.position;
            part.SetParent(pivot,true);
            return pivot;
        }

        // ---------------------------------------------------------------- 碰撞
        void Solid()
        {
            var solid=Group("Solid",V.zero);
            foreach(var h in plan.hits)
            {
                var g=new GameObject(h.soft>0?"Step":"Wall");
                g.transform.SetParent(solid,false);
                g.transform.SetPositionAndRotation(new V(h.x,h.y,h.z),Quaternion.Euler(0,h.yaw,0));
                if(h.r>0) { var c=g.AddComponent<CapsuleCollider>(); c.radius=h.r; c.height=h.h+h.r*2; }
                else g.AddComponent<BoxCollider>().size=new V(h.w,h.h,h.d);
            }
            int nx=plan.nx,nz=plan.nz;
            var v=new V[nx*nz];
            for(int j=0;j<nz;j++) for(int i=0;i<nx;i++) v[j*nx+i]=new V(plan.x0+i,plan.heights[j*nx+i],plan.z0+j);
            var t=new int[(nx-1)*(nz-1)*6];
            for(int j=0,k=0;j<nz-1;j++) for(int i=0;i<nx-1;i++)
            {
                int a=j*nx+i;
                t[k++]=a; t[k++]=a+nx+1; t[k++]=a+1; t[k++]=a; t[k++]=a+nx; t[k++]=a+nx+1;
            }
            var m=Keep(new Mesh{name="Campus ground",indexFormat=IndexFormat.UInt32,vertices=v,triangles=t});
            m.RecalculateNormals();
            var land=new GameObject("Ground");
            land.transform.SetParent(solid,false);
            land.AddComponent<MeshCollider>().sharedMesh=m;
        }

        // ---------------------------------------------------------------- 樹
        void Plant()
        {
            var kinds=new Dictionary<string,(Mesh mesh,Material[] mats)>();
            foreach(var f in Resources.Load<GameObject>("CampusTrees").GetComponentsInChildren<MeshFilter>())
                kinds[f.name]=(f.sharedMesh,f.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>Paper(m.name)).ToArray());
            var fix=Resources.Load<GameObject>("CampusTrees").GetComponentsInChildren<MeshFilter>()[0].transform.rotation;
            var grove=Group("Trees",V.zero,world);
            foreach(var t in plan.green.trees)
            {
                var (mesh,mats)=kinds["Tree"+t.k];
                var g=new GameObject(t.k,typeof(MeshFilter),typeof(MeshRenderer));
                g.transform.SetParent(grove,false);
                g.transform.SetPositionAndRotation(new V(t.x,t.y,t.z),Quaternion.Euler(0,t.a,0)*fix);
                g.transform.localScale=V.one*t.s;
                g.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=g.GetComponent<MeshRenderer>();
                r.sharedMaterials=mats;
                r.shadowCastingMode=ShadowCastingMode.TwoSided;
            }
            foreach(var w in plan.green.woods.GroupBy(w=>w.k))
            {
                var (mesh,mats)=kinds[w.Key];
                // 坡上的樹林合成幾大塊，遠遠看而已，不必一棵一棵畫
                foreach(var patch in w.GroupBy(t=>((int)((t.x+400)/90),(int)((t.z+400)/90))))
                {
                    var parts=patch.SelectMany(t=>Enumerable.Range(0,mesh.subMeshCount).Select(s=>(s,new CombineInstance{mesh=mesh,subMeshIndex=s,transform=Matrix4x4.TRS(new V(t.x,t.y,t.z),Quaternion.Euler(0,t.a,0)*fix,V.one*t.s)})));
                    foreach(var layer in parts.GroupBy(q=>q.s))
                    {
                        var block=Hold(new Mesh{name="Woods",indexFormat=IndexFormat.UInt32});
                        block.CombineMeshes(layer.Select(q=>q.Item2).ToArray());
                        block.UploadMeshData(true);
                        var g=new GameObject("Woods",typeof(MeshFilter),typeof(MeshRenderer));
                        g.transform.SetParent(grove,false);
                        g.GetComponent<MeshFilter>().sharedMesh=block;
                        g.GetComponent<MeshRenderer>().sharedMaterial=mats[layer.Key];
                        g.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                    }
                }
            }
        }

        void Update()
        {
            bool outside=PlayerContext.Zone==PalaceId.None && !(CampusZoneRegistry.Instance && CampusZoneRegistry.Instance.InChallenge);
            if(world.gameObject.activeSelf!=outside) world.gameObject.SetActive(outside);
            // 萬一掉到地底下，送回最近的門口
            var player=PlayerContext.Root;
            if(!outside || !player || !CampusZoneRegistry.Instance || player.position.y>plan.Height(player.position.x,player.position.z)-2.5f) return;
            var near=CampusZoneRegistry.Instance.zones.OrderBy(z=>(z.spawn-player.position).sqrMagnitude).First();
            Debug.LogWarning($"Campus rescue from {player.position} to {near.name}");
            PlayerContext.Teleport(near.spawn,near.yaw);
        }
    }
}
