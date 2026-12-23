using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level16_Side
{
/// 翻頁的鏡頭：3D 在背後俯看街道，2D 轉到正側面。兩者之間的投影是連續的，腳下那一頁的大小從頭到尾不會跳。
internal sealed class FoldLens
{
    internal const float Deep3=9.4f, Fov3=45, Half2=4.9f, Reach2=26;
    readonly Camera eye; readonly SideStage stage;
    internal float turn, tilt=21;                     // 滑鼠轉的角度與俯角
    internal V look3, look2;                          // 兩種畫面各自看著哪裡
    internal float wide=1, punch, shake;              // 結尾拉遠、壓扁瞬間的一頓、拒絕翻頁的抖動
    internal float fold;                              // 0 是 3D，1 是 2D
    internal bool aside;                              // 這一頁從側面壓：正投影的鏡頭轉去看街道的方向
    internal const float Skew=-13;                    // 平常略微斜看，店面才看得到正面
    internal float skew=Skew;

    internal FoldLens(SideStage s) { stage=s; eye=s.view; }
    static float Smooth(float a,float b,float t) { t=Mathf.Clamp01((t-a)/(b-a)); return t*t*(3-2*t); }

    internal void Aim()
    {
        float s=fold, turnK=Smooth(0,.92f,s), ortho=s>=1?1:Smooth(.18f,1,s);
        float half3=Deep3*Mathf.Tan(Fov3*.5f*Mathf.Deg2Rad)*wide, half=Mathf.Lerp(half3,Half2*wide,Smooth(0,1,s))*(1+punch), far=Mathf.Lerp(Deep3*wide,Reach2,Smooth(0,1,s));
        var q=Quaternion.Slerp(Quaternion.Euler(tilt,90+turn+skew,0),Quaternion.Euler(0,aside?90:0,0),turnK);
        var at=V.Lerp(look3,look2,Smooth(0,1,s)); if(shake>0) at+=q*new V(.10f*Mathf.Sin(shake*60)*shake,.05f*Mathf.Sin(shake*47)*shake,0);
        eye.transform.localRotation=q; eye.transform.localPosition=at-q*V.forward*far;
        float near=s>=1?.3f:Mathf.Lerp(.15f,1,s), back=Mathf.Lerp(330,120,s);
        eye.nearClipPlane=near; eye.farClipPlane=back; eye.orthographic=s>=1; eye.orthographicSize=half;
        if(s>=1 || s<=0) { eye.fieldOfView=2*Mathf.Atan(half/far)*Mathf.Rad2Deg; eye.ResetProjectionMatrix(); }
        else
        {
            // w 在透視（等於深度）與正交（固定值）之間滑動，等於鏡頭一邊後退一邊拉近，看著的那一頁大小不變。
            float k=far/half, wn=(1-ortho)*near+ortho*far, wf=(1-ortho)*back+ortho*far, a=(wf+wn)/(back-near), b=wf-a*back;
            var m=Matrix4x4.zero; m.m00=k/eye.aspect; m.m11=k; m.m22=-a; m.m23=b; m.m32=-(1-ortho); m.m33=ortho*far; eye.projectionMatrix=m;
        }
        stage.Globals(at,half,s<=0?half/far:Mathf.Lerp(half3/(Deep3*wide),half/far,s));
    }
    /// 關卡座標在畫面上的位置，-1 到 1。
    internal Vector2 Screen(V p) { var v=eye.WorldToViewportPoint(stage.transform.TransformPoint(p)); return new(v.x*2-1,v.y*2-1); }
}
}
