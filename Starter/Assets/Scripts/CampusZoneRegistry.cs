using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using MingChuan.Level01_Info;
using MingChuan.Level02_Design;
using MingChuan.Level03_Dining;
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
            new(ZoneId.Info,"S 資訊大樓",0,24.5f,81,true),
            new(ZoneId.Design,"M 設計大樓",0,-48.5f,99,true),
            new(ZoneId.Dining,"U 第二餐廳",2,21.5f,105,true),
            new(ZoneId.Soccer,"中央足球場",1,-21,30,true),
            new(ZoneId.Gym,"R 體育館",1,-16,68,true),
            new(ZoneId.Library,"Q 應兆紀念圖書館",0,-15,108.5f,true),
            new(ZoneId.Tourism,"P 觀光語文大樓",0,-8,135,true),
            new(ZoneId.Technology,"AA 科技大樓",0,24,56,true),
            new(ZoneId.Network,"CC 資訊網路大樓",0,-33,133,true),
            new(ZoneId.Society,"BB 社會科學大樓",0,23,29,true),
            new(ZoneId.Teaching,"EE 綜合教學大樓",0,14.5f,133,true),
            new(ZoneId.Dorm,"N 第一宿舍",2,-48.5f,55,true),
            new(ZoneId.Housing,"T/O 學生宿舍",2,-49.5f,29,true),
            new(ZoneId.Garden,"明園",1,-15,92,true),
            new(ZoneId.Stop,"宿舍候車亭",2,-45.6f,8.5f,true),
            new(ZoneId.Side,"側門",3,-37,-5.5f,true),
            new(ZoneId.Gate,"正門",3,0,12,true)
        };
        public ZoneRuntimeData Get(ZoneId id)=>zones[(int)id-1];
        public int GetPurifiedCount()
        {
            int count=0;
            foreach(var z in zones) if (z.state==ZoneState.Purified) count++;
            return count;
        }
        /// 淨化了哪幾區，一個位元一區，和存檔的 mask 同一種寫法。
        public int Mask
        {
            get
            {
                int mask=0;
                foreach(var z in zones) if (z.state==ZoneState.Purified) mask|=1<<(int)z.id;
                return mask;
            }
        }
        public int Remaining=>Mathf.Max(0,requiredPurifiedForBoss-GetPurifiedCount());
        public string Reason(ZoneRuntimeData z)=>z.id==ZoneId.Gate ?
            $"正門尚需淨化 {Remaining} 區解鎖" : "紫霧濃度過高，暫時無法進入";
        public TMP_FontAsset Font { get; private set; }
        CampusMapUI map;
        FreePage free;
        TrialEnd end;
        Camera view;
        GameObject session;
        bool crosshair;
        internal bool InChallenge=>session;
        /// 現在這一關自己要的觸控鍵；沒有就是 null。
        internal IThumbs Hands { get; private set; }
        internal bool Restoring { get; private set; }

        void Awake()
        {
            Instance=this;
            view=GetComponent<Camera>();
            gameObject.AddComponent<PurificationDirector>();
        }

        IEnumerator Start()
        {
            yield return null;
            Font=SystemFont.Create("Microsoft JhengHei","Regular",60);
            Letters.Begin(gameObject,Font);
            var plan=CampusPlan.Load();
            foreach(var z in zones)
            {
                var door=plan.At(z.id);
                z.spawn=new(door.sx,plan.Height(door.sx,door.sz)+.06f,door.sz);
                z.yaw=Mathf.Repeat(door.face+180,360);
                new GameObject(z.name).AddComponent<CampusZoneEntrance>().Bind(this,z);
            }
            Unlock();
            var campus=CampusStage.Instance;
            if (campus) campus.GetComponent<CampusZones>().Listen(this);
            map=gameObject.AddComponent<CampusMapUI>();
            gameObject.AddComponent<AlbumBook>();
            free=gameObject.AddComponent<FreePage>();
            if (Trial.On) end=gameObject.AddComponent<TrialEnd>();
        }

        void OnDestroy()
        {
            if (Instance==this) Instance=null;
            if (session) Destroy(session);
            Free.Stop();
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
            map?.Hush();       // 上一次淨化留下的消息不要再冒出來
            Album.Clear(id);
            if (saveProgress) StartCoroutine(AutoSave());
            OnZoneStateChanged?.Invoke(z);
            bool opened=Unlock();
            if (advising!=null) StopCoroutine(advising);
            advising=StartCoroutine(Advise(z,opened));
            // 正門先打完、後來才補滿十七區時，也要有一次完整的慶祝。正門自己的結局由 Enter 觸發。
            if (id!=ZoneId.Gate && GetPurifiedCount()==zones.Length) GameEvents.RaiseAllPurified();
        }

        // ---------------------------------------------------------------- 接下來去哪裡
        ZoneRuntimeData next;
        Coroutine advising;
        /// 建議的下一站：還有紫霧、離得最近的一區，正門留到最後。只是建議，每一區都照樣可以直接去。
        /// 還沒淨化任何一區時指著第一站，全部淨化時沒有建議；試玩版只從開放的地方挑。
        internal ZoneRuntimeData Next
        {
            get
            {
                if (GetPurifiedCount()==0) return Get(Trial.First);
                if (next==null || next.state!=ZoneState.Infected)
                    next=Nearest(PlayerContext.Root ? PlayerContext.Root.position : zones[0].spawn);
                return next;
            }
        }

        ZoneRuntimeData Nearest(Vector3 from)
        {
            ZoneRuntimeData best=null;
            foreach(var z in zones)
                if (z.state==ZoneState.Infected && z.id!=ZoneId.Gate && Trial.Open(z.id) &&
                    (best==null || (z.spawn-from).sqrMagnitude<(best.spawn-from).sqrMagnitude)) best=z;
            var gate=Get(ZoneId.Gate);
            return best ?? (gate.state==ZoneState.Infected && Trial.Open(gate.id) ? gate : null);
        }

        /// 淨化之後的那兩行：下一站、怎麼去、正門開了沒有。
        internal string Advice(bool opened=false)
        {
            if (Next==null) return "";
            string open=Thumbs.Say("按 M 開地圖","點「地圖」");
            if (next.id==ZoneId.Gate) return $"只剩正門了，最後的考試在等你\n<size=84%>{open}就能過去</size>";
            var gate=Get(ZoneId.Gate);
            string after=!Trial.Open(gate.id) ? $"試玩版還有 {Trial.Zones-GetPurifiedCount()} 區可以玩" : gate.state==ZoneState.Purified ? $"還有 {Trial.Zones-GetPurifiedCount()} 區有紫霧" :
                Remaining>0 ? $"再淨化 {Remaining} 區，正門就會打開" : opened ? "正門打開了，也可以直接去" : "正門開著，隨時可以去";
            return $"下一站可以去　{next.name}\n<size=84%>{open}　｜　{after}</size>";
        }

        IEnumerator Advise(ZoneRuntimeData from,bool opened)
        {
            next=Nearest(from.spawn);
            if (next==null) yield break;
            // 打完正門時先讓慶祝的大卡演完
            if (from.id==ZoneId.Gate)
            {
                yield return null;
                while(PurificationDirector.Playing) yield return null;
                yield return new WaitForSeconds(6.2f);
            }
            if (from.state==ZoneState.Purified && !Restoring && Next!=null) map.Notify(Advice(opened),true,7);
        }

        /// 開新遊戲：先說第一站在哪裡、怎麼過去。暖身做完或跳過之後才說。
        internal void Welcome()
        {
            if (map && Next!=null) map.Notify("第一站　"+Next.name+"\n<size=84%>"+Thumbs.Say("按 M 開地圖，再按 Enter 走到門口","點右上角「地圖」，再點「走到門口」")+"</size>",false,9);
        }

        IEnumerator AutoSave()
        {
            // 不等淨化演出：玩家看到一半關掉遊戲也不能掉進度
            yield return null;
            yield return null;
            if (!SaveData.Write(0,this)) map.Notify("自動存檔失敗，請使用手動存檔");
        }

        public void Restore(SaveData data)
        {
            Restoring=true;
            next=null;
            if (advising!=null) StopCoroutine(advising);
            if (end) end.Drop();
            map?.Hush();
            MingChuan.Level10_Society.CourtProgress.Done=Mathf.Clamp(data.court,0,3);
            foreach(var z in zones)
            {
                z.state=z.construction || z.id==ZoneId.Gate ? ZoneState.Locked : ZoneState.Infected;
                if (!z.construction && (data.mask & (1<<(int)z.id))!=0) z.state=ZoneState.Purified;
                OnZoneStateChanged?.Invoke(z);
            }
            // 過關章跟著淨化走。11 的圖鑑記在這台電腦上，過關過的存檔直接接上
            Album.Load(data.album,Mask);
            LevelNotes.Unpack(data.notes);
            if (Get(ZoneId.Teaching).state==ZoneState.Purified)
            {
                Album.Report(ZoneId.Teaching,ExamLoopGame.AlbumCount,ExamLoopGame.AlbumTotal,false);
                Album.fresh.Clear();
                Album.feasts.Clear();
            }
            Unlock();
            Restoring=false;
            GetComponent<CampusPassport>().ResetNotices();
            var (stand,turn)=Landing(data);
            PlayerContext.Teleport(stand,turn);
            PlayerContext.Root.GetComponent<PlayerMotor>()?.ResetPitch();
        }

        /// 存檔的位置在新校園裡站不站得住。舊配置或卡在牆裡時，改到最近的門口。
        (Vector3 position,float yaw) Landing(SaveData data)
        {
            var plan=CampusPlan.Load();
            if (data.version<2)
            {
                var old=Get(CampusPlan.OldPlace(data.position));
                return (old.spawn,old.yaw);
            }
            if (plan.Free(data.position,out var feet)) return (feet,data.yaw);
            var near=zones[0];
            foreach(var z in zones)
                if ((z.spawn-data.position).sqrMagnitude<(near.spawn-data.position).sqrMagnitude) near=z;
            return (near.spawn,near.yaw);
        }

        /// 走到門口。全部淨化之後，先看自由模式的調整頁。
        public void Knock(ZoneRuntimeData z)
        {
            if (!Trial.Open(z.id)) { map.Notify(Trial.Sorry(z.name,Next?.name)); return; }
            if (!FreePage.Unlocked || !free) { Enter(z,null,Drill.Due(z)); return; }
            PurificationDirector.Skip();
            free.Open(z);
        }

        /// 進關。tune 是自由模式的設定，一般遊玩是 null。drill 是先練習，練完再用同一份 tune 正式開始。
        public void Enter(ZoneRuntimeData z,Dictionary<string,int> tune=null,bool drill=false)
        {
            PurificationDirector.Skip();
            if (!map || PlayerContext.PanelOpen || session) return;
            if (z.state==ZoneState.Locked) { map.Notify(Reason(z)); return; }
            if (!Trial.Open(z.id)) { map.Notify(Trial.Sorry(z.name,Next?.name)); return; }
            PlayerContext.PanelOpen=true;
            var sight=GetComponent<ClickSelector>().crosshair;
            crosshair=sight && sight.enabled;
            if (sight) sight.enabled=false;
            view.enabled=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            if (end) end.Drop();
            Letters.First((int)z.id);
            session=new GameObject(z.name+" • Challenge");
            var music=FindFirstObjectByType<PalaceMusic>();
            if (music) music.SetChallenge(z.id);
            void Finish(bool won)
            {
                if (!session) return;
                // 自由模式的成績不進紀念冊，也不碰淨化、存檔與結局
                bool tuned=Free.On;
                bool better=!tuned && session.GetComponent<IKeepsake>() is { } level && Album.Collect(z.id,level,won);
                session.SetActive(false);
                Destroy(session);
                session=null;
                Hands=null;
                bool drilled=Drill.On;
                bool? next=swap; swap=null;
                if (drilled && won) next=false;      // 在練習裡就破關了，也算練完
                Free.Stop();
                Drill.Stop();
                if (music) music.SetChallenge(null);
                view.enabled=true;
                if (sight) sight.enabled=crosshair;
                // 重玩拿到更好的成績也要存；第一次過關時 MarkPurified 自己會存
                // 玩到一半離開也存，下次開遊戲還接得上
                if ((better || !won && !tuned && next==null) && saveProgress && !(won && z.state==ZoneState.Infected)) StartCoroutine(AutoSave());
                if (won && !tuned)
                {
                    MarkPurified(z.id);
                    if (z.id==ZoneId.Gate) GameEvents.RaiseAllPurified();
                }
                if (won && !tuned && end && Next==null) end.Ask(z);      // 開放的都淨化了才說試玩版到這裡
                if (next is bool practice) StartCoroutine(Change(z,tune,practice)); else StartCoroutine(Resume());
            }
            Free.Here=z.id;
            Ease.Fresh();
            if (drill && !Drill.Has(z.id)) drill=false;
            if (drill) Drill.Start(z.id,Game(z.id));
            else if (tune!=null) Free.Start(z.id,tune,Game(z.id));
            switch(z.id)
            {
                case ZoneId.Info: session.AddComponent<GrammarGame>().Begin(Finish); break;
                case ZoneId.Design: session.AddComponent<RollGame>().Begin(Finish); break;
                case ZoneId.Dining: session.AddComponent<DineGame>().Begin(Finish); break;
                case ZoneId.Soccer: session.AddComponent<CupGame>().Begin(Finish); break;
                case ZoneId.Library: session.AddComponent<SilentLibrary>().Begin(Finish); break;
                case ZoneId.Gym: session.AddComponent<GymGame>().Begin(Finish); break;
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
                default: Finish(false); return;
            }
            // Esc 先問要不要離開。所有從這裡進去的關卡都用同一個畫面
            Fidelity.Prepare(z.id,session);
            Hands=session.GetComponent<IThumbs>();
            foreach(var part in session.GetComponents<MonoBehaviour>())
                if (part is ILevel) { session.AddComponent<LevelPause>().Bind(part,z.state==ZoneState.Purified); break; }
            if (drill) session.AddComponent<Drill>().Bind(z.id,session.GetComponent<IDrill>());
        }

        /// 練習與正式之間不回校園：畫面蓋住，收掉這一份，再建另一份。toDrill 是要去練習還是去正式開始。
        internal void Swap(bool toDrill,ILevel level) { if (swap!=null || !session) return; swap=toDrill; level.Leave(); }
        bool? swap;

        // ---------------------------------------------------------------- 隨時存檔
        ILevel Playing=>session ? session.GetComponent<ILevel>() : null;
        /// 現在能不能把關卡裡的這一刻存下來。練習、自由模式、已經過關的演出不行。
        internal bool CanKeep=>Playing is { } level && !Free.On && !DrillWipe.Busy && !level.Ended && !level.Cleared;
        /// 存檔用：在哪一關、哪一段、所有關卡的中途進度。在校園裡時 zone 是 0。
        internal (int zone,string where,string notes) Moment()
        {
            if (!CanKeep) return (0,"",LevelNotes.Pack());
            var was=LevelNotes.Lift();      // 存完照樣繼續玩，中途紀錄要維持原樣
            try { Playing.Keep(); return ((int)Free.Here,Playing.Here,LevelNotes.Pack()); }
            finally { LevelNotes.PutBack(was); }
        }
        /// 讀檔後直接回到存檔的那一關。
        internal void Return(int zone) { if (zone is >=1 and <=17) Enter(Get((ZoneId)zone)); }
        /// 手機切到別的程式時可能被系統關掉，先存一份。
        void OnApplicationPause(bool away) { if (away && Thumbs.On && saveProgress && CanKeep) SaveData.Write(0,this,false); }
        IEnumerator Change(ZoneRuntimeData z,Dictionary<string,int> tune,bool toDrill)
        {
            yield return null;      // 舊的那一份這時才真的刪掉，兩份不會同時佔記憶體
            yield return null;
            PlayerContext.PanelOpen=false;
            Enter(z,tune,toDrill);
            DrillWipe.Open();
        }

        /// 每一關的中途進度記在哪些類別裡，自由模式要先收起來。
        internal static System.Type Game(ZoneId id)=>id switch
        {
            ZoneId.Info=>typeof(GrammarGame), ZoneId.Design=>typeof(RollGame), ZoneId.Dining=>typeof(DineGame), ZoneId.Soccer=>typeof(CupGame),
            ZoneId.Gym=>typeof(GymGame), ZoneId.Library=>typeof(SilentLibrary), ZoneId.Tourism=>typeof(GlobeCustomsGame), ZoneId.Technology=>typeof(MagnetTugGame),
            ZoneId.Network=>typeof(FiberSurfGame), ZoneId.Society=>typeof(PaperCourtGame), ZoneId.Teaching=>typeof(ExamLoopGame), ZoneId.Dorm=>typeof(NightWatchGame),
            ZoneId.Housing=>typeof(MovingDayGame), ZoneId.Garden=>typeof(SeasonGardenGame), ZoneId.Stop=>typeof(LastBusGame), ZoneId.Side=>typeof(SideGateGame), _=>typeof(FinalExamGame)
        };

        static IEnumerator Resume()
        {
            yield return null;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
            PlayerContext.PanelOpen=false;
        }
    }
}
