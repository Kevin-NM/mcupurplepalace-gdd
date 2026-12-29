# 《銘傳紫霧宮殿》遊戲設計文件

> 非官方課堂作品。場景以銘傳大學桃園校區（龜山）為藍本做低模簡化。Unity 專案在 `Starter/`，操作與開啟方式見 [README](README.md)。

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

### 1.5 硬性限制檢查表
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
- **遊戲圖示與名稱**：`Assets/Icon` 的三張圖在建置前由 `PurplePalaceIcon` 自動套用。手機顯示「紫霧宮殿」；電腦版只換視窗標題（`WindowName`），產品名 `MCUPurplePalace` 決定存檔位置，不能改。
- **規則**：封面不停時間，暫停才停。覆蓋存檔、讀檔取代目前進度、開新遊戲、回封面都要按第二次確認。讀檔與回封面會先用 `PurificationDirector.Cancel()` 取消還沒演完的淨化演出。

### 1.6c 校園紀念冊
- **資料**：`Album` 每關一筆 `{cleared, best, total, challenge, part}`，存在 `SaveData.album`，存檔版本不變。成績只會變好；讀檔時過關章一律跟著 `mask`，舊存檔其他欄位從零開始，開新遊戲清空。
- **回報**：關卡實作 `IKeepsake`（`Gathered` 收集數與總數、`Feat` 挑戰條件目前成立、`Patchy` 現在離開會不會把失誤洗掉），`CampusZoneRegistry.Enter` 在關卡結束時讀一次。中途離開只記收集；拼起來的一趟不給挑戰章。重玩時成績變好也會自動存檔。
- **例外**：11 的圖鑑（`Exam.Album`）和 10 的已讀台詞記在這台電腦上，收集章直接讀它們的數量。10 的挑戰分三章記在 `part`，可以分幾次做到。
- **畫面**：`AlbumBook` 用 `MenuPaper` 的零件，第一面是總覽，之後每頁三關。章的名稱、提示和門檻都在 `Album.pages`。圖由 `tools/library_art/album_tex.py` 產生。

### 1.6d 自由模式
十七關全部淨化後解鎖。進門前先看調整頁：共用的有遊戲速度（×0.5 到 ×2，15 是歌曲速度 ×0.7 到 ×1.3）、不會失敗、時間限制倍率，每一關再加二到四個自己的參數。只調現有的數字，不加關卡內容；每個參數只能停在固定幾格，兩端都驗過打得完。全部預設等於一般遊玩。成績不進紀念冊、不改淨化、不寫存檔。

門口呼叫 `CampusZoneRegistry.Knock`，全部淨化後先開調整頁（`Menu/FreePage.cs`），再由 `Enter` 進關。參數表與範圍在 `Core/Free.cs`，關卡用 `Free.Times`／`Free.Num` 讀。記中途進度的靜態欄位要標 `[Kept]`，自由模式才會先收起來、結束後放回。

### 1.6e 配樂
全部自製，放在 `Starter/Assets/StreamingAssets/Music/`。建置時會核對這個資料夾，出現清單以外的檔案就停止。同檔名的 Ogg 放進執行檔旁邊的 `LocalMusic/` 會優先播放。

| 場景 | 檔名 |
|---|---|
| 封面、設定、開場漫畫 | `CampusTitle` |
| 校園 | `CampusWalk`（還沒淨化任何一區時會變悶，淨化後才清楚） |
| 01、02、03 | `Rewrite`、`Roll`、`Slide`（尖峰時疊上 `SlideRush`） |
| 04、05 | `SoccerCup`、`GymRelay`（大逃跑時疊上 `GymRelayRush`） |
| 06、07、08、09 | `LibraryNight`、`CustomsDesk`、`MagnetLab`、`FiberRush` |
| 10 | `CourtTrial`、`CourtTestimony`、`CourtCross`、`CourtChase`、`CourtTruth`、`CourtVictory`、`CourtRecess` |
| 11、12 | `ExamLoop`（考場內壓到約三成）、`DormNight`（守夜時壓到約兩成） |
| 13、14 | `MovingDay`、`SeasonGarden` |
| 15 | `Stop`（和譜面逐取樣對齊，換掉會對不上拍） |
| 16 | `FoldStreet`（壓成 2D 時會變薄） |
| 17 | `FinalExam`、`FinalExam2`、`FinalExam3`（三個階段各一首） |

### 1.6f 練習、難度、隨時存檔
- **練習**：第一次敲某一關的門會先進練習，三到四步，每步只教一件事，做到就蓋爪印章，做完用紙幕換成正式關卡。場景用原本的關卡，內容與正式關卡不同；08、16 的練習本身就是開頭那一段，做完正式從下一段開始。15 用自己原有的練習。`IDrill.Drills` 交出步驟（`DrillStep`），`Menu/Drill.cs` 負責進行，`DrillCard` 是畫面。練習沿用自由模式的收放機制，所以不會失敗，也不碰成績和存檔。看過的記在 PlayerPrefs `Drill.編號`，開新遊戲會清掉。
- **校園練習**：`CampusWarmup`，第一次進校園教看四周、走路、開地圖、進門。
- **難度**：`Core/Ease.cs`，開新遊戲時選，關卡暫停畫面可換。新手與簡單會自動開練習，並放寬時間、對手與 17 的攻擊，不給挑戰章；新手另外不會失敗，練習的提示也早一點出現。困難是原本的難度，不自動開練習。連續失敗約三次，小熊會提醒可以換成新手。沒選過的舊玩家照原本的難度，開過 1.1.0「輕鬆玩」的算新手。
- **隨時存檔**：關卡實作 `ILevel.Here`（存檔格上的那一句）和 `ILevel.Keep()`（把現在這一刻寫進 `[Kept]` 欄位）。`LevelNotes` 把十七關的 `[Kept]` 欄位打包進 `SaveData.notes`，`zone` 記在哪一關，讀檔後 `Return(zone)` 直接進去。舊存檔沒有這些欄位，照舊回到校園。整份模擬狀態用 `Core/Freeze.cs` 存，欄位改過就視為接不上，只有那一關從頭開始。`[Kept]` 的整數欄位以 0 代表沒有。
- **回到哪裡**：01、02、03、04、06、14、16 是同一刻；05、11 是同一個位置；07 是同一位旅客重新來過；13 是同一箱已放好的東西；08、09、10、12、15、17 是最近的一段、檢查點、台詞點、夜班、那班車、那一階段。
- **美術**：`tools/library_art/drill/` 的 SVG 與規範，`render.py` 轉成 `LibDrill*.png`。

### 1.7 展示順序
由校門看感染狀態，展示資訊改字、設計滾球、餐飲出餐各一次，再展示足球場、明園、正門及結局。

## 2. 腳本介面契約表（Interface Contract）

> 十七關都由 `CampusZoneRegistry.Enter` 進入。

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
| **WeatherRuleHub** | 見 `WeatherRuleHub.cs`（資料來源、門檻、表現三組） | `static Instance`　`WeatherSnapshot Latest`　`string SourceStatus`　`void ReloadNow()`　`void ApplySnapshot(WeatherSnapshot)`　`PalaceRules Evaluate(WeatherSnapshot)` |
| **WeatherSnapshot**（同檔 class） | `string stationName, weather, obsTime`　`float temperature, humidity`（缺值 NaN）　`bool valid` | — |

### 2.5 課程保底相容
- **Rig_Desktop／Rig_VR**：兩者都 Tag `Player`、根上都有 CharacterController；同時只啟用一個。所有遊戲腳本只透過 `PlayerContext`（Root／Motion）與 `IClickable` 取得玩家，不認得具體 Rig。日後 VR 只需補 2 支 Adapter：`VrMotionAdapter : IPlayerMotion`（OnEnable 寫入 PlayerContext）、`VrClickAdapter`（XR Select 時呼叫 `IClickable.OnClick`）。

---

## 3. 三座宮殿玩法與驗收

### 資訊：語法改寫室（螢光青）

**玩法**：在稿紙上推字塊。「主詞＋是＋屬性」排成一直線就成立，橫直都算。主詞是熊、霧、門、箱，屬性是我、停、贏、推。讓「我」碰到「贏」就過關。

**規則**：字塊永遠推得動，釘著銅角的除外。推比停優先，可以把會停的東西推走。沒有屬性的東西摺平，可以踩過去。所有的「我」一起動。

**題目**：六頁，8×4 到 8×6 格，最短 8、18、25、27、33、31 步。依序教：拆句子、補句子、換終點、加一條規則、共用一個「是」、把「我」換成箱子。每頁都證明過有解，少了該頁的規則就無解。

**操作**：WASD 或方向鍵走格子，Z 撤銷，R 重置，H 提示，Esc 暫停。沒有時間限制，也不扣分。

**通關**：第六頁完成後淨化返校，和 04–17 走同一條流程。

### 設計：靈感滾雪球（洋紅）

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

## 4. 氣象資料注意事項
- `O-A0001-001`（自動站）通常沒有天氣現象，`Weather` 多為 `-99`，雨／霧只能靠濕度判斷；要用「雨」「霧」字樣請用 `O-A0003-001`（局屬站）。
- `stationName` 預設「新屋」只是起點；上線前先用瀏覽器打一次 API，從回傳的 `StationName` 挑離龜山最近、資料完整的測站。
- 線上模式的金鑰放在 `StreamingAssets/cwa_api_key.txt`，不進 Git。StreamingAssets 會被打包進執行檔，建置前要先移走。
