using UnityEngine;

namespace MingChuan.CampusCore
{
    /// 走在校園裡的腳步聲。地面種類讀的是著色器畫地面用的同一張圖，看到什麼就踩到什麼。
    internal sealed class CampusSteps : MonoBehaviour
    {
        internal CampusStage stage;
        internal string Under { get; private set; }="";             // 測試讀取用
        const int W=1024,D=2048;
        byte[] ground; Vector3 last; float walked; bool left; CharacterController feet;

        /// 圖裡存的是離馬路、磚道、石板還有幾公尺（.5 是邊界，每 1/12 是一公尺），後畫的蓋過先畫的。
        internal string Surface(Vector3 p)
        {
            if(p.y>stage.plan.Height(p.x,p.z)+.18f) return "step_slab";      // 站在台階或平台上
            ground??=Resources.Load<TextAsset>("CampusGround").bytes;
            int x=Mathf.Clamp((int)((p.x-stage.plan.x0)/(stage.plan.nx-1)*W),0,W-1),z=Mathf.Clamp((int)((p.z-stage.plan.z0)/(stage.plan.nz-1)*D),0,D-1),i=(z*W+x)*4;
            return ground[i]<=128?"step_road":ground[i+1]<=128?"step_pave":ground[i+2]<=139?"step_slab":"step_grass";
        }

        void Update()
        {
            var me=PlayerContext.Root; if(!me || !stage.Awake_ || PlayerContext.PanelOpen || PlayerContext.Motion==null || !PlayerContext.Motion.IsMoving) { walked=.9f; if(me) last=me.position; return; }
            if(!feet || feet.transform!=me) feet=me.GetComponent<CharacterController>();
            var d=me.position-last; last=me.position; d.y=0;
            if(d.sqrMagnitude>4 || feet && !feet.isGrounded) return;            // 傳送或騰空
            walked+=d.magnitude; bool run=PlayerContext.IsRunning; if(walked<(run?2.35f:1.75f)) return;
            walked=0; left=!left; Under=Surface(me.position); stage.sound.Play(Under,run?1:.72f,left?-.07f:.07f);
        }
    }
}
