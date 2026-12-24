using UnityEngine;

namespace MingChuan.CampusCore
{
    /// 每一關門口的點選範圍。樣子由 CampusZones 處理。
    public sealed class CampusZoneEntrance : MonoBehaviour, IClickable
    {
        CampusZoneRegistry registry;
        ZoneRuntimeData zone;
        public bool CanClick=>!PlayerContext.PanelOpen && !PurificationDirector.Playing;
        internal bool Playable=>Trial.Open(zone.id);
        public string Prompt=>!Trial.Open(zone.id) ? zone.name+"　還沒開放" : zone.state==ZoneState.Locked ? "查看封鎖" :
            (FreePage.Unlocked ? "自由模式　" : zone.state==ZoneState.Purified ? "重玩　" : "挑戰　")+zone.name;
        public void OnClick(Vector3 point)
        {
            CampusStage.Instance?.sound.Play(zone.state==ZoneState.Locked || !Trial.Open(zone.id)?"locked":"door");
            registry.Knock(zone);
        }

        public void Bind(CampusZoneRegistry owner,ZoneRuntimeData data)
        {
            registry=owner;
            zone=data;
            var door=CampusPlan.Load().At(data.id);
            transform.SetPositionAndRotation(new(door.x,door.y,door.z),Quaternion.Euler(0,door.face+180,0));
            var box=gameObject.AddComponent<BoxCollider>();
            if(data.id==ZoneId.Gate) { box.center=new(0,2.2f,0); box.size=new(2.6f,4.4f,2.6f); }
            else { box.center=new(0,1.6f,data.id==ZoneId.Stop?-.1f:-.35f); box.size=new(2.6f,3.2f,.30f); }
            // 點得到、走得過，不會把人擋在門框外
            if (PlayerContext.Root && PlayerContext.Root.TryGetComponent<CharacterController>(out var player))
                Physics.IgnoreCollision(box,player);
        }
    }
}
