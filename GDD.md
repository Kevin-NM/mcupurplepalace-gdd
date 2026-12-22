# 《銘傳紫霧宮殿》GDD 與 AI 發包規格書 v2.0

> 非官方課堂作品。場景以銘傳大學桃園校區（龜山）為藍本做低模簡化。
> `Starter/` 是現有 Unity 專案。下表列出最初的 3 個基礎檔案，完整進度見下方「開發順序與交接」。
>
> | 檔案 | 用途 | 狀態 |
> |---|---|---|
> | `Starter/Assets/Scripts/Core/GameContracts.cs` | 全專案唯一共用契約（列舉、介面、事件、瞬移） | 已完成，已用 Unity 6000.3 Roslyn 編譯通過 |
> | `Starter/Assets/Scripts/Core/Billboard.cs` | 紙片／資訊牌面向鏡頭 | 已完成，已編譯通過 |
> | `Starter/Assets/StreamingAssets/weather.json` | 本機天氣測試檔（CWA 新版欄位） | 已完成 |

---

## 開發順序與交接

v2 以 §1、§3 和下列驗收順序為準。原有 Main、天氣、傳送、淨化與紙雕場景繼續使用。§2 記錄既有介面，§4.2 保留舊發包歷史，不能據此把三關改回相同的守衛玩法。

| 順序 | 交付與退出條件 |
|---|---|
| 1 共用流程與資訊關（已實作） | 面板獨占玩家輸入、關閉恢復視角。依[計畫書](docs/資訊宮殿_封包大冒險指令台.md)完成四關封包題、分段提示、返校與青色淨化。 |
| 2 設計關 | 改為攝影玩法，依[設計稿](docs/設計宮殿_奇蹟快門畫廊.md)的四個里程碑進行：移除守衛版、相機與計分、機關與四階段、天氣與淨化。四種天氣與離線都能通過。 |
| 3 餐飲關 | 沿用面板輸入規則，移除本關巡邏，完成教學、排隊、料理、時限、耐心與重試。 |
| 4 表現與平衡 | 補齊三種淨化、音效、提示與紙雕資產。首玩計時含探索 10～15 分鐘，依實測調整。 |
| 5 發行驗收 | 各區只計一次淨化，正門通關觸發結局。驗證中途離開、重試、游標與天氣，再建置及實玩 Win64。 |

設計關已改用奇蹟快門畫廊，資訊關已改用封包指令台，通關後 3 秒返校並分別淨化為洋紅與青色，音效列入第 4 步。

## 1. 企劃總覽

### 1.1 一句話
17 區紙雕校園全部開放，含 R 體育館的第三人稱彈簧跑酷、P 觀光語文大樓的紙雕海關、AA 科技大樓的電磁拔河、CC 資訊網路大樓的光纖衝浪、BB 社會科學大樓的紙片大法庭、EE 綜合教學大樓的考場找碴輪迴、N 第一宿舍的手電筒守夜、T/O 學生宿舍的立體收納、明園的四季變形解謎、候車亭的節奏關、側門的 2D／3D 翻轉平台解謎，以及正門的三階段總決戰（打回去、探照燈找巨獸、全校紙飛機齊射，最後親手揮出一擊）。任選五區淨化後挑戰正門，支援陣容依實際淨化的區域決定，操作與存檔見 [README](README.md)。

### 1.2 核心循環
步行或 M 地圖傳送 → 挑戰資訊、設計、餐飲、足球場、明園 → 各關淨化後返校並自動存檔 → 正門三階段決戰與結局。可從出口返回校園。沒有共用生命數。

面板開啟時暫停移動、轉向、紙箱和世界點擊，左鍵操作，Esc 收起並恢復第一人稱。資訊保留已放置的道具，餐飲暫停倒數。天氣不改變封包解法或訂單時限。

### 1.3 操作（Rig_Desktop）
| 動作 | 按鍵 |
|---|---|
| 移動／跑步 | WASD／按住 Shift |
| 視角 | 滑鼠（俯仰 ±80°） |
| 互動（門、機關） | 左鍵或 E（游標鎖定時，從畫面中心射線） |
| 設計關攝影 | 按住右鍵舉機、滾輪變焦、左鍵快門 |
| 紙箱 開／關（設計關停用） | C 或右鍵 |
| 解鎖游標 | Esc（再點左鍵重新鎖定） |
| 重讀天氣 | F5 |
| 天氣覆寫循環（無→晴→霧→雨→高溫） | F6 |
| 【僅編輯器／Development Build】直接淨化下一棟 | F8 |

### 1.4 天氣 → 宮殿規則（WeatherRuleHub 唯一輸出）
| 條件（可同時成立） | 判定 | 效果 |
|---|---|---|
| 濃霧／高濕 | `Weather` 含「霧」或 `RelativeHumidity ≥ 90` | 宮殿 PS1 距離霧（Linear，End 14 m）；守衛視線 ×0.6 |
| 下雨 | `Weather` 含「雨」 | 雨滴粒子跟隨玩家；跑步噪音 ×0（背對的守衛聽不到） |
| 高溫 | `AirTemperature ≥ 30` | 宮殿紅色警戒燈閃爍＋紅紫霧；守衛巡邏速度 ×1.25；紙箱最多 4 秒，過熱強制解除並冷卻 3 秒 |
| 都不成立 | — | 標準數值 |
| 缺值 | 數值 ≤ -90（含 -99）視為缺值；`Weather` 為 `-99`／空字串視為無 | 該條件不成立，看板顯示 `--` |
| 離線／無金鑰／找不到測站 | — | 套用標準規則，看板顯示「離線：標準規則」 |

### 1.5 硬性限制檢查表（所有外包產出都要對照）
- [ ] 無 `SceneManager.LoadScene`：單一場景 `Main.unity`，宮殿在地底
- [ ] 無 `NavMeshAgent`：守衛 = Waypoints 直線移動＋轉向
- [ ] 無自訂 Shader／Shader Graph：感染＝`infectedMaterial`／`cleanMaterial` 材質切換（URP/Lit＋Emission 可用）
- [ ] 無 `MeshCollider`：一律 BoxCollider（方塊自帶、掃描物自動包 Box）
- [ ] 無舊版 `Input.*`：只用 `Keyboard.current`／`Mouse.current`
- [ ] 滑鼠 delta **不乘** `Time.deltaTime`；俯仰 ±80°
- [ ] Billboard 只用 `transform.forward = Camera.main.transform.forward`（無 LookAt）
- [ ] World Space Canvas scale = 0.005
- [ ] 瞬移只用 `PlayerContext.Teleport()`（關 CC → 改座標 → 開 CC）
- [ ] 腳本之間不互相引用類別，只透過 `GameContracts.cs`

### 1.6 場景配置（單一場景 `Main.unity`）
```
Main
├─ _Systems                    WeatherRuleHub
├─ Rig_Desktop  [Tag Player][Layer Player]  CharacterController, PlayerMotor, BoxDisguise
│   └─ CameraPivot (y=1.6)
│       └─ Main Camera [Tag MainCamera]  ClickSelector   (Far Clip = 300)
├─ Rig_VR       [Tag Player][Layer Player]  ← 預設 inactive；XR Origin + CharacterController（本期只保留結構）
├─ UI_Screen    Canvas(Overlay)：Crosshair, WeatherHUD(TMP), BoxOverlay, HeatBar, BoxStatus(TMP), CaughtFlash, WinBanner
├─ Outdoor (Y=0)
│   ├─ Gate_WeatherBoard       校門氣象總看板（World Canvas + TMP，接到 WeatherRuleHub.weatherDisplays）
│   ├─ MCU Campus（CampusStage）  主校園，執行時由 CampusLayout.json 與 CampusZ01–17.fbx 建立
│   ├─ BLD_Info     BuildingInfection + InfoTag      └─ Door_Info   DoorPortal(Entrance) + BoxCollider(isTrigger)
│   │                                                └─ Return_Info（門外 3 m，Z 軸朝向大樓）
│   ├─ BLD_Design   …同上
│   └─ BLD_Dining   …同上
├─ Palace_Info    (X=1000, Y=-50)   Spawn, Exit(DoorPortal Exit), Walls[Obstacle], Guards, Core(PalaceCore), RedLights
├─ Palace_Design  (X=1100, Y=-50)
└─ Palace_Dining  (X=1200, Y=-50)
```
場景規則：
- 掛腳本的物件用 **scale = 1 的空物件**當根，方塊放在子物件再縮放。
- 宮殿放 X=1000 起：從宮殿往上看不到室外大樓；相機 Far 300 雙保險。宮殿加天花板方塊。
- Spawn／Return 點離任何傳送門觸發框 ≥ 2 m（防止來回彈跳；腳本另有 0.75 秒冷卻）。
- Layers：`Player`、`Obstacle`（宮殿牆＋掩體）。ClickSelector 的 hitMask 排除 Player。
- Project Settings：Active Input Handling = **Input System Package (New)**；匯入 TMP Essentials；用 Noto Sans TC（Google Fonts，OFL 免費）建 **Dynamic** TMP 字型，設為預設字型。
- 室外建築：Blender 產生的模型（`tools/library_art/campus_*.py`），碰撞由同一份配置輸出成方塊與高度網格，不用模型網格當碰撞。

### 1.6a 主校園（執行時建立）
- **樞紐**：保留桃園校區的相對位置與 U 型動線，三層台地由南往北升高。一進正門就看得到最上層的鐘塔、金燈塔與地球儀，每個轉角都有下一個地標。
- **單一配置**：`tools/library_art/campus_map.py` 決定高度、道路、建築與門口，輸出 `CampusLayout.json`、`CampusHeights.bytes`，模型、碰撞、地面塗色與 M 鍵地圖都讀同一份。
- **三種狀態**：被紫霧侵佔、已淨化、正門封鎖。`CampusFog` 用一張俯視小圖記錄哪裡被佔，所有校園材質都讀它，淨化時顏色從門口往外擴散，重新感染會完整還原。
- **演出**：`PurificationDirector.Begin(區)`，約 4.6 秒，期間不能操作，之後自動存檔。
- **存檔**：`SaveData.version` 為 2。version 1 是舊校園的座標，讀檔時改站到當時最近那一棟的門口；位置卡在牆裡或地板下時，移到最近的門口。
- **碰撞**：建築與物件用方塊和膠囊，只有地面用高度網格的 MeshCollider。

### 1.6b 封面與手帳選單
- **封面**：`TitleCover` 把主鏡頭借到校門外拍即時校園，不另存一張圖。`CampusZones.Preview(遮罩)` 只換外觀，不碰遊戲進度，內容取自時間最新的存檔。離開封面時用 `Sync()` 換回目前進度。
- **合照名單**：讀 `CampusCast.Roster`，淨化過的區才會到場。`Spots` 是指定站位，沒列到的角色自動補進 `Places`。
- **開場漫畫**：四格 `LibStory1–4`，用外部影像模型依遊戲截圖生成，紙條上的字另外疊上。
- **手帳**：`MenuPaper` 負責紙張、標籤、貼紙和文字框，`DisplaySettingsMenu` 管封面、漫畫、暫停與設定，`SaveMenu` 管存讀檔。圖示與標題字由 `tools/library_art/menu_tex.py` 產生。
- **規則**：封面不停時間，暫停才停。覆蓋存檔、讀檔取代目前進度、開新遊戲、回封面都要按第二次確認。讀檔與回封面會先用 `PurificationDirector.Cancel()` 取消還沒演完的淨化演出。

### 1.7 展示順序
由校門看感染狀態，展示資訊接通、設計抓拍、餐飲出餐各一次，再展示足球場、明園、正門及結局。

## 2. 腳本介面契約表（Interface Contract）

> 以下為 v1 介面基線。v2 允許擴充面板輸入狀態。資訊、設計與餐飲都由任務完成觸發同一 CoreDestroyed 路徑。
### 2.1 檔案、掛載位置、依賴
**每支腳本只依賴 `GameContracts.cs`**（＋Unity 內建：UI、TMPro、InputSystem、Networking），彼此零引用 → 任何一支可單獨寫、單獨替換。

| # | 檔案（類別） | 掛在 | 實作介面 | 發出 | 訂閱 | 寫入 PlayerContext |
|---|---|---|---|---|---|---|
| 0 | GameContracts（已完成） | — | — | — | — | — |
| 0 | Billboard（已完成） | 紙片 Sprite、World Canvas | — | — | — | — |
| B1 | PlayerMotor | Rig_Desktop | IPlayerMotion | — | — | Root, Motion |
| B2 | ClickSelector | Main Camera | — | 呼叫 `IClickable.OnClick` | — | — |
| B3 | InfoTag | 任何要顯示資訊牌的物件 | IInfoDisplay | — | — | — |
| 1 | WeatherRuleHub | _Systems | — | `WeatherRules.Publish` | `PlayerContext.ZoneChanged` | — |
| 2 | BuildingInfection | BLD_* 根 | — | `RaiseAllPurified` | `PalacePurified`, `AllPurified` | — |
| 3 | DoorPortal | Door_*（Entrance）、宮殿 Exit | IClickable | `RaisePalacePurified`、（F8）`RaiseCoreDestroyed` | `PlayerCaught`, `CoreDestroyed` | Zone（`SetZone`）、`Teleport` |
| 4 | BoxDisguise | Rig_Desktop | IConcealment | — | （讀 `WeatherRules.Current`） | Concealment |
| 5 | SimpleGuard | 每個守衛根 | — | `RaisePlayerCaught` | `PlayerCaught` | — |
| 6 | PalaceCore | 核心根（可為舊掃描物件） | IClickable | `RaiseCoreDestroyed` | — | — |

### 2.2 事件流程
```
WeatherRuleHub ──Publish(PalaceRules)──► WeatherRules.Current ◄──讀── SimpleGuard / BoxDisguise
DoorPortal(Entrance) ──Teleport + SetZone(palace)──► PlayerContext.ZoneChanged ──► WeatherRuleHub（切換室內外霧）

SimpleGuard ──RaisePlayerCaught(id)──► DoorPortal(Entrance id)：Teleport(palaceSpawn)
                                    └► 所有 SimpleGuard(id)：警戒歸零

ClickSelector ──OnClick──► PalaceCore ──(第3下) RaiseCoreDestroyed(id)──► DoorPortal(Entrance id)
     等 returnDelay → Teleport(outdoorReturn) → SetZone(None) → 等 purifyDelay → RaisePalacePurified(id)
                                                                      └► BuildingInfection(id).Purify()
                                                                         └(最後一棟) RaiseAllPurified ──► 有設 winBanner 的 BuildingInfection 顯示橫幅
```

### 2.3 共用契約摘要（全文見 `GameContracts.cs`）
| 型別 | 成員 |
|---|---|
| `enum PalaceId` | `None, Info, Design, Dining` |
| `interface IClickable` | `bool CanClick {get;}`　`void OnClick(Vector3 hitPoint)` |
| `interface IInfoDisplay` | `void SetInfo(string title, string body, Color accent)` |
| `interface IPlayerMotion` | `bool IsMoving {get;}`　`bool IsRunning {get;}`　`bool AllowRun {get;set;}`　`float SpeedMultiplier {get;set;}` |
| `interface IConcealment` | `bool InBox {get;}`　`float VisibilityFactor {get;}`（0 靜止紙箱／0.5 移動紙箱／1 正常） |
| `struct PalaceRules` | `fog, rain, hot`　`guardViewMul, guardSpeedMul, noiseMul, boxMaxSeconds`　`summary`　`static Standard` |
| `static WeatherRules` | `Current`　`event Changed`　`Publish(rules)` |
| `static PlayerContext` | `Root, Motion, Concealment`　`Zone`　`event ZoneChanged`　`IsRunning`　`Visibility`　`HeadPosition`　`IsPlayer(Collider)`　`SetZone(id)`　`Teleport(Vector3, float yaw)`　`Teleport(Transform)` |
| `static GameEvents` | `PlayerCaught, CoreDestroyed, PalacePurified`（`Action<PalaceId>`）　`AllPurified`（`Action`）　`RaiseXxx(...)` |
| `static GameLayers` | `Player = "Player"`, `Obstacle = "Obstacle"` |

### 2.4 各腳本公開成員（鎖死；可加 private，不可增減 public）
| 類別 | public 欄位（型別 = 預設值） | public 屬性／方法 |
|---|---|---|
| **PlayerMotor** `[RequireComponent(CharacterController)]` | `Transform cameraPivot`　`float walkSpeed=3`　`float runSpeed=5.5`　`float mouseSensitivity=0.1`　`float gravity=-20`　`float pitchLimit=80` | IPlayerMotion 4 成員（`AllowRun` 預設 true、`SpeedMultiplier` 預設 1） |
| **ClickSelector** `[RequireComponent(Camera)]` | `float maxDistance=5`　`LayerMask hitMask=~0`　`Image crosshair`　`Color normalColor=white`　`Color hoverColor=(1,0.85,0.2)` | `IClickable Hovered {get;}` |
| **InfoTag** | `string title`　`[TextArea] string body`　`Color accent=white`　`float heightOffset=2`　`float sizeMul=1`　`float showDistance=0`　`TMP_FontAsset font` | `const float CanvasScale=0.005f`　`SetInfo(...)`　`void SetVisible(bool)` |
| **WeatherRuleHub** | 見 4.2-P1 骨架（資料來源 7、門檻倍率 5、表現 9） | `static Instance`　`WeatherSnapshot Latest`　`string SourceStatus`　`void ReloadNow()`　`void ApplySnapshot(WeatherSnapshot)`　`PalaceRules Evaluate(WeatherSnapshot)` |
| **WeatherSnapshot**（同檔 class） | `string stationName, weather, obsTime`　`float temperature, humidity`（缺值 NaN）　`bool valid` | — |
| **BuildingInfection** | `PalaceId palace`　`string displayName`　`Material infectedMaterial`　`Material cleanMaterial`　`Renderer[] targets`　`Light infectionLight`　`GameObject infectionFx`　`float purifyDuration=2`　`GameObject winBanner`　`Color infectedColor`　`Color cleanColor` | `bool IsPurified {get;}`　`void SetInfected()`　`void Purify(bool instant=false)`　`static int PurifiedCount`　`static int TotalCount` |
| **DoorPortal**（同檔 `enum PortalMode {Entrance, Exit}`） | `PalaceId palace`　`PortalMode mode=Entrance`　`Transform palaceSpawn`　`Transform outdoorReturn`　`float returnDelay=1`　`float purifyDelay=0.6`　`GameObject caughtFlash` | `bool IsCompleted {get;}`　IClickable　`void Use()`　`void EnterPalace()`　`void ExitToOutdoor()`　`static DoorPortal GetEntrance(PalaceId)` |
| **BoxDisguise** | `float boxSpeedMultiplier=0.5`　`float movingVisibility=0.5`　`float overheatCooldown=3`　`GameObject boxOverlay`　`Image heatBar`　`TMP_Text statusText` | IConcealment　`bool Overheated {get;}`　`float HeatSeconds {get;}`　`void SetBox(bool on)` |
| **SimpleGuard**（同檔 `enum GuardState {Patrol, Investigate, Alert}`） | `PalaceId palace`　`Transform[] waypoints`　`bool pingPong`　`float patrolSpeed=2`　`float turnSpeed=240`　`float waitAtPoint=0.5`　`float viewDistance=8`　`float viewAngle=90`　`float eyeHeight=1.6`　`float hearingRadius=7`　`float investigateTime=2`　`float timeToSpot=0.6`　`float catchRadius=1`　`LayerMask obstacleMask`　`SpriteRenderer body`　`Sprite frontSprite, backSprite`　`GameObject suspiciousIcon, alertIcon` | `GuardState State {get;}`　`float Awareness {get;}`（0–1） |
| **PalaceCore** | `PalaceId palace`　`int hitsToDestroy=3`　`Light coreLight`　`GameObject breakFx`　`bool bob=true`　`float bobHeight=0.15`　`float spinSpeed=30`　`bool fitBoxCollider=true` | `bool IsDestroyed {get;}`　`int HitsLeft {get;}`　IClickable |

### 2.5 課程保底相容
- **舊掃描物件當核心**：拖進 `Palace_Design/Core` → 加 `PalaceCore`（palace = Design）。PalaceCore 會停用其 MeshCollider、依 Renderer 範圍自動加 BoxCollider、不改它的材質 → 任何模型都能直接當核心。
- **Rig_Desktop／Rig_VR**：兩者都 Tag `Player`、根上都有 CharacterController；同時只啟用一個。所有遊戲腳本只透過 `PlayerContext`（Root／Motion／Concealment）與 `IClickable` 取得玩家，不認得具體 Rig。日後 VR 只需補 2 支 Adapter：`VrMotionAdapter : IPlayerMotion`（OnEnable 寫入 PlayerContext）、`VrClickAdapter`（XR Select 時呼叫 `IClickable.OnClick`）。

---

## 3. 三座宮殿玩法與驗收

### 資訊：封包大冒險指令台（螢光青）

> 2026-12-18 起取代旋轉電路版，已實作。完整規則、盤面、解法與驗收見[計畫書](docs/資訊宮殿_封包大冒險指令台.md)。舊版可從提交 `3b598a7` 取回。

**玩法**：在機房中央的紙雕沙盤擺放箭頭與跳板，按 RUN 讓封包小車依節拍前進，抵達同色端口。無守衛、無三擊，失敗會歸位並保留道具。

**操作**：靠近按 E 或左鍵進入，主鏡頭移到俯視點。左鍵放置或旋轉，右鍵收回，1、2 選道具，空白鍵執行或停止，R 歸位，Esc 離開並保留道具。

**流程**：四關依序為第一個封包、解鎖防火牆、雙執行緒、共享跳板。每關各有一組解，並用完庫存。

**通關**：第四關全車抵達後 3 秒返校，資訊樓淨化為螢光青色。

**執行回饋**　每拍 0.42 秒，四關參考解分別用 4、8、7、7 拍。青車留一點、白車留兩點，跳躍只標起落點並以弧線相連。開關下一拍生效。失敗時標記落點或盤邊，0.8 秒後歸位，原因保留至下次執行。

**提示**　同關撞擊 2、4、6 次後，點「提示」可依序查看機制、路線、一格擺法。每次失敗只計一次，離開重進保留，換關清零。拍初所有車的位置、朝向、抵達狀態與機關狀態完全重複時提醒手動停止。繞圈與手動中止不計失敗。

**待實測**　實體鍵鼠、不同螢幕比例與首玩時間。

### 設計：奇蹟快門畫廊（洋紅）

> 2026-12-19 已接入 Main 場景。完整規格、座標、介面與驗收見[設計稿](docs/設計宮殿_奇蹟快門畫廊.md)。

**玩法**：第一人稱機關攝影。啟動機關讓紙雕展品動起來，抓住瞬間拍照。無守衛、紙箱、三擊，也沒有失敗懲罰。

**操作**：WASD 移動，左鍵或 E 互動。按住右鍵舉起觀景窗，滾輪調焦，舉機時左鍵拍照。

**流程**
1. 教學《沉思的紙人》：靜態練習，450 分過關。
2. 《起飛的紙蝶》：啟動電風扇，6 秒內抓拍，700 分過關。
3. 《聚光燈下的跳躍紙貓》：先打光再發射毛球，抓拍 2.5 秒的跳躍，700 分過關。
4. 《覺醒的立體畫廊》：啟動總控台，在 12 秒大秀中拍下三主角合照，700 分過關。

**評分**：構圖 250、大小 250、決定性瞬間 500。天氣另加 50 分，不影響過關。

**通關**：三張正式照片貼上主牆畫框發光，紫霧散去，3 秒後返校，設計樓淨化為洋紅色。

### 餐飲宮殿「三秒快廚」

美術採用原創紙雕學餐。四位學生與教授共用料理圖示辨識訂單，雙單保留兩行文字。三色托盤搭配編號與菜名，失誤時換成破損料理並顯示原因。蛋黃主廚在下方帶領教學，通關時撒出彩紙。窗景、餐具架及角色圖集置於 Starter/Assets/Dining/Resources。背景曲《午餐鐘》和選台、成功、失誤、勝敗短音由 DiningMusic 分軌合成，離開櫃檯時暫停。

靠近櫃檯按 E，或用準星瞄準檯面按左鍵。點料理台或按 1、2、3 選台，放開左鍵後再開始。按 Esc 暫停並取消手上的料理，重新進入可接續訂單。

| 台位 | 標準操作 | 客製要求 |
|---|---|---|
| 1 飯糰 | 金環縮到白圈時點兩拍 | 巨無霸加快到三拍 |
| 2 湯麵 | 按住左鍵，白線進金區放開 | 大火快煮提早放開 |
| 3 珍奶 | 按住左鍵左右搖滿六下 | 微冰輕搖三到五下放開 |

完成三道不限時教學，再於 105 秒內送出 12 份。先服務十份學生餐，最後教授的兩份共用 30 秒。氣走三人或逾時可重試正式段。通關三秒後自動返校，餐飲樓轉為暖橘色。

每 5.5 秒補一位，最多四人。空隊 0.5 秒補客。前兩位耐心 28 秒，其餘 22 秒，後排照常扣。第 5 張起有 35% 機率客製。教授離開後一秒帶剩單返回。最後一單與時間到同幀時優先交付。

雨天或低於 22°C 時湯麵占 55%，其餘天氣達 26°C 時珍奶占 55%，兩項次要品項各占 22.5%。常溫、無效或缺溫資料均分。詳見[餐飲玩法與驗收表](docs/餐飲宮殿_瓦利歐三秒快廚.md)。

## 4. 外包 AI 發包指令包

### 4.1 紙雕美術方向與素材清單

**成品目標：可愛的 2.5D 立體紙雕校園。** 保留第一人稱探索與低模 3D 空間，搭配白邊紙片角色。參考《紙片瑪利歐》的手作紙材與立體書層次，角色、建築、圖案與介面均採原創設計。以銘傳山坡校園的日常暖色襯托宮殿的神祕紫霧。

- **校園入口示範**：從校門看上坡道，先做一段紙磚步道、扶手和一棟校舍立面。用厚紙板牆、凸窗框、分層招牌、剪紙樹叢與雲朵表現遠近，以暖光和柔和陰影凸顯紙張厚度。
- **宮殿辨識**：資訊用螢幕與機櫃、設計用畫筆與畫架、學餐用餐具與餐桌。守衛沿用正背面紙片，加上輕微步行擺動，保留清楚的「？」與「！」。
- **感染與淨化**：感染時以紫色紙晶、藤蔓和漂浮紙屑包圍入口。淨化時沿用由下往上的變色順序，紫霧散去、原色恢復、紙花展開。遵守 §1.5，以內建材質切換、燈光與動畫實作，不使用自訂 Shader。
- **示範驗收**：在遊戲視角確認三棟入口、天氣看板與感染狀態易辨識，裝飾不擋準星、動線或守衛視線。先比較同一視角的感染與淨化效果，再批次製作其他素材。沿用可用素材，僅為缺少的角色與特殊插畫生圖，減少重複生成與截圖分析。

#### 給繪圖 AI：2D 紙片與貼圖清單

**共用風格前綴**（每張圖都貼在最前面）：
```
paper cutout sticker style, thick white paper border around the subject, flat colors, simple shapes,
playful handmade papercraft, rounded silhouettes, subtle paper grain, centered, isolated on plain pure white background, no shadow, no text, no watermark
```
角色要正背面一致：一次要「character sheet, front view and back view side by side」，再自己切成兩張。去背：Photopea（免費網頁）魔術棒＋羽化 1px，輸出透明 PNG。

| 檔名 | 尺寸 | 用途 | Prompt（接在前綴後） |
|---|---|---|---|
| `player_portrait.png` | 256² | HUD 頭像（第一人稱看不到自己） | `bust portrait of a generic Taiwanese university student, hoodie and backpack, determined look` |
| `guard_info_front/back.png` | 512×1024 | 資訊宮殿守衛 | `character sheet, front view and back view side by side, full body paper security guard whose head is an old CRT monitor showing a glowing purple eye, purple mist around feet` |
| `guard_design_front/back.png` | 512×1024 | 設計宮殿守衛 | `character sheet, front view and back view side by side, full body paper guard with a giant paintbrush for a head dripping purple paint, smock apron` |
| `guard_dining_front/back.png` | 512×1024 | 學餐宮殿守衛 | `character sheet, front view and back view side by side, full body paper cafeteria chef guard, tall chef hat, holding a ladle, purple steam` |
| `icon_question.png`／`icon_alert.png` | 128² | 守衛頭上「？」「！」 | `a bold yellow question mark`／`a bold red exclamation mark, comic style` |
| `box_icon.png` | 256² | HUD 紙箱圖示 | `a closed brown cardboard box with tape, front view` |
| `box_overlay.png` | 1920×1080 | 紙箱內視角遮罩 | `view from inside a cardboard box, brown corrugated cardboard walls framing the screen edges, a horizontal peephole slit in the center` → 中央縫隙手動挖透明（或不用圖：UI 放 4 塊棕色 Image 圍邊，零美術） |
| `icon_sun/fog/rain/heat.png` | 128² | 天氣看板圖示 | `weather icon: sun`／`fog`／`rain cloud`／`red thermometer, hot` |

**貼圖**（改用這個前綴：`seamless tileable texture, top-down flat, layered colored paper, subtle paper fibers, simple shapes, no text`；保留 1024 原圖，依示範場景的觀看距離調整匯入尺寸）：

| 檔名 | 用途 | Prompt |
|---|---|---|
| `wall_infected.png` | 3 棟共用感染材質（＋Emission 紫） | `dark purple-black building facade tiles with glowing violet cracks` |
| `wall_info_clean.png` | 資訊大樓乾淨 | `light grey ceramic facade tiles with a grid of blue glass windows` |
| `wall_design_clean.png` | 設計大樓乾淨 | `bare fair-faced concrete with formwork tie holes` |
| `wall_dining_clean.png` | 學餐大樓乾淨 | `warm orange brick wall` |
| `floor_info_palace.png` | 資訊宮殿地板 | `black floor with neon cyan circuit board lines` |
| `wall_design_palace.png` | 設計宮殿牆 | `white wall splattered with magenta and purple paint` |
| `floor_dining_palace.png` | 學餐宮殿地板 | `orange-yellow cafeteria floor tiles with purple grease stains` |
| `fx_purple_smoke.png` | 紫霧粒子（Additive，黑底即可） | `single soft round purple smoke puff on pure black background, not tileable` |
| `fx_rain_streak.png` | 雨滴粒子（Additive） | `thin white vertical rain streak on pure black background, not tileable` |

**Unity 匯入設定**：Sprite → Texture Type `Sprite (2D and UI)`、Compression `None`，守衛 Pixels Per Unit = 圖高 px ÷ 1.7（約 1.7 m）。平鋪貼圖 → Wrap `Repeat`。灰盒階段沿用現有像素素材與 `Point` 設定。紙雕示範先試 `Bilinear`，以白邊清晰、紙紋不閃爍為準。

### 4.2 歷史封存（v1 單檔發包與驗收，已由 v2 開發順序取代）

**發包方式（每次一支，開新對話）**＝ ①共用前言 ＋ ②`GameContracts.cs` 全文 ＋ ③該支 Prompt。
建議順序：B1 → B2 → B3 → P1 → P2 → P3 → P6 → P4 → P5（每拿到一支就丟進 Unity 確認編譯，再發下一支）。

#### ① 共用前言（每次都貼）
```
你是 Unity 6.3 C# 工程師，專案《銘傳紫霧宮殿》（URP、單一場景）。請只寫我指定的 1 支腳本。
硬性規則：
1. 輸入只用新版 Input System：using UnityEngine.InputSystem; Keyboard.current / Mouse.current（先判 null）。禁止 UnityEngine.Input。
2. 禁止：SceneManager.LoadScene、NavMeshAgent、自訂 Shader／Shader Graph、新增 MeshCollider、LookAt、每幀 Find*、第三方套件、async/await（用 Coroutine）。
3. 只能引用 UnityEngine、UnityEngine.UI、TMPro、UnityEngine.InputSystem、UnityEngine.Networking、System.*，以及下方 GameContracts.cs 的型別。不得引用任何其他遊戲腳本類別（由別人撰寫）。
4. 骨架中的 public 欄位／屬性／方法：名稱、型別、預設值必須完全一致；可加 private 成員，不可增減 public 成員。骨架寫 { get; } 的屬性可自行加 private set。
5. 所有 Inspector 欄位都可能為空，必須 null 檢查，不得丟 NullReferenceException。
6. 訂閱事件一律在 OnEnable 訂、OnDisable 退。
7. 輸出：一個完整 .cs 程式碼區塊（檔名 = 類別名），之後最多 5 行「場景設定步驟」，不要其他解釋。
以下是已存在、不可修改的 GameContracts.cs：
```
② 接著貼上 `Starter/Assets/Scripts/Core/GameContracts.cs` 全文。

---

#### B1｜PlayerMotor.cs（桌面移動）
```
任務：寫 PlayerMotor.cs，掛在 Rig_Desktop 根物件（有 CharacterController、Tag Player）。
骨架：
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour, IPlayerMotion
{
    public Transform cameraPivot;          // 子物件，負責俯仰
    public float walkSpeed = 3f;
    public float runSpeed = 5.5f;
    public float mouseSensitivity = 0.1f;  // 度／像素
    public float gravity = -20f;
    public float pitchLimit = 80f;
    public bool IsMoving { get; }
    public bool IsRunning { get; }
    public bool AllowRun { get; set; }      // 預設 true
    public float SpeedMultiplier { get; set; } // 預設 1
}
行為：
- OnEnable：PlayerContext.Root = transform; PlayerContext.Motion = this。OnDisable：若 Motion == this 則 Root、Motion 設 null。
- 游標：Start 鎖定（Locked + 隱藏）；Esc 解鎖；未鎖定時按左鍵重新鎖定。未鎖定時不轉視角、不移動。
- 視角：delta = Mouse.current.delta.ReadValue() * mouseSensitivity（絕對不乘 Time.deltaTime）。左右 = transform.Rotate(0, delta.x, 0)（不要另存 yaw 變數，因為瞬移會直接改 transform 旋轉）；上下 = 累積 pitch，Clamp ±pitchLimit，寫入 cameraPivot.localRotation。
- 移動：WASD 取得方向（相對 transform），Shift 且 AllowRun 時用 runSpeed，乘 SpeedMultiplier；重力：isGrounded 且下落時 vy = -2；CharacterController.Move 一次完成。
- IsMoving = 輸入向量長度 > 0.1；IsRunning = IsMoving && Shift && AllowRun。
- 不做跳躍。
驗收：俯仰停在 ±80°；從桃園校區入口沿圓環可到達三座宮殿；PlayerContext.Teleport 後視角方向等於傳送點方向。
```

#### B2｜ClickSelector.cs（中心射線點擊）
```
任務：寫 ClickSelector.cs，掛在 Main Camera（兩個 Rig 的相機都掛）。
骨架：
[RequireComponent(typeof(Camera))]
public class ClickSelector : MonoBehaviour
{
    public float maxDistance = 5f;
    public LayerMask hitMask = ~0;
    public UnityEngine.UI.Image crosshair;
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(1f, 0.85f, 0.2f);
    public IClickable Hovered { get; }
}
行為：
- 只在 Cursor.lockState == Locked「且上一幀也是 Locked」時運作（避免鎖定游標的那一下被當成點擊）。
- 每幀：Physics.Raycast(相機.ViewportPointToRay(0.5,0.5), maxDistance, hitMask, QueryTriggerInteraction.Ignore)。
- 從 hit.collider.transform 往上找第一個「有任何 IClickable 元件」的物件；該物件上 CanClick == true 的第一個 IClickable 就是 Hovered，沒有則 null。
- crosshair 顏色：有 Hovered 用 hoverColor，否則 normalColor。
- Mouse.current.leftButton.wasPressedThisFrame 且 Hovered != null → 對該物件上所有 CanClick 的 IClickable 呼叫 OnClick(hit.point)。
驗收：游標未鎖時點擊無反應；指向牆無反應；指向核心準星變黃。
```

#### B3｜InfoTag.cs（3D 資訊牌）
```
任務：寫 InfoTag.cs，掛在要顯示資訊牌的物件根上（大樓、核心、看板）。
骨架：
public class InfoTag : MonoBehaviour, IInfoDisplay
{
    public const float CanvasScale = 0.005f;
    public string title;
    [TextArea] public string body;
    public Color accent = Color.white;
    public float heightOffset = 2f;
    public float sizeMul = 1f;
    public float showDistance = 0f;        // 0 = 永遠顯示
    public TMPro.TMP_FontAsset font;       // null 則用 TMP 預設字型
    public void SetInfo(string title, string body, Color accent);
    public void SetVisible(bool visible);
}
行為：
- Awake 用程式建立子物件 "InfoTag_Canvas"：Canvas(RenderMode.WorldSpace)，世界縮放必須等於 CanvasScale（以父物件 lossyScale 逐軸反算 localScale）；RectTransform 400×140 再乘 sizeMul；半透明黑底 Image(0,0,0,0.6)；上方 title（TMP，48×sizeMul，accent 色，粗體）、下方 body（TMP，36×sizeMul，白色），置中對齊；加上 Billboard 元件（lockY = false）。不加 GraphicRaycaster。
- LateUpdate：Canvas 世界座標 = transform.position + Vector3.up * heightOffset；showDistance > 0 且與 PlayerContext.HeadPosition 距離超過時隱藏（SetVisible 手動隱藏優先）。
- SetInfo 會同步更新欄位與畫面；Awake 時用 Inspector 的 title/body/accent 初始化。
驗收：掛在 scale=(20,30,20) 的方塊上，字仍是正常大小；繞著走字永遠正面朝鏡頭。
```

#### P1｜WeatherRuleHub.cs（天氣 → 規則）
```
任務：寫 WeatherRuleHub.cs，掛在 _Systems。讀中央氣象署觀測資料，算出 PalaceRules 並 WeatherRules.Publish，同時控制霧、雨、紅燈、看板文字。
骨架（同檔另含 public class WeatherSnapshot 與 private [Serializable] JSON 類別）：
public class WeatherSnapshot
{
    public string stationName = "", weather = "", obsTime = "";
    public float temperature = float.NaN, humidity = float.NaN; // 缺值 = NaN
    public bool valid;
}
public class WeatherRuleHub : MonoBehaviour
{
    [Header("資料來源")]
    public bool useLocalFile = true;
    public string localFileName = "weather.json";      // StreamingAssets 下
    public string dataId = "O-A0003-001";              // 或 O-A0001-001
    public string stationName = "新屋";
    public string apiKeyFileName = "cwa_api_key.txt";  // StreamingAssets 下，單行金鑰，不進 Git
    public float onlineRefreshSeconds = 600f;
    public float localPollSeconds = 0.5f;
    [Header("門檻與倍率")]
    public float hotThreshold = 30f;
    public float fogHumidityThreshold = 90f;
    public float fogViewMul = 0.6f;
    public float hotSpeedMul = 1.25f;
    public float hotBoxSeconds = 4f;
    [Header("表現")]
    public ParticleSystem rainFx;
    public Light[] heatAlarmLights;
    public Color palaceFogColor = new Color(0.35f, 0.2f, 0.5f);
    public Color hotFogColor = new Color(0.5f, 0.12f, 0.18f);
    public Color outdoorFogColor = new Color(0.7f, 0.7f, 0.75f);
    public float palaceFogEndNormal = 40f;
    public float palaceFogEndFoggy = 14f;
    public float outdoorFogEndFoggy = 90f;
    public TMPro.TMP_Text[] weatherDisplays;
    public static WeatherRuleHub Instance { get; }
    public WeatherSnapshot Latest { get; }
    public string SourceStatus { get; }   // 本機檔案／線上 CWA／離線：標準規則／缺少金鑰／找不到測站／本機檔讀取失敗
    public void ReloadNow();
    public void ApplySnapshot(WeatherSnapshot s);
    public PalaceRules Evaluate(WeatherSnapshot s);
}
資料：
- JSON 結構（CWA 新版）：records.Station[] → StationName、ObsTime.DateTime、WeatherElement.Weather（string）、WeatherElement.AirTemperature（float）、WeatherElement.RelativeHumidity（float）。用 JsonUtility，JSON 類別的 float 欄位初始值設 -99f（欄位缺漏時才不會變成 0）。
- 缺值：數值 <= -90 → NaN；Weather 為 null／""／"-99" → ""。RelativeHumidity 若介於 0~1 視為比例，×100。
- useLocalFile = true：讀 Path.Combine(Application.streamingAssetsPath, localFileName)（UTF-8），每 localPollSeconds 比對 File.GetLastWriteTimeUtc，有變就重讀（改檔後 1 秒內生效）。讀取或解析失敗 → SourceStatus = "本機檔讀取失敗"，沿用上一次規則。
- useLocalFile = false：從 StreamingAssets/apiKeyFileName 讀金鑰（沒有 → "缺少金鑰"，標準規則）。UnityWebRequest GET
  https://opendata.cwa.gov.tw/api/v1/rest/datastore/{dataId}?Authorization={key}&StationName={EscapeURL(stationName)}&format=JSON
  timeout 10 秒，每 onlineRefreshSeconds 一次；連線失敗 → "離線：標準規則"；Station 陣列空 → "找不到測站"。取第一筆 StationName 相符者（沒有相符就取第一筆）。
- 本機檔模式一律取 Station[0]，不比對 stationName。
- 金鑰不可出現在 Log 或畫面上。
規則 Evaluate：fog = weather 含「霧」或 humidity >= fogHumidityThreshold；rain = weather 含「雨」；hot = temperature >= hotThreshold（NaN 一律不成立）。
  由 PalaceRules.Standard 起算：fog → guardViewMul = fogViewMul；rain → noiseMul = 0；hot → guardSpeedMul = hotSpeedMul、boxMaxSeconds = hotBoxSeconds。
  summary 例：「濃霧：守衛視線×0.6／下雨：跑步無聲／高溫：守衛加速、紙箱4秒過熱」，皆不成立 → 「晴朗普通：標準規則」。
- Start 先 Publish(PalaceRules.Standard)，取得資料後 ApplySnapshot → Evaluate → WeatherRules.Publish → 更新表現。
表現（規則改變或 PlayerContext.ZoneChanged 時重套）：
- 霧：RenderSettings.fog、fogMode = Linear、fogStartDistance = 1。在宮殿（Zone != None）：一律開，End = fog ? palaceFogEndFoggy : palaceFogEndNormal，顏色 = hot ? hotFogColor : palaceFogColor。在室外：fog 時開（End = outdoorFogEndFoggy，outdoorFogColor），否則關。
- 雨：rain 時 rainFx.Play() 否則 Stop；LateUpdate 把 rainFx 移到 PlayerContext.HeadPosition + Vector3.up * 8。
- 紅燈：heatAlarmLights 在 hot 時啟用，intensity 以 Mathf.PingPong 在 0.5~3 之間閃爍；否則停用。
- 看板：每個 weatherDisplays 顯示兩行：「{測站} {HH:mm}｜{溫度:0.0}°C 濕度 {濕度:0}%｜{天氣}」（缺值顯示 --）與「{summary}｜來源：{SourceStatus}」。
除錯鍵：F5 = ReloadNow；F6 = 覆寫循環（無 → 晴 → 霧 → 雨 → 高溫 → 無），覆寫時 SourceStatus 加註「（F6 覆寫）」。
單例：Awake 若 Instance 已存在則 Destroy 自己。
驗收：Play 中用記事本把 weather.json 的 Weather 改成「陣雨」存檔，1 秒內看板與雨粒子更新；把 AirTemperature 改成 -99，看板顯示 --°C 且不判定高溫。
```

#### P2｜BuildingInfection.cs（室外大樓感染／淨化）
```
任務：寫 BuildingInfection.cs，掛在室外每棟大樓的根物件（scale = 1）。用「材質切換」表現感染與淨化，禁止 Shader。
骨架：
public class BuildingInfection : MonoBehaviour
{
    public PalaceId palace;
    public string displayName = "資訊大樓";
    public Material infectedMaterial;
    public Material cleanMaterial;            // null = 還原各 Renderer 原本的材質
    public Renderer[] targets;                // 空 = 自動抓子物件所有 MeshRenderer
    public Light infectionLight;              // 紫色點光源，可空
    public GameObject infectionFx;            // 紫霧粒子，可空
    public float purifyDuration = 2f;
    public GameObject winBanner;              // 只在其中一棟設定
    public Color infectedColor = new Color(0.75f, 0.35f, 1f);
    public Color cleanColor = new Color(0.3f, 1f, 0.45f);
    public bool IsPurified { get; }
    public void SetInfected();
    public void Purify(bool instant = false);
    public static int PurifiedCount { get; }
    public static int TotalCount { get; }
}
行為：
- Awake：記下每個 target 的原始 sharedMaterials（陣列複製）。用 static List 登記所有實例（OnEnable 加入、OnDisable 移除），TotalCount = 清單數量；用 [RuntimeInitializeOnLoadMethod(SubsystemRegistration)] 清空 static。
- Start：SetInfected()。
- SetInfected：每個 target 的所有材質槽設成 infectedMaterial（用 sharedMaterials，不產生材質實例）；light、fx 開啟；IsPurified = false；資訊牌 = GetComponentInChildren<IInfoDisplay>()?.SetInfo(displayName, "感染中", infectedColor)。
- 感染中 infectionLight.intensity 以 Mathf.PingPong 緩慢呼吸閃爍。
- Purify（Coroutine）：targets 依 bounds.min.y 由低到高排序，在 purifyDuration 內逐一換成 cleanMaterial（或原始材質）→ 呈現由下往上褪紫；完成後 light、fx 關閉，資訊牌 SetInfo(displayName, "已淨化", cleanColor)，IsPurified = true。instant = true 時一次換完。已淨化則忽略。
- 訂閱 GameEvents.PalacePurified：id == palace 時 Purify()。淨化完成後若 PurifiedCount == TotalCount → GameEvents.RaiseAllPurified()（只發一次）。
- 訂閱 GameEvents.AllPurified：winBanner 不為空則 SetActive(true)。
- [ContextMenu("Test Purify")] 呼叫 Purify()。
驗收：右鍵元件 Test Purify，整棟由下往上變回原色，頭頂字轉綠「已淨化」。
```

#### P3｜DoorPortal.cs（進出宮殿＋流程中樞）
```
任務：寫 DoorPortal.cs。Entrance 模式放在室外大樓門口（BoxCollider isTrigger），Exit 模式放在宮殿起點旁。只用座標瞬移，禁止 LoadScene。
骨架：
public enum PortalMode { Entrance, Exit }
[RequireComponent(typeof(Collider))]
public class DoorPortal : MonoBehaviour, IClickable
{
    public PalaceId palace;
    public PortalMode mode = PortalMode.Entrance;
    public Transform palaceSpawn;      // Entrance 用：宮殿起點
    public Transform outdoorReturn;    // Entrance 用：門外站位（Z 軸朝向大樓）
    public float returnDelay = 1f;
    public float purifyDelay = 0.6f;
    public GameObject caughtFlash;     // 被抓時閃 0.3 秒的 UI，可空
    public bool IsCompleted { get; }
    public bool CanClick { get; }
    public void OnClick(Vector3 hitPoint);   // = Use()
    public void Use();
    public void EnterPalace();
    public void ExitToOutdoor();
    public static DoorPortal GetEntrance(PalaceId id);
}
行為：
- static Dictionary<PalaceId, DoorPortal> 只登記 Entrance（OnEnable 加、OnDisable 移除；SubsystemRegistration 清空）。
- 傳送冷卻：static 全域 0.75 秒內不重複傳送。
- OnTriggerEnter(Collider other)：PlayerContext.IsPlayer(other) → Use()。
- Use：Entrance → EnterPalace()；Exit → ExitToOutdoor()。CanClick：Entrance = !IsCompleted；Exit = true。
- EnterPalace：IsCompleted 則不動作；PlayerContext.Teleport(palaceSpawn); PlayerContext.SetZone(palace)。
- ExitToOutdoor：Exit 模式透過 GetEntrance(palace) 找到對應入口，Teleport(入口.outdoorReturn); SetZone(None)。
- 只有 Entrance 訂閱事件：
  · GameEvents.PlayerCaught（id == palace）→ caughtFlash 閃 0.3 秒；Teleport(palaceSpawn)。
  · GameEvents.CoreDestroyed（id == palace 且未完成）→ Coroutine：等 returnDelay → Teleport(outdoorReturn) → SetZone(None) → IsCompleted = true → 等 purifyDelay → GameEvents.RaisePalacePurified(palace)。
- 除錯（只在 #if UNITY_EDITOR || DEVELOPMENT_BUILD）：按 F8 → 在所有未完成的 Entrance 中，PalaceId 最小的那個呼叫 GameEvents.RaiseCoreDestroyed(自己的 palace)；用 static frame 記錄確保同一幀只觸發一次。
- OnDrawGizmos：Entrance 畫線連到 palaceSpawn 與 outdoorReturn。
驗收：走進門 → 出現在宮殿起點且不會彈回；F8 → 傳回門口後 0.6 秒大樓開始變色；完成的門再走進去無反應。
```

#### P4｜BoxDisguise.cs（紙箱偽裝）
```
任務：寫 BoxDisguise.cs，掛在 Rig_Desktop 根物件（與 PlayerMotor 同物件，但不可引用 PlayerMotor 類別，只能用 PlayerContext.Motion）。
骨架：
public class BoxDisguise : MonoBehaviour, IConcealment
{
    public float boxSpeedMultiplier = 0.5f;
    public float movingVisibility = 0.5f;
    public float overheatCooldown = 3f;
    public GameObject boxOverlay;              // 紙箱內視角 UI
    public UnityEngine.UI.Image heatBar;       // Filled 類型，可空
    public TMPro.TMP_Text statusText;          // 可空
    public bool InBox { get; }
    public float VisibilityFactor { get; }
    public bool Overheated { get; }
    public float HeatSeconds { get; }
    public void SetBox(bool on);
}
行為：
- OnEnable：PlayerContext.Concealment = this；OnDisable：若是自己則設 null。
- C 鍵或滑鼠右鍵 wasPressedThisFrame → SetBox(!InBox)。
- SetBox(true)：Overheated 時拒絕（statusText 顯示冷卻剩餘秒數）。成功 → InBox = true；Motion.SpeedMultiplier = boxSpeedMultiplier；Motion.AllowRun = false；boxOverlay 開。
- SetBox(false)：還原 SpeedMultiplier = 1、AllowRun = true；boxOverlay 關。
- VisibilityFactor：InBox ? (Motion != null && Motion.IsMoving ? movingVisibility : 0) : 1。
- 過熱：limit = WeatherRules.Current.boxMaxSeconds。InBox 時 HeatSeconds += deltaTime；HeatSeconds >= limit → SetBox(false)、Overheated = true、計時 overheatCooldown 後解除。不在箱內時 HeatSeconds 以 2 倍速回降到 0。
- heatBar：limit 為無限大時隱藏；否則顯示，fillAmount = HeatSeconds / limit。
- statusText：箱內 → 「紙箱中」（高溫時加「剩 x.x 秒」）；過熱 → 「紙箱過熱！冷卻 x.x 秒」；其他 → 空字串。
驗收：一般天氣可無限躲；把 weather.json 溫度改 33，進箱 4 秒後被強制彈出、3 秒內無法再進。
```

#### P5｜SimpleGuard.cs（紙片守衛）
```
任務：寫 SimpleGuard.cs，掛在守衛根物件（無 Collider、無 Rigidbody）。只用 Waypoints 直線移動，禁止 NavMeshAgent。
骨架：
public enum GuardState { Patrol, Investigate, Alert }
public class SimpleGuard : MonoBehaviour
{
    public PalaceId palace;
    public Transform[] waypoints;
    public bool pingPong = false;          // false = 循環
    public float patrolSpeed = 2f;
    public float turnSpeed = 240f;         // 度／秒
    public float waitAtPoint = 0.5f;
    public float viewDistance = 8f;
    public float viewAngle = 90f;          // 全角
    public float eyeHeight = 1.6f;
    public float hearingRadius = 7f;
    public float investigateTime = 2f;
    public float timeToSpot = 0.6f;
    public float catchRadius = 1f;
    public LayerMask obstacleMask;         // 設為 Obstacle
    public SpriteRenderer body;            // 子物件，掛 Billboard(lockY = true)
    public Sprite frontSprite, backSprite;
    public GameObject suspiciousIcon, alertIcon;
    public GuardState State { get; }
    public float Awareness { get; }        // 0~1
}
行為：
- 只在 PlayerContext.Zone == palace 時運作；否則停在原地、圖示全關。
- 巡邏：朝下一個 waypoint 水平移動（忽略 y，保持自身高度），速度 = patrolSpeed * WeatherRules.Current.guardSpeedMul；先用 Quaternion.RotateTowards 轉向（turnSpeed）再前進；到點等 waitAtPoint 秒；循環或來回。waypoints 空 → 原地站崗。
- 視覺：eye = transform.position + up * eyeHeight，目標 = PlayerContext.HeadPosition。
  有效距離 = viewDistance * WeatherRules.Current.guardViewMul * PlayerContext.Visibility；
  看得到 = 距離 <= 有效距離 && 水平夾角 <= viewAngle/2 && !Physics.Linecast(eye, 目標, obstacleMask, QueryTriggerInteraction.Ignore)。
- 看得到：Awareness += dt / timeToSpot，State = Alert，停下並轉向玩家。看不到：Awareness -= dt / (timeToSpot * 2)，降到 0 回 Patrol。
- 聽覺：看不到時，若 PlayerContext.IsRunning 且距離 <= hearingRadius * WeatherRules.Current.noiseMul → State = Investigate：停下，轉向「聽到當下的玩家位置」，持續 investigateTime 秒後回巡邏（聽覺不增加 Awareness）。
- 抓到：Awareness >= 1 或水平距離 <= catchRadius → GameEvents.RaisePlayerCaught(palace)。
- 訂閱 GameEvents.PlayerCaught（id == palace）→ Awareness = 0、State = Patrol（所有同宮殿守衛一起重置）。
- 圖示：suspiciousIcon = Investigate 或 (Alert 且 Awareness < 0.5)；alertIcon = Alert 且 Awareness >= 0.5。
- 正背面：Vector3.Dot(transform.forward, (相機位置 - 自身位置) 水平化) >= 0 → frontSprite，否則 backSprite。
- OnDrawGizmosSelected：視錐兩條邊線、聽覺半徑圓、waypoint 路徑。
驗收：雨天（noiseMul = 0）從背後跑過不會回頭；晴天會回頭；紙箱靜止貼臉經過不會發現（但 1 m 內碰到仍被抓）。
```

#### P6｜PalaceCore.cs（感染核心，可用舊掃描物件）
```
任務：寫 PalaceCore.cs，掛在宮殿深處的核心根物件。該物件可能是任何模型（含高面數掃描物件），不得假設其 Mesh、材質或 Collider。
骨架：
public class PalaceCore : MonoBehaviour, IClickable
{
    public PalaceId palace;
    public int hitsToDestroy = 3;
    public Light coreLight;              // 空 = 自動建立紫色點光源（color (0.7,0.3,1)、range 6、intensity 3）
    public GameObject breakFx;           // 破壞時 Instantiate 的粒子 prefab，可空
    public bool bob = true;
    public float bobHeight = 0.15f;
    public float spinSpeed = 30f;        // 度／秒，0 = 不轉
    public bool fitBoxCollider = true;
    public bool IsDestroyed { get; }
    public int HitsLeft { get; }
    public bool CanClick { get; }        // = !IsDestroyed && PlayerContext.Zone == palace
    public void OnClick(Vector3 hitPoint);
}
行為：
- Awake（fitBoxCollider = true）：停用子物件中所有 MeshCollider；若根物件沒有啟用的 Collider，依所有子 Renderer 的合併 bounds 換算成本地座標（除以 lossyScale），在根上 AddComponent<BoxCollider>() 設定 center/size。絕對不新增 MeshCollider，不修改任何材質。
- 待機：以初始 localPosition 為基準上下浮動（Mathf.Sin，bobHeight），並繞 Y 軸 spinSpeed 旋轉；coreLight 強度緩慢呼吸。
- OnClick：HitsLeft--；回饋 = coreLight 強度 ×3 閃 0.15 秒 + 縮放 1.15 倍彈回（0.2 秒）。
  HitsLeft == 0 → IsDestroyed = true；breakFx 在 bounds 中心生成；0.5 秒內縮到 0 後隱藏所有 Renderer 與 Collider；GameEvents.RaiseCoreDestroyed(palace)。
- 若子物件有 IInfoDisplay：SetInfo("感染核心", $"點擊破壞 {HitsLeft}/{hitsToDestroy}", 紫色)，每次點擊更新。
驗收：拖一個舊掃描模型（無 Collider）進場掛上本腳本，可被準星指到並點 3 下破壞；原模型材質不變。
```

---

### 附：整合驗收清單（全部到位後）
1. Play → 校門看板顯示天氣（本機檔）→ 3 棟紫樓頭頂「感染中」。
2. 改 `weather.json` 4 種天氣，各自 1 秒內生效（霧／雨／紅燈／看板文字）。
3. 每棟：進門 → 被抓回起點 → 紙箱躲守衛 → 點核心 3 下 → 回門口 → 由下往上變色、轉綠。
4. 3 棟完成 → 通關橫幅。
5. 搜尋 Assets 內腳本的 `Input.Get`、`LoadScene`、`NavMeshAgent`、`MeshCollider`、`LookAt`。除 `GameContracts.cs`、`Billboard.cs` 的註解及 §4.2 要求的 `PalaceCore.FitCollider` 查找並停用舊模型碰撞器外，應為 0 筆。場景和 Prefab 應無 MeshCollider 元件。

### 附：.gitignore 追加
```
Assets/StreamingAssets/cwa_api_key.txt
Assets/StreamingAssets/cwa_api_key.txt.meta
```
注意：StreamingAssets 會被打包進執行檔，金鑰檔只放在自己電腦；交作業或公開建置前先刪掉。

### 附：氣象資料注意事項
- `O-A0001-001`（自動站）通常沒有天氣現象，`Weather` 多為 `-99`，雨／霧只能靠濕度判斷；要用「雨」「霧」字樣請用 `O-A0003-001`（局屬站）。
- `stationName` 預設「新屋」只是起點；上線前先用瀏覽器打一次 API，從回傳的 `StationName` 挑離龜山最近、資料完整的測站。
