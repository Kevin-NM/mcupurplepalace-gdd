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
| 1 共用流程與資訊關（本批原型） | 面板獨占玩家輸入、關閉恢復視角。完成教學、A、B 才能破核，一次返校與淨化。驗證旋轉、重置、離開重進與防重複通關。 |
| 2 設計關 | 保留單守衛，先驗正背面、警戒與抓捕，再加畫架、封條與距離限制。四種天氣都能通過，出生點不可直破。 |
| 3 餐飲關 | 沿用面板輸入規則，移除本關巡邏，完成教學、排隊、組餐、時限、錯單與重試。 |
| 4 表現與平衡 | 補齊三種淨化、音效、提示與紙雕資產。首玩計時含探索 10～15 分鐘，依實測調整。 |
| 5 發行驗收 | 六種攻略順序均只結算各樓一次，最後一樓觸發結局。驗證中途離開、重試、游標與天氣，再建置及實玩 Win64。 |

過渡期設計與餐飲仍使用舊三擊流程。資訊原型先以核心作為電路面板入口，沿用現有破裂、返校時間與淨化效果，提示與專屬演出列入第 4 步。

## 1. 企劃總覽

### 1.1 一句話
在紙雕校園自由探索，靠邏輯、潛行和反應解救三棟被紫霧感染的大樓。

### 1.2 核心循環
看校門狀態牌 → 自選未完成大樓 → 進單室接受獨立教學 → 完成該關 → 自動返校與淨化 → 三樓完成顯示結局。可從出口返回校園。沒有共用生命數。

面板開啟時暫停移動、轉向、紙箱和世界點擊，左鍵操作，Esc 收起並恢復第一人稱。資訊保留當局盤面，餐飲暫停倒數。天氣不改變電路解法或訂單時限。

### 1.3 操作（Rig_Desktop）
| 動作 | 按鍵 |
|---|---|
| 移動／跑步 | WASD／按住 Shift |
| 視角 | 滑鼠（俯仰 ±80°） |
| 互動（點核心、點門） | 左鍵（游標鎖定時，從畫面中心射線） |
| 紙箱 開／關 | C 或 右鍵 |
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
│   ├─ Slope_HaoHan            好漢坡（旋轉方塊 ≤20°，BoxCollider）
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
- 室外建築：Unity Cube 拼裝（首選，零摩擦）；若用 OSM 白模，刪掉 MeshCollider，改加 BoxCollider。

### 1.7 展示順序
由校門看感染狀態，展示資訊接通、設計躲藏、餐飲出餐各一次，再展示淨化及結局。

## 2. 腳本介面契約表（Interface Contract）

> 以下為 v1 介面基線。v2 允許擴充面板輸入狀態。核心三擊僅適用設計關，其他關由任務完成觸發同一 CoreDestroyed 路徑。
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

### 資訊：迴路伺服器宮殿（螢光青）

> 本文件為提案。三關自由排序，首次各自教學，三棟淨化後觸發結局。含校園探索目標 10～15 分鐘，時間待實測。

**定位**：單室解謎，含教學約 3 分鐘，屬全作 10–15 分鐘的一關。玩家在紙雕校園自由選關，進入資訊樓宮殿；通關後自動返校，資訊樓淨化。

**操作**：第一人稱。WASD 移動、滑鼠看向、左鍵點擊電路板旋轉 90°、Esc 離開面板並保留盤面、鎖回游標。進入電路面板時游標解鎖並顯示提示「左鍵旋轉、Esc 離開」。本關無巡邏、無點三下。

**教學（約 30 秒）**
1. 靠近主機面板，左鍵進入，暫停角色移動並說明滑鼠操作。
2. 例題一：2×2，轉動一塊彎管，旋轉一次即通。
3. 示範相鄰接口必須互通。完成後主電燈亮起，進入正式題。

**核心玩法**：3×3 與 4×4 格狀電路，每格含直線、轉角、T 型或空白，旋轉使電源（左上）連到出口燈（右下），所有燈點亮才算通。

**可驗證小題**（座標 r,c 自 1 起；I＝直、L＝轉角；方向以連接口表示，U上 R右 D下 L左）
- 小題 A（3×3）初始：
  - r1：L(D,R)、I(上下)、L(D,L)
  - r2：空白、空白、I(左右)
  - r3：空白、空白、L(U,L)

  解法為 (1,2)、(2,3) 各順時針轉一次。路徑沿頂排向右再沿最右欄向下。兩格均為必經且初始方向錯誤，最少兩步。電源及出口格固定。
- 小題 B（4×4）加入一個 T 型與一組「假通路」：設計時保證有 12 步內解，玩家不限步，並設至少一條死路供誤導。
- 驗證：以 BFS 從電源走訪，連通性必須到達出口，且每個題目至少有一解，否則編輯器報錯。

**節奏與數值**：正式題 A 約 30–45 秒，B 約 90–105 秒。每次旋轉動畫 0.15 秒。無時限，僅記錄步數；提示 90 秒無操作時高亮一個錯誤格。

**勝敗與重試**：無失敗狀態。「重置」按鈕（R 鍵）回到初始盤面；通關後燈全亮、伺服器門開啟，3 秒後自動返校。

**視聽提示**：螢光青電流沿導通格流動，未通處為暗灰；旋轉有「喀」音，接通有上升音階，完成時為全室脈衝。**專屬淨化**：返校後資訊樓的紙雕牆由灰紫轉為螢光青，窗內電路光流動。

**資產**
- 重用：既有紙雕牆、地板、走廊、玩家控制器、宮殿入口、淨化流程。
- 新增：電路格模型（直、轉角、T 型、空白）4 款、面板外框、光流材質、旋轉與接通音效 2 條、淨化後螢光青材質變體。

**驗收**
1. 教學可在 30 秒內完成。
2. 小題 A、B 皆通過 BFS 驗證，且A 最短兩步，B 有 12 步內解。
3. 面板中左鍵可旋轉，Esc 可離開並恢復視角。
4. R 可重置；通關 3 秒後返校，資訊樓為青色淨化狀態。
5. 場景中無守衛或三擊判定。
**B 盤面**　沿用 A 的方向記法，逐列為 DR／UD／UDR／UL、空／空／UL／RD、空／空／空／LR、空／空／空／UL。依序點 (1,2) 一次、(1,3) 一次、(2,3) 一次、(2,4) 一次、(3,4) 一次。右上格朝上和左，形成死路。

### 設計：潑墨畫廊宮殿（洋紅）

> 本文件為提案。三關自由排序，首次各自教學，三棟淨化後觸發結局。含校園探索目標 10～15 分鐘，時間待實測。

**定位與節奏**　唯一潛行關。單室以兩片錯開的畫架遮斷直路。目標含教學 2～3 分鐘，熟練者可提早過關。

**操作與教學**　WASD 移動，Shift 跑，滑鼠轉向。入口用 20 秒觀察畫筆頭守衛折返，提示「看背影過走道，看到問號先退回畫架」。C 或右鍵套上或解除紙箱。箱內靜止隱形，移動時可見度與速度減半，不能跑。高溫天的 4 秒上限只影響紙箱。任何時候貼身都會被抓。

**路線與防硬衝**
1. 沿用一名守衛，兩端折返，巡速 2 m/s，端點停 0.5 秒。基準視角 90°、距離 3.4 m，跑聲範圍 7 m，天氣沿用原倍率。視野外跑聲引起轉向調查，視野內先顯示問號，警戒過半顯示驚嘆號，從零持續暴露 0.6 秒或距離 ≤1 m 即抓回起點。
2. 先繞到側邊畫架後，趁守衛背對時按住左鍵 1 秒揭下封條。離開 1.5 m 或進入視覺警戒即中斷。畫架須實際遮擋視線，通道避開守衛折返線。
3. 穿越走道，在核心 1.5 m 內、無遮擋且未被目視警戒時左鍵三擊。封條未揭時只提示方向。被抓重置封條、命中與警戒，保留守衛位置。入口設在偵測範圍外。

**勝敗與重試**：成功→核心破裂、洋紅墨水漫開，3 秒後返校。失敗＝被抓回起點，不扣資源，重試即可。

**視聽提示**：守衛視野以洋紅半透明錐形標示，警戒時柔音上升，發現時短促鈴聲；紙箱內畫面稍暗。**專屬淨化**：返校後設計樓牆面被洋紅墨跡染開，畫作回復彩色。

**資產**
- 重用：畫筆頭守衛模型與巡邏腳本、紙雕牆、紙箱、玩家控制器、返校流程。
- 新增：視野錐形網格與材質、核心物件與封條進度 UI、腳步聲音訊事件、洋紅淨化墨跡材質、低牆／畫架 2 件。

**驗收**
1. 守衛折返不卡住，正背面感知各自正確。
2. 跑步半徑內觸發調查，靜止則否。
3. 出生點無法遠距點擊核心，直衝核心無法跳過封條。
4. 躲箱靜止時不被發現，移動即現形。
5. 揭封後三擊通關，四種天氣都可完成，被抓會重置進度。
6. 通關自動返校，設計樓為洋紅淨化狀態。

### 餐飲：無限排隊宮殿（橘黃）

> 本文件為提案。三關自由排序，首次各自教學，三棟淨化後觸發結局。含校園探索目標 10～15 分鐘，時間待實測。

**定位**：單室限時出餐關，約 30 秒教學＋150 秒正式，屬全作 10–15 分鐘的一環。通關後自動返校，餐飲樓淨化。

**操作**：第一人稱，WASD 移動、滑鼠看向、左鍵點擊食材台取料與出餐，進入點餐面板後游標解鎖並顯示「左鍵選取、Esc 離開」。無巡邏、無點三下。

**核心玩法**：客人在長排隊中顯示訂單氣泡。玩家依單點選食材組合出餐，點選目標訂單，再選材料，重點同一食材可取消。按出餐交付，錯單保留配料供修正。

**訂單例**
- 訂單 1：「飯糰」＝米飯＋海苔。
- 訂單 2：「湯麵」＝麵＋湯＋蔥。
- 訂單 3：「珍奶」＝茶＋牛奶＋珍珠，順序不限。
- 驗證：正確＝材料集合相同；錯誤材料出餐則退回，不扣分但消耗時間。

**教學（約 30 秒）**
1. 進入後說明滑鼠取料與出餐。
2. 練習一：無時限，做 1 份飯糰。
3. 練習二：2 份連續訂單，顯示耐心條但不倒數。
4. 提示：Esc 可離開面板，暫停計時並鎖回游標，返回面板續玩。

**節奏與數值**：正式 150 秒，共 10 位客人。每單耐心 25 秒（2 材料）至 30 秒（3 材料）。客人首單立即出現，之後每 12 秒出現 1 位，最多同時排隊 4 位。需成功交付 8 份即通關。

**公平容錯**
- 耐心耗盡的客人離開，不立刻失敗；累計離開 3 位才失敗。
- 取錯料可按「清空」，無懲罰。
- 前 3 單耐心加 10 秒。
- 隊伍上限 4 位，避免突然積壓。
- 訂單不隨機到無法完成的組合，食材固定供應。

**勝敗與重試**：成功＝8 份交付，隊伍化為橘黃光，3 秒後返校。失敗＝時間耗盡未達標或離開 3 位，顯示「再試一次」，從正式段開頭重來，教學不重複。

**視聽提示**：耐心條由橘黃變紅，剩 10 秒時提示音加快；正確出餐有「叮」聲與蒸氣；錯誤為低音。**專屬淨化**：返校後餐飲樓牆面暖橘發光，窗內出現蒸氣與排隊紙人微笑。

**資產**
- 重用：紙雕牆、玩家控制器、返校流程。
- 新增：紙雕櫃台、排隊紙人、食材台 8 款（米飯、海苔、麵、湯、蔥、茶、牛奶、珍珠）、訂單氣泡 UI、耐心條、出餐音效 3 條、橘黃淨化材質。

**驗收**
1. 三種訂單皆可正確完成，順序不影響珍奶。
2. 耐心倒數、離開與計數正確。
3. 離開 3 位判敗，重試從正式段開始。
4. 8 份交付通關，3 秒後返校，餐飲樓為橘黃淨化。
5. 面板內滑鼠可操作，Esc 可離開；場景無巡邏與三擊判定。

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
驗收：俯仰停在 ±80°；在 20° 斜坡（好漢坡）可正常上下；PlayerContext.Teleport 後視角方向等於傳送點方向。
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
