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
| 1 共用流程與資訊關（已實作） | 面板獨占玩家輸入、關閉恢復視角。資訊關 2026-12-22 改為推字塊解謎《語法改寫室》，走 `CampusZoneRegistry.Enter`。 |
| 2 設計關（已實作） | 2026-12-22 改為滾球關《靈感滾雪球》，走 `CampusZoneRegistry.Enter`。 |
| 3 餐飲關 | 沿用面板輸入規則，移除本關巡邏，完成教學、排隊、料理、時限、耐心與重試。 |
| 4 表現與平衡 | 補齊三種淨化、音效、提示與紙雕資產。首玩計時含探索 10～15 分鐘，依實測調整。 |
| 5 發行驗收 | 各區只計一次淨化，正門通關觸發結局。驗證中途離開、重試、游標與天氣，再建置及實玩 Win64。 |

設計關已改為靈感滾雪球，資訊關已改為語法改寫室，通關後返校並分別淨化為洋紅與青色，音效列入第 4 步。

## 1. 企劃總覽

### 1.1 一句話
17 區紙雕校園全部開放，含 R 體育館的第三人稱彈簧跑酷、P 觀光語文大樓的紙雕海關、AA 科技大樓的電磁拔河、CC 資訊網路大樓的光纖衝浪、BB 社會科學大樓的紙片大法庭、EE 綜合教學大樓的考場找碴輪迴、N 第一宿舍的手電筒守夜、T/O 學生宿舍的立體收納、明園的四季變形解謎、候車亭的節奏關、側門的 2D／3D 翻轉平台解謎，以及正門的三階段總決戰（打回去、探照燈找巨獸、全校紙飛機齊射，最後親手揮出一擊）。任選五區淨化後挑戰正門，支援陣容依實際淨化的區域決定，操作與存檔見 [README](README.md)。

### 1.2 核心循環
步行或 M 地圖傳送 → 挑戰資訊、設計、餐飲、足球場、明園 → 各關淨化後返校並自動存檔 → 正門三階段決戰與結局。可從出口返回校園。沒有共用生命數。

面板開啟時暫停移動、轉向和世界點擊，左鍵操作，Esc 收起並恢復第一人稱。餐飲暫停倒數。天氣不改變訂單時限。

### 1.3 操作（Rig_Desktop）
| 動作 | 按鍵 |
|---|---|
| 移動／跑步 | WASD／按住 Shift |
| 視角 | 滑鼠（俯仰 ±80°） |
| 互動（門、機關） | 左鍵或 E（游標鎖定時，從畫面中心射線） |
| 解鎖游標 | Esc（再點左鍵重新鎖定） |
| 重讀天氣 | F5 |
| 天氣覆寫循環（無→晴→霧→雨→高溫） | F6 |

### 1.4 天氣 → 宮殿規則（WeatherRuleHub 唯一輸出）
| 條件（可同時成立） | 判定 | 效果 |
|---|---|---|
| 濃霧／高濕 | `Weather` 含「霧」或 `RelativeHumidity ≥ 90` | 宮殿 PS1 距離霧（Linear，End 14 m） |
| 下雨 | `Weather` 含「雨」 | 雨滴粒子跟隨玩家 |
| 高溫 | `AirTemperature ≥ 30` | 宮殿紅色警戒燈閃爍＋紅紫霧 |
| 都不成立 | — | 標準數值 |
| 缺值 | 數值 ≤ -90（含 -99）視為缺值；`Weather` 為 `-99`／空字串視為無 | 該條件不成立，看板顯示 `--` |
| 離線／無金鑰／找不到測站 | — | 套用標準規則，看板顯示「離線：標準規則」 |

### 1.5 硬性限制檢查表（所有外包產出都要對照）
- [ ] 無 `SceneManager.LoadScene`：單一場景 `Main.unity`，宮殿在地底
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
├─ Rig_Desktop  [Tag Player][Layer Player]  CharacterController, PlayerMotor
│   └─ CameraPivot (y=1.6)
│       └─ Main Camera [Tag MainCamera]  ClickSelector   (Far Clip = 300)
├─ Rig_VR       [Tag Player][Layer Player]  ← 預設 inactive；XR Origin + CharacterController（本期只保留結構）
├─ UI_Screen    Canvas(Overlay)：Crosshair, WeatherHUD(TMP), BoxOverlay, HeatBar, BoxStatus(TMP), CaughtFlash, WinBanner
├─ Outdoor (Y=0)
│   ├─ Gate_WeatherBoard       校門氣象總看板（World Canvas + TMP，接到 WeatherRuleHub.weatherDisplays）
│   ├─ MCU Campus（CampusStage）  主校園，執行時由 CampusLayout.json 與 CampusZ01–17.fbx 建立
│   └─ （十七個門口由 CampusZoneRegistry 執行時建立，每關是另外建立的物件，不在場景裡）
```
場景規則：
- 掛腳本的物件用 **scale = 1 的空物件**當根，方塊放在子物件再縮放。
- 每一關執行時建立在離校園一千單位以上的地方，各自帶鏡頭，離開時整個刪掉。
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

### 1.6c 校園紀念冊
- **資料**：`Album` 每關一筆 `{cleared, best, total, challenge, part}`，存在 `SaveData.album`，存檔版本不變。成績只會變好；讀檔時過關章一律跟著 `mask`，舊存檔其他欄位從零開始，開新遊戲清空。
- **回報**：關卡實作 `IKeepsake`（`Gathered` 收集數與總數、`Feat` 挑戰條件目前成立、`Patchy` 現在離開會不會把失誤洗掉），`CampusZoneRegistry.Enter` 在關卡結束時讀一次。中途離開只記收集；拼起來的一趟不給挑戰章。重玩時成績變好也會自動存檔。
- **例外**：11 的圖鑑（`Exam.Album`）和 10 的已讀台詞記在這台電腦上，收集章直接讀它們的數量。10 的挑戰分三章記在 `part`，可以分幾次做到。
- **畫面**：`AlbumBook` 用 `MenuPaper` 的零件，第一面是總覽，之後每頁三關。章的名稱、提示和門檻都在 `Album.pages`。圖由 `tools/library_art/album_tex.py` 產生。

### 1.6d 自由模式
十七關全部淨化後解鎖。進門前先看調整頁：共用的有遊戲速度（×0.5 到 ×2，15 是歌曲速度 ×0.7 到 ×1.3）、不會失敗、時間限制倍率，每一關再加二到四個自己的參數。只調現有的數字，不加關卡內容；每個參數只能停在固定幾格，兩端都驗過打得完。全部預設等於一般遊玩。成績不進紀念冊、不改淨化、不寫存檔。

### 1.7 展示順序
由校門看感染狀態，展示資訊改字、設計滾球、餐飲出餐各一次，再展示足球場、明園、正門及結局。

## 2. 腳本介面契約表（Interface Contract）

> 以下為 v1 介面基線。2026-12-23 起十七關都走 `CampusZoneRegistry.Enter`，`DoorPortal`、`PalaceCore`、`BuildingInfection`、`InfoTag`、`Billboard` 與 `PalaceId` 已移除，可從提交 `4eef79a` 查看。
### 2.1 檔案、掛載位置、依賴
**每支腳本只依賴 `GameContracts.cs`**（＋Unity 內建：UI、TMPro、InputSystem、Networking），彼此零引用 → 任何一支可單獨寫、單獨替換。

| # | 檔案（類別） | 掛在 | 實作介面 | 發出 | 訂閱 | 寫入 PlayerContext |
|---|---|---|---|---|---|---|
| 0 | GameContracts（已完成） | — | — | — | — | — |
| B1 | PlayerMotor | Rig_Desktop | IPlayerMotion | — | — | Root, Motion |
| B2 | ClickSelector | Main Camera | — | 呼叫 `IClickable.OnClick` | — | — |
| 1 | WeatherRuleHub | _Systems | — | `WeatherRules.Publish` | — | — |

### 2.2 事件流程
```
WeatherRuleHub ──Publish(PalaceRules)──► WeatherRules.Current ◄──讀── 校園天光與地面
ClickSelector ──OnClick──► CampusZoneEntrance ──► CampusZoneRegistry.Enter(區) ──► 建立關卡（ILevel）＋共用暫停
關卡 ──Finish(過關)──► MarkPurified(區) ──► OnZoneStateChanged ──► CampusZones ──► PurificationDirector.Begin(區)
                                         ├► 自動存檔
                                         └(打完正門或第 17 區) RaiseAllPurified ──► CampusPassport 顯示橫幅
```

### 2.3 共用契約摘要（全文見 `GameContracts.cs`）
| 型別 | 成員 |
|---|---|
| `interface IClickable` | `bool CanClick {get;}`　`void OnClick(Vector3 hitPoint)` |
| `interface IPlayerMotion` | `bool IsMoving {get;}`　`bool IsRunning {get;}` |
| `struct PalaceRules` | `fog, rain, hot`　`summary`　`static Standard` |
| `static WeatherRules` | `Current`　`event Changed`　`Publish(rules)` |
| `static PlayerContext` | `Root, Motion`　`PanelOpen`　`IsRunning`　`HeadPosition`　`IsPlayer(Collider)`　`Teleport(Vector3, float yaw)` |
| `static GameEvents` | `AllPurified`（`Action`）　`RaiseAllPurified()` |
| `static GameLayers` | `Player = "Player"`, `Obstacle = "Obstacle"` |

### 2.4 各腳本公開成員（鎖死；可加 private，不可增減 public）
| 類別 | public 欄位（型別 = 預設值） | public 屬性／方法 |
|---|---|---|
| **PlayerMotor** `[RequireComponent(CharacterController)]` | `Transform cameraPivot`　`float walkSpeed=3`　`float runSpeed=5.5`　`float mouseSensitivity=0.1`　`float gravity=-20`　`float pitchLimit=80` | IPlayerMotion 4 成員（`AllowRun` 預設 true、`SpeedMultiplier` 預設 1） |
| **ClickSelector** `[RequireComponent(Camera)]` | `float maxDistance=5`　`LayerMask hitMask=~0`　`Image crosshair`　`Color normalColor=white`　`Color hoverColor=(1,0.85,0.2)` | `IClickable Hovered {get;}` |
| **WeatherRuleHub** | 見 4.2-P1 骨架（資料來源 7、門檻倍率 5、表現 9） | `static Instance`　`WeatherSnapshot Latest`　`string SourceStatus`　`void ReloadNow()`　`void ApplySnapshot(WeatherSnapshot)`　`PalaceRules Evaluate(WeatherSnapshot)` |
| **WeatherSnapshot**（同檔 class） | `string stationName, weather, obsTime`　`float temperature, humidity`（缺值 NaN）　`bool valid` | — |

### 2.5 課程保底相容
- **Rig_Desktop／Rig_VR**：兩者都 Tag `Player`、根上都有 CharacterController；同時只啟用一個。所有遊戲腳本只透過 `PlayerContext`（Root／Motion）與 `IClickable` 取得玩家，不認得具體 Rig。日後 VR 只需補 2 支 Adapter：`VrMotionAdapter : IPlayerMotion`（OnEnable 寫入 PlayerContext）、`VrClickAdapter`（XR Select 時呼叫 `IClickable.OnClick`）。

---

## 3. 三座宮殿玩法與驗收

### 資訊：語法改寫室（螢光青）

> 2026-12-22 起取代封包指令台，已實作。舊版規格見[計畫書](docs/資訊宮殿_封包大冒險指令台.md)，程式可從提交 `46bcd4d` 取回。

**玩法**：在稿紙上推字塊。「主詞＋是＋屬性」排成一直線就成立，橫直都算。主詞是熊、霧、門、箱，屬性是我、停、贏、推。讓「我」碰到「贏」就過關。

**規則**：字塊永遠推得動，釘著銅角的除外。推比停優先，可以把會停的東西推走。沒有屬性的東西摺平，可以踩過去。所有的「我」一起動。

**題目**：六頁，8×4 到 8×6 格，最短 8、18、25、27、33、31 步。依序教：拆句子、補句子、換終點、加一條規則、共用一個「是」、把「我」換成箱子。每頁都證明過有解，少了該頁的規則就無解。

**操作**：WASD 或方向鍵走格子，Z 撤銷，R 重置，H 提示，Esc 暫停。沒有時間限制，也不扣分。

**通關**：第六頁完成後淨化返校，和 04–17 走同一條流程。

### 設計：靈感滾雪球（洋紅）

> 2026-12-22 起取代奇蹟快門畫廊，已實作。舊版規格見[設計稿](docs/設計宮殿_奇蹟快門畫廊.md)，程式可從提交 `016cdfe` 取回。

**玩法**：狐狸推著紙球，黏起比球小的東西，越滾越大。同一件東西先是障礙，後來被捲走。

**流程**
1. 桌面：4 公分滾到 18 公分，撞開書牆，從製圖板滑到地上。
2. 工作室與畫廊：滾到 1.1 公尺，正門打開。
3. 前庭：滾到 4.4 公尺，捲走紫霧雕塑。雕塑從開場就看得到。

**規則**：每件東西有自己的門檻（球要多大）。黏上後體積照門檻的三次方增加。撞到太大的東西會彈開，撞得重會掉二到四件，掉的東西可以再撿。球不會掉回這一段的起點以下。

**時間**：三段各 150、170、170 秒，時間到只重來這一段，每次多給兩成。

**操作**：WASD 或方向鍵推球（相對鏡頭），滑鼠或 Q、E 轉視角，空白鍵衝刺，Esc 暫停。只用鍵盤也能玩，往旁邊推時鏡頭會慢慢跟過去。

**尺度**：全程以公尺計算，三段是同一個空間。球每大一倍，畫面用的比例就縮一半，看不出切換，但陰影與精度維持一致。

**通關**：雕塑被拔起來插在球上，紫霧轉成洋紅散開，淨化返校。

### 餐飲：滑盤特快車（暖橘）

> 2026-12-23 起取代三秒快廚，已實作。舊版規格見[計畫書](docs/餐飲宮殿_瓦利歐三秒快廚.md)，程式可從提交 `4eef79a` 取回。

**玩法**：在長吧台一端把餐滑給走過來的學生，再接住他滑回來的空碗。樂趣在同時顧好幾條吧台：預判、連續滑出、順路接碗。

**操作**：W、S 或上下鍵換吧台，J、K、L 或 1、2、3 直接滑出飯糰、湯麵、珍奶，空白鍵搖上菜鈴，Esc 暫停。

**五個時段**

| 段 | 吧台 | 餐 | 新東西 |
|---|---|---|---|
| 09:50 第一盤 | 1 | 飯糰 | 教滑出與接碗，不扣心 |
| 10:10 下課十分鐘 | 2 | 加湯麵 | 換吧台 |
| 11:20 排隊的人變多了 | 3 | 加珍奶 | 趕課的同學、上菜鈴 |
| 11:50 餓鬼學長來了 | 4 | 三種 | 餓鬼學長要兩份，第一份只退一半 |
| 12:10 中午尖峰 | 4 | 三種 | 最後每條吧台各一位餓鬼學長 |

**失誤**：走到底、碗掉地上、送錯、沒人接，各扣一顆心，共三顆。失誤時全場停一下把笑話演完，其他客人退一步，同一瞬間的多個失誤只扣一顆。用完只重來這一段，每次重來客人慢一點，鈴也是滿的。

**同一瞬間的先後**：先算按鍵（換吧台在出餐之前），再算客人走、盤子接住、空碗接住，最後才判定走到底與掉落。剛好送到、剛好趕到都算玩家贏。盤子與空碗走不同滑道，不會互撞。

**保證有解**：客人進門前，用同一套規則和一位反應普通的自動玩家從當下場面試演到清空，一次失誤都沒有才放人進來，否則晚一點再試。

**通關**：四位餓鬼學長吃飽變回牛奶色，紫霧散成暖橘，大家圍著吧台跳舞，淨化返校。

## 4. 外包 AI 發包指令包

### 4.1 紙雕美術方向與素材清單

**成品目標：可愛的 2.5D 立體紙雕校園。** 保留第一人稱探索與低模 3D 空間，搭配白邊紙片角色。參考《紙片瑪利歐》的手作紙材與立體書層次，角色、建築、圖案與介面均採原創設計。以銘傳山坡校園的日常暖色襯托宮殿的神祕紫霧。

- **校園入口示範**：從校門看上坡道，先做一段紙磚步道、扶手和一棟校舍立面。用厚紙板牆、凸窗框、分層招牌、剪紙樹叢與雲朵表現遠近，以暖光和柔和陰影凸顯紙張厚度。
- **宮殿辨識**：資訊用螢幕與機櫃、設計用畫筆與畫架、學餐用餐具與餐桌。
- **感染與淨化**：感染時以紫色紙晶、藤蔓和漂浮紙屑包圍入口。淨化時沿用由下往上的變色順序，紫霧散去、原色恢復、紙花展開。遵守 §1.5，以內建材質切換、燈光與動畫實作，不使用自訂 Shader。
- **示範驗收**：在遊戲視角確認三棟入口、天氣看板與感染狀態易辨識，裝飾不擋準星或動線。先比較同一視角的感染與淨化效果，再批次製作其他素材。沿用可用素材，僅為缺少的角色與特殊插畫生圖，減少重複生成與截圖分析。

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

**Unity 匯入設定**：Sprite → Texture Type `Sprite (2D and UI)`、Compression `None`。平鋪貼圖 → Wrap `Repeat`。灰盒階段沿用現有像素素材與 `Point` 設定。紙雕示範先試 `Bilinear`，以白邊清晰、紙紋不閃爍為準。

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
}
行為：
- OnEnable：PlayerContext.Root = transform; PlayerContext.Motion = this。OnDisable：若 Motion == this 則 Root、Motion 設 null。
- 游標：Start 鎖定（Locked + 隱藏）；Esc 解鎖；未鎖定時按左鍵重新鎖定。未鎖定時不轉視角、不移動。
- 視角：delta = Mouse.current.delta.ReadValue() * mouseSensitivity（絕對不乘 Time.deltaTime）。左右 = transform.Rotate(0, delta.x, 0)（不要另存 yaw 變數，因為瞬移會直接改 transform 旋轉）；上下 = 累積 pitch，Clamp ±pitchLimit，寫入 cameraPivot.localRotation。
- 移動：WASD 取得方向（相對 transform），Shift 時用 runSpeed；重力：isGrounded 且下落時 vy = -2；CharacterController.Move 一次完成。
- IsMoving = 輸入向量長度 > 0.1；IsRunning = IsMoving && Shift。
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

> 2026-12-23 移除。建築資訊牌隨舊宮殿一起拿掉。原規格可從提交 `4eef79a` 查看。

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
  由 PalaceRules.Standard 起算，設定 fog、rain、hot 三個旗標。
  summary 例：「濃霧：校園起霧，看不遠／高溫：陽光更強」，皆不成立 → 「一般天氣：沒有特別變化」。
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

> 2026-12-23 移除。外觀改由 `CampusZones` 與 `CampusFog` 處理。原規格可從提交 `4eef79a` 查看。

#### P3｜DoorPortal.cs（進出宮殿＋流程中樞）

> 2026-12-23 移除。進關改走 `CampusZoneRegistry.Enter`。原規格可從提交 `4eef79a` 查看。

#### P4｜BoxDisguise.cs（紙箱偽裝）

> 2026-12-22 移除。各關都不再有守衛，按 C 或右鍵套紙箱已經沒有用途。原規格可從提交 `016cdfe` 查看。

#### P5｜SimpleGuard.cs（紙片守衛）

> 2026-12-22 移除。最後一個守衛在餐飲宮殿，早已停用。原規格可從提交 `016cdfe` 查看。

#### P6｜PalaceCore.cs（感染核心，可用舊掃描物件）

> 2026-12-23 移除。各關自己回報過關。原規格可從提交 `4eef79a` 查看。

### 附：整合驗收清單（全部到位後）
1. Play → 校門看板顯示天氣（本機檔）→ 3 棟紫樓頭頂「感染中」。
2. 改 `weather.json` 4 種天氣，各自 1 秒內生效（霧／雨／紅燈／看板文字）。
3. 每棟：進門 → 被抓回起點 → 點核心 3 下 → 回門口 → 由下往上變色、轉綠。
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
