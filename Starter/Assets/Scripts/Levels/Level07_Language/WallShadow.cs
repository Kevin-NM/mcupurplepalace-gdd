using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 停電時布幕上的影子。夜班要靠影子認出紫霧，可是手機的燈不投影子，陰影關掉時也沒有，這時就自己把剪影畫在布幕上。
/// 旅客和布幕都是平的紙，從手電筒看過去只是放大，所以把每一片紙照著光的方向放大、壓平貼上去就和真的影子一樣。
internal sealed class WallShadow
{
    const float Wall=3.66f;      // 布幕正面
    readonly CustomsStage stage; readonly Transform root; readonly Material ink; readonly List<(MeshRenderer from,Transform to)> parts=new();
    PaperTraveler who; bool ghost;

    internal WallShadow(CustomsStage s) { stage=s; root=s.Group("Wall shadow",Vector3.zero); ink=s.Ink(0,null,new Color(.05f,.04f,.10f,0)); }
    internal int Shown { get; private set; }

    /// top 是布幕現在升到多高，超出的部分不畫。
    internal void Tick(PaperTraveler guest,Vector3 lamp,float dark,float top)
    {
        bool on=guest && dark>.02f && !Fidelity.LampShadows; Shown=0;
        if(root.gameObject.activeSelf!=on) root.gameObject.SetActive(on); if(!on) return;
        if(who!=guest || ghost!=guest.Haunted) Copy(guest);
        float k=(Wall-lamp.z)/Mathf.Max(.1f,guest.transform.localPosition.z-lamp.z);
        root.localPosition=new Vector3(lamp.x*(1-k),lamp.y*(1-k),Wall); root.localScale=new Vector3(k,k,.002f);
        ink.SetColor("_Color",new Color(.16f,.14f,.22f,Mathf.Clamp01(dark*1.4f))); ink.SetFloat("_Ceil",top);
        foreach(var (from,to) in parts)
        {
            bool live=from && from.gameObject.activeInHierarchy; if(to.gameObject.activeSelf!=live) to.gameObject.SetActive(live); if(!live) continue; Shown++;
            var t=from.transform; to.localPosition=stage.transform.InverseTransformPoint(t.position)-Vector3.forward*guest.transform.localPosition.z; to.localRotation=Quaternion.Inverse(stage.transform.rotation)*t.rotation; to.localScale=t.lossyScale;
        }
    }

    void Copy(PaperTraveler guest)
    {
        foreach(var p in parts) if(p.to) Object.Destroy(p.to.gameObject); parts.Clear(); who=guest; ghost=guest.Haunted;
        foreach(var group in guest.Outline) foreach(var r in group.GetComponentsInChildren<MeshRenderer>(true))
        {
            // 附身之前就在身上的零件不算，紫霧的影子只有紫霧
            if(!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
            var g=new GameObject("Shadow of "+r.name,typeof(MeshFilter),typeof(MeshRenderer)); g.transform.SetParent(root,false); g.GetComponent<MeshFilter>().sharedMesh=f.sharedMesh;
            var m=new Material[f.sharedMesh.subMeshCount]; for(int i=0;i<m.Length;i++) m[i]=ink; var q=g.GetComponent<MeshRenderer>(); q.sharedMaterials=m; q.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; q.receiveShadows=false; parts.Add((r,g.transform));
        }
    }
}
}
