using System;
using System.Collections;
using TMPro;
using UnityEngine;
using MingChuan.Level04_Soccer;
using MingChuan.Level05_Gym;
using MingChuan.Level07_Language;
using MingChuan.Level08_Tech;
using MingChuan.Level09_Network;
using MingChuan.Level10_Society;
using MingChuan.Level11_Teaching;
using MingChuan.Level12_Dorm;
using MingChuan.Level13_Moving;
using MingChuan.Level14_Garden;
using MingChuan.Level15_Stop;
using MingChuan.Level16_Side;
using MingChuan.Level17_FinalBoss;

namespace MingChuan.CampusCore
{
    public enum ZoneId { Info=1, Design, Dining, Soccer, Gym, Library, Tourism, Technology,
        Network, Society, Teaching, Dorm, Housing, Garden, Stop, Side, Gate }
    public enum ZoneState { Locked, Infected, Purified }

    public sealed class ZoneRuntimeData
    {
        public readonly ZoneId id;
        public readonly string name;
        public readonly int group;
        public readonly Vector2 location;
        public readonly bool construction;
        public ZoneState state;
        public Vector3 spawn;
        public float yaw;

        public ZoneRuntimeData(ZoneId id,string name,int group,float x,float z,bool ready=false)
        {
            this.id=id;
            this.name=name;
            this.group=group;
            location=new(x,z);
            construction=!ready;
            state=ready && id!=ZoneId.Gate ? ZoneState.Infected : ZoneState.Locked;
        }
    }

    public sealed class CampusZoneRegistry : MonoBehaviour
    {
        public static CampusZoneRegistry Instance { get; private set; }
        [Range(1,16)] public int requiredPurifiedForBoss=5;
        public bool saveProgress=true;
        public event Action<ZoneRuntimeData> OnZoneStateChanged;
        public readonly ZoneRuntimeData[] zones={
            new(ZoneId.Info,"S 資訊大樓",0,13,32,true),
            new(ZoneId.Design,"M 設計大樓",0,-24,44,true),
            new(ZoneId.Dining,"U 第二餐廳",2,9,45,true),
            new(ZoneId.Soccer,"中央足球場",1,-8,14,true),
            new(ZoneId.Gym,"R 體育館",1,-6.5f,31,true),
            new(ZoneId.Library,"Q 應兆紀念圖書館",0,-7.5f,45,true),
            new(ZoneId.Tourism,"P 觀光語文大樓",0,-5,57,true),
            new(ZoneId.Technology,"AA 科技大樓",0,8,24,true),
            new(ZoneId.Network,"CC 資訊網路大樓",0,-16,55,true),
            new(ZoneId.Society,"BB 社會科學大樓",0,11,12,true),
            new(ZoneId.Teaching,"EE 綜合教學大樓",0,-5,61,true),
            new(ZoneId.Dorm,"N 第一宿舍",2,-21,25,true),
            new(ZoneId.Housing,"T/O 學生宿舍",2,-22,13,true),
            new(ZoneId.Garden,"明園",1,-7.5f,40,true),
            new(ZoneId.Stop,"宿舍候車亭",2,-18.65f,14,true),
            new(ZoneId.Side,"側門",3,-17,-1,true),
            new(ZoneId.Gate,"正門",3,0,-1,true)
        };
        public ZoneRuntimeData Get(ZoneId id)=>zones[(int)id-1];
        public int GetPurifiedCount()
        {
            int count=0;
            foreach(var z in zones) if (z.state==ZoneState.Purified) count++;
            return count;
        }
        public int Remaining=>Mathf.Max(0,requiredPurifiedForBoss-GetPurifiedCount());
        public string Reason(ZoneRuntimeData z)=>z.id==ZoneId.Gate ?
            $"正門尚需淨化 {Remaining} 區解鎖" : "紫霧濃度過高，暫時無法進入";
        public TMP_FontAsset Font { get; private set; }
        CampusMapUI map;
        Camera view;
        GameObject session;
        bool crosshair;

        void Awake()
        {
            Instance=this;
            view=GetComponent<Camera>();
            GameEvents.PalacePurified+=Collect;
        }

        IEnumerator Start()
        {
            yield return null;
            Font=TMP_FontAsset.CreateFontAsset("Microsoft JhengHei","Regular",60);
            foreach(var z in zones)
            {
                if ((int)z.id<=3)
                {
                    var door=DoorPortal.GetEntrance((PalaceId)z.id);
                    if (!door || !door.outdoorReturn) continue;
                    z.spawn=door.outdoorReturn.position;
                    z.yaw=door.outdoorReturn.eulerAngles.y;
                }
                else new GameObject(z.name).AddComponent<CampusZoneEntrance>().Bind(this,z);
            }
            Unlock();
            map=gameObject.AddComponent<CampusMapUI>();
        }

        void OnDestroy()
        {
            GameEvents.PalacePurified-=Collect;
            if (Instance==this) Instance=null;
            if (session) Destroy(session);
        }

        void Collect(PalaceId id)
        {
            if (id!=PalaceId.None) MarkPurified((ZoneId)id);
        }

        bool Unlock()
        {
            var gate=Get(ZoneId.Gate);
            if (gate.state!=ZoneState.Locked || Remaining>0) return false;
            gate.state=ZoneState.Infected;
            OnZoneStateChanged?.Invoke(gate);
            return true;
        }

        public void MarkPurified(ZoneId id)
        {
            var z=Get(id);
            if (z.state!=ZoneState.Infected) return;
            z.state=ZoneState.Purified;
            if (saveProgress) StartCoroutine(AutoSave());
            OnZoneStateChanged?.Invoke(z);
            if (Unlock()) map.Notify("正門已開啟　｜　按 M 前往最終決戰",true);
            else if ((int)id>3 && id!=ZoneId.Gate) map.Notify(z.name+"　淨化成功！");
            // 正門先打完、後來才補滿十七區時，也要有一次完整的慶祝。正門自己的結局由 Enter 觸發。
            if (id!=ZoneId.Gate && GetPurifiedCount()==zones.Length) GameEvents.RaiseAllPurified();
        }

        IEnumerator AutoSave()
        {
            yield return null;
            while (PurificationDirector.Playing) yield return null;
            if (!SaveData.Write(0,this)) map.Notify("自動存檔失敗，請使用手動存檔");
        }

        public void Restore(SaveData data)
        {
            foreach(var z in zones)
            {
                z.state=z.construction || z.id==ZoneId.Gate ? ZoneState.Locked : ZoneState.Infected;
                if (!z.construction && (data.mask & (1<<(int)z.id))!=0) z.state=ZoneState.Purified;
                OnZoneStateChanged?.Invoke(z);
            }
            Unlock();
            foreach(var b in FindObjectsByType<BuildingInfection>(FindObjectsSortMode.None))
            {
                if (b.palace==PalaceId.None) continue;
                b.SetInfected();
                if (Get((ZoneId)b.palace).state==ZoneState.Purified) b.Purify(true);
            }
            FindFirstObjectByType<InfoPalaceManager>()?.Replay();
            FindFirstObjectByType<DesignGalleryManager>()?.Replay();
            FindFirstObjectByType<CafeteriaCounterController>()?.Replay();
            GetComponent<CampusPassport>().ResetNotices();
            PlayerContext.Teleport(data.position,data.yaw);
            PlayerContext.Root.GetComponent<PlayerMotor>()?.ResetPitch();
        }

        public void Enter(ZoneRuntimeData z)
        {
            if (!map || PlayerContext.PanelOpen || PlayerContext.Zone!=PalaceId.None || session) return;
            if (z.state==ZoneState.Locked) { map.Notify(Reason(z)); return; }
            PlayerContext.PanelOpen=true;
            var sight=GetComponent<ClickSelector>().crosshair;
            crosshair=sight && sight.enabled;
            if (sight) sight.enabled=false;
            view.enabled=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            session=new GameObject(z.name+" • Challenge");
            var music=FindFirstObjectByType<PalaceMusic>();
            if (music) music.SetChallenge(z.id);
            void Finish(bool won)
            {
                if (!session) return;
                session.SetActive(false);
                Destroy(session);
                session=null;
                if (music) music.SetChallenge(null);
                view.enabled=true;
                if (sight) sight.enabled=crosshair;
                if (won)
                {
                    MarkPurified(z.id);
                    if (z.id==ZoneId.Gate) GameEvents.RaiseAllPurified();
                }
                StartCoroutine(Resume());
            }
            switch(z.id)
            {
                case ZoneId.Soccer: session.AddComponent<CurveBallGame>().Begin(Finish); break;
                case ZoneId.Library: session.AddComponent<SilentLibrary>().Begin(Finish); break;
                case ZoneId.Gym: session.AddComponent<GymPalaceManager>().Begin(Finish); break;
                case ZoneId.Tourism: session.AddComponent<GlobeCustomsGame>().Begin(Finish); break;
                case ZoneId.Technology: session.AddComponent<MagnetTugGame>().Begin(Finish); break;
                case ZoneId.Network: session.AddComponent<FiberSurfGame>().Begin(Finish); break;
                case ZoneId.Society: session.AddComponent<PaperCourtGame>().Begin(Finish); break;
                case ZoneId.Teaching: session.AddComponent<ExamLoopGame>().Begin(Finish); break;
                case ZoneId.Dorm: session.AddComponent<NightWatchGame>().Begin(Finish); break;
                case ZoneId.Housing: session.AddComponent<MovingDayGame>().Begin(Finish); break;
                case ZoneId.Garden: session.AddComponent<SeasonGardenGame>().Begin(Finish); break;
                case ZoneId.Stop: session.AddComponent<LastBusGame>().Begin(Finish); break;
                case ZoneId.Side: session.AddComponent<SideGateGame>().Begin(Finish); break;
                case ZoneId.Gate: session.AddComponent<FinalExamGame>().Begin(Finish); break;
                default: Finish(false); break;
            }
        }

        static IEnumerator Resume()
        {
            yield return null;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
            PlayerContext.PanelOpen=false;
        }
    }
}
