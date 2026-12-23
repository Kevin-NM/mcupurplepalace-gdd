# 音效風格

2026-12-22 起的共用做法，十七關、校園與手帳選單都照這份做。之後新增聲音也照這份。

## 三條原則

1. **碰得到的東西用真實錄音。** 腳步、推動、落地、紙張、蓋章、門、金屬、布，都從 CC0 錄音剪輯疊層，不再用 C# 正弦波加雜訊即時合成。
2. **規則與介面可以設計，但要和配樂同調。** 敲擊音優先用有清楚音高的錄音（鐵罐、玻璃）調到音階上，合成音只墊在底下。
3. **寧可少。** 一個動作一個聲音。環境底噪沒有必要就不放。常聽到的聲音要短、要小聲。

## 材質

| 關 | 世界的材質 | 主要錄音 |
|---|---|---|
| 01 語法改寫室 | 木製鉛字塊、稿紙、紙箱、橡皮大印章、舊電腦開關 | card-shove／card-slide（摩擦）、impactWood_light／medium（木頭）、bookFlip／bookPlace（紙）、cloth（霧） |
| 02 靈感滾雪球 | 一顆什麼都黏的球。黏上的聲音分八種：紙、木、金屬、布、塑膠、玻璃陶石膏、橡膠、植物，底下共用一層很輕的「貼上去」 | card-place（紙）、impactPlank／chop（木）、metalPot／metalClick（金屬）、cloth（布）、chip-lay／die-throw（塑膠）、impactGlass_light（玻璃）、impactPunch（橡膠）、footstep_grass（植物）、footstep_concrete／carpet（滾動） |
| 03 滑盤特快車 | 學校餐廳：瓷盤、麵碗、塑膠杯在上蠟的木吧台上滑，布門簾、鍋子、叫人的桌鈴 | card-slide／card-shove（滑行摩擦）、impactPlate_light／medium（瓷盤與碗）、chip-lay／impactGeneric_light（塑膠杯）、impactWood_light（木檯面）、impactPlate_heavy／impactGlass_heavy（摔破）、footstep_snow（咬飯）、cloth（門簾、接住）、impactBell_heavy（桌鈴） |
| 04 曲球破防 | 校園足球場：皮球、球鞋、草皮、球網、鐵門柱。踢球是主角，輕、中、火焰三級。觀眾不用人聲，是小拍手加兩面學生大鼓（136 拍，和配樂同速）。章魚王是濕皮革、皮帶與老船殼 | impactPunch（球的悶響）、footstep_grass（草皮、雨）、card-fan＋cloth（球網）、impactBell_heavy（門柱）、impactWood（企鵝倒地）、beltHandle／creak 放慢（章魚王）、card-place（拍手）、impactSoft_heavy（大鼓、拍地） |
| 05 地板是紫霧 | 體育館：木地板、軟墊、磁磚、鐵櫃四種落腳，彈簧墊與繩帶、單槓、羽毛、籃網。觀眾不用人聲，全是幾百個小拍手 | footstep0x（木地板、鐵櫃）、footstep_carpet＋impactSoft（軟墊）、footstep_concrete（磁磚）、cloth（起跳、翻滾）、beltHandle（彈簧的餘震）、card-fan（籃網、羽毛）、impactPunch（撞擊、踩球）、card-place（拍手）、creak 放慢（大浪） |
| 06 靜音金燈 | 夜裡的圖書館：木地板、地毯、舊書、銅提燈，加上會叫的木板、磁磚、石板。小聲和太大聲是兩種材質，不是同一個檔案調音量：踮腳是布鞋碰地毯，走路是鞋底踩木地板。雷聲、滑動的書架、地下的騷動是「掩護」，是這關少數可以大聲的時候 | footstep_carpet＋cloth（踮腳、地毯）、footstep0x＋impactWood_medium（走路）、creak（會叫的木板、書架、鐵門）、footstep_concrete（磁磚、石板）、cards-pack-open（紙團）、bookFlip／bookPlace／card-slide（書）、metalLatch（燈、鏡子）、impactSoft_heavy 放慢（雷）、metalPot（警衛的鈴）、impactGlass＋impactTin（水晶花） |
| 07 紙雕海關 | 紙和木頭做的櫃檯、木柄橡皮章、銅軸地球儀、老映像管 X 光機 | impactWood_heavy＋impactPlank＋bookPlace＋chop 對齊在同一瞬間（啪）、bookFlip／card-slide／card-place（證件）、chip-lay／die-throw（地球儀格子）、dice-shake 放慢（輸送帶）、switch（繼電器）、card-shove＋bookPlace 放慢（立體書翻頁）、dropLeather（跳出來的行李）、metalLatch＋impactMetal_heavy 放慢（停電）、cloth 放慢（風、專機起飛） |
| 08 電磁拔河 | 鐵皮發條玩具、鋼地板、一條磁束、滿屋子的鐵箱。磁束是一口不停的鋼鐘：紅 N 是 C 加上面的八度，藍 S 是 G、沒有八度所以比較空；推的時候多一層往外掃的風。張力高時加上繩索吱嘎與接點劈啪 | impactBell_heavy_002（磁束）、creak（繩索）、metalClick／switch（接點、發條、換極）、impactMetal／impactPlate／metalPot（機器人、貨箱、鐵橋與撞擊）、cloth（飛行、吸氣）、footstep_concrete（走路） |
| 09 光纖衝浪 | 塑膠衝浪板在玻璃光纖上滑。數位世界可以唱歌，但每個音都先是一次真實的敲擊：青色是玻璃，橘色是鐵片，封包是塑膠籌碼，防火牆與核心是石頭、粗繩和大鐘 | drawKnife／card-slide（滑行）、impactGlass（青色、光點）、impactTin＋switch（橘色）、chips-collide（封包）、impactMining（防火牆、拳頭）、creak 放慢（核心咆哮）、cloth（風） |
| 10 紙片大法庭 | 木造法庭、紙片角色、鐵絞盤。角色不用人聲，各用一種東西說話：審判長是老木頭、鷹川是按筆、鵝學長是木門吱嘎、狐小紅是玻璃、阿里是布、小熊是軟槌 | impactWood_heavy／impactPlank（法槌、拍桌）、card-fan／bookFlip（紙片動作）、metalClick／creak（絞盤與吊燈）、footstep_carpet／cloth（旁聽席騷動） |
| 11 考場第 8 號 | 很安靜的階梯教室，沒有東西比時鐘大聲。紙、鉛筆、椅子、冷氣，窗外跟著時間換：蟬、雨、蟲。異常的聲音都很輕，當線索不當答案。停電那節冷氣也停，只剩雨和遠雷；拆穿偽裝是布料散開的「噗」，鏡子修好是玻璃敲出的兩個音 | metalClick／metalLatch（時鐘）、card-slide 切碎（寫字）、creak（椅子）、footstep_concrete（磨石子地）、impactBell_heavy_002（下課鐘） |
| 12 手電筒守夜 | 半夜的寢室，聲音就是玩法：四個方向四種材質，別的地方不重複用。門是皮鞋與金屬門把，陽台是玻璃，衣櫃是悶的衣架互撞，上舖是床板與紙屑。校貓是唯一有清楚音高的聲音 | footstep_concrete／metalLatch（門）、impactGlass_medium（敲窗）、impactTin／metalPot（衣架）、creak 放慢（床板、鬼的低吼）、cards-pack-open（紙屑）、cloth（風、鬼的氣聲） |
| 13 爆倉大搬家 | 家當落進瓦楞紙箱：每次落箱都是「東西本身」加「底下的空紙箱」。膠帶、標籤、封箱章是獎勵。軟的被壓扁是棉被漏氣，紫霧一律用布料聲（躲開、噗一聲散掉、大團頂開蓋子），最後的扣子是金屬卡榫 | cloth／metalPot／impactPlate_light／impactWood（家當）、bookPlace＋impactSoft（紙箱）、cards-pack-open 密集連撕（膠帶）、cloth 放慢（壓扁與紫霧）、metalLatch（扣子） |
| 14 明園 | 很安靜的庭園，八種地面、四季各一條幾乎聽不到的空氣聲，溪水與紫霧的呼吸各一條循環。素材沒有水，水泡用真實氣泡那種短促上滑的音，底下墊布與雪。居民的叫聲是短滑音墊吱嘎聲，紫霧只用布料與低頻，不嚇人 | footstep_grass／snow（草、落葉、雪）、impactGlass_light（結冰）、impactMining（石磨）、creak（青蛙、竹子）、cloth（紫霧、大水） |
| 15 末班車節拍 | 夜裡的站牌：喇叭是敲玻璃的餘音疊成的簧片聲，迷你車像鐵皮小喇叭，雙節車低沉帶一聲悶撞，門鈴是玻璃和鐵罐。玩家自己的動作用敲擊：招手是拍手，刷卡是開關「喀」 | impactGlass_medium（餘音）、impactTin、bookPlace、switch、metalLatch、cloth |
| 16 紙片摺疊 | 整條紙街往下收，0.34 秒時啪一聲闔上；撐開是一張張紙往上彈。翻到下一頁是一大張紙慢慢掀過去再落定；彈頁是一疊紙連續彈開；捲紙的霧是低沉的布料滾動 | card-shove／slide（往下收）、bookPlace＋impactPlank（闔上、立牌倒地）、card-place（彈起、彈頁）、bookFlip＋card-fan（換頁）、cloth 放慢（捲紙的霧） |
| 17 期中期末巨獸 | 考卷、課桌、校鐘堆成的巨獸，對上一枝紅筆。每一招的預警是不同材質：印泥、滾動的鉛筆、畫線、手搖鈴 | doorOpen／doorClose 每秒敲二十幾下（吼聲）、card-shuffle（考卷）、impactBell（鈴與鐘）、chop＋impactPlank（紅筆） |
| 校園 | 最常聽到，所以最小聲。四種地面各六七個腳步，其餘只在玩家碰到東西時才響，沒有風聲鳥鳴的循環 | footstep_concrete、footstep0x、footstep_grass（腳步） |
| 手帳選單 | 會疊在每一首曲子上，所以完全沒有音高，全部是紙、鉛筆與日期章 | bookFlip、card-slide、bookPlace |

換關時先在這張表加一列，再開始挑錄音。同一種材質在不同關用同一批錄音，聽起來才是同一個世界。

## 音量層級（單檔 LUFS，誤差 ±1）

| 層級 | 目標 | 例子 |
|---|---|---|
| 重頭戲，一頁一次 | −18 到 −20 | 蓋章、過關短句、淨化 |
| 改變局面 | −22 到 −24 | 規則成立、字塊落下、物件站起或摺平 |
| 一直在做的事 | −24 到 −26 | 推字塊、撞牆、翻頁 |
| 背景動作 | −28 到 −30 | 腳步、停好、撤銷、拒絕 |
| 配樂 | 約 −30（播放時） | 檔案做到 −18，由 `PalaceMusic.TrackGain` 壓低 |

真峰值不超過 −1 dB。響度在檔案裡就對好，`sounds.json` 的 `volume` 維持 1。

## 調性

| 關 | 配樂 | 音效可用的音 |
|---|---|---|
| 01 | G 大調，84 拍 | G A B D E（G 大調五聲） |
| 02 | F 大調，112 拍 | F G A C D（F 大調五聲） |
| 03 | C 大調，126 拍，尖峰時加一層 | C D E G A（C 大調五聲） |
| 04 | D 大調，136 拍（`SoccerCup.ogg`） | D E F♯ A B（D 大調五聲） |
| 05 | C 大調，146 拍，大逃跑時加一層 `GymRelayRush` | C D E G A（C 大調五聲） |
| 06 | C 大調／A 小調 | A C D E G（A 小調五聲） |
| 07 | D 大調，129 拍 | D E F♯ A B（D 大調五聲） |
| 08 | C 大調，129 拍 | C D E G A（C 大調五聲） |
| 09 | A 小調，164 拍 | A C D E G（A 小調五聲） |
| 10 | D 小調為主，真相與勝訴轉 D 大調 | D F A 為主，大調時用 D A B |
| 11 | E 小調（配樂 `ExamLoop.ogg`） | E G A B D（E 小調五聲，只有對錯、下課鐘、鏡子用到） |
| 12 | D 小調（`DormNight.ogg`），天亮轉 F 大調 | D F A 為主，天亮用 F A C |
| 13 | G 大調，和 G 小調很接近 | G A C D E（兩邊都不衝突的五聲） |
| 14 | G 小調 | G B♭ C D F（G 小調五聲） |
| 15 | C 大調，120 拍，最後三分之一升到 D 大調 | 跟著譜面的音，每個音各錄一個檔 |
| 16 | G 大調 | G A B D E（G 大調五聲） |
| 17 | F 大調 | F G A C D（F 大調五聲） |
| 校園 | G 大調 | G A B D E（只有淨化與進球用到） |

2026-12-23 起全部換成自製曲，調性照譜寫，和音效對得上：校園與封面 G 大調、04 D 大調、05 C 大調、06 A 小調、07 D 大調、08 C 大調、09 A 小調、11 E 小調、12 D 小調、13 G 大調、14 G 小調、16 G 大調、17 F 大調（第一階段 D 小調）。新音效照這裡選音。

- 成立、往前：往上走。散掉、失去：一條往下的線，不換和弦。
- 高音不超過 B5，低通約 5 kHz，避免刺耳。

## 變化

- 一直會聽到的聲音至少 4 個版本，每個版本是不同的真實敲擊，不是同一個檔案改音高。
- 偶爾才聽到的 2 到 3 個，只播一次的 1 個。
- `SoundBoard` 用發牌方式輪播，不會連續重複；音高預設 ±3%，音量 ±1 dB。有音高的聲音 `pitch` 設 0，不然會走音。

## 會連續響幾百次的聲音

02 黏東西的做法，之後類似的關卡照用。

- 單檔 −27 LUFS、0.1 到 0.26 秒，同一種材質至少 5 個不同的真實敲擊，`gap` 45 毫秒，同時最多 3 個。
- 連著撿時音量逐步降到約一半，太密的直接省略。
- 連到第 4 件起，每隔一件加一個 −31 LUFS 的五聲音階音往上爬，停下 0.9 秒就歸零。
- 音高跟著球的大小變低，從 4 公分到 4 公尺大約低一個八度。
- 滾動聲用 `Bed(名稱, 強度, 音高)`，每格跟著速度與大小改，停下來就沒有聲音。循環檔由幾百小段真實摩擦與腳步疊成，不用雜訊。

## 好幾條線同時在響

03 四條吧台一起滑盤子、接碗的做法。

- 三種餐具用三種材質，閉著眼也分得出送出去的是哪一種；同一種至少 5 個不同的真實敲擊。
- 滑出去的聲音 0.35 秒內結束，頭 0.05 秒是盤子離手的一聲，後面是摩擦尾巴。盤子在路上不另外放循環聲，四條同時滑才不會糊成一片。
- 左右位置照吧台上的距離擺：廚師在右，門口在左。
- 每種失誤一個輪廓：咬人是撲上來加脆的一口，摔碗是最亮的碎裂，送錯是往下兩個音加一聲悶的，沒人接是遠遠一聲加回音。
- 快掉下去的碗用越來越密的碰撞提醒，不用警報聲。
- 尖峰時的忙碌感放在配樂的第二層，音效不加大。

## 會一直響著、又要傳達狀態的聲音

08 磁束的做法。

- 用一段真實的鐘聲切成小段重疊成循環，低通 1.5 kHz 以下，音高隨張力升到大約一個小七度，不必變大聲也聽得出變緊。
- 危險不要只靠音量：過了安全範圍才加第二層（繩索吱嘎），快斷才加第三層（劈啪）。
- 每格都呼叫 `Bed`，音高不要剛好給 1（給 1 會走慢速淡入）。
- 磁束有紅藍兩極時，用兩條循環交叉淡化，不是改同一條的音高：張力已經用掉音高了，極性要靠音色分。切換那一下另外給兩個音，最後停在那一極自己的音上（N 停在 C，S 停在 G）。

## 跟著速度走的聲音，與兩種顏色

09 衝浪的做法。

- 滑行聲用真實的摩擦錄音織成循環，裡面每隔固定距離有一下很輕的玻璃接縫聲。速度越快音量、音高和接縫都一起變快，跳起來就完全停掉，所以不會變成一直響的雜音。
- 風聲另外一軌，音量跟速度的平方走，慢的時候幾乎聽不到。
- 青和橘不靠音高分，靠材質分：青色是玻璃、高、往上兩個音；橘色是鐵片、低一個六度，前面有一聲繼電器。切換、穿過閘門都用同一套，閉著眼也知道現在是哪一色。
- 連吃的光點從 E4 爬到 A5，共八級，斷掉就從頭來。
- 核心的每個攻擊先有預告聲，再有落地聲。

## 沒有素材的生物

`weave.py` 的 `snarl()`：悶的開門聲與敲擊聲每秒連打二十幾下，像彈舌的 R。次數和速度往下掉是生氣，往上是害怕。只靠放慢的吱嘎聲會剩下低頻，小喇叭聽不到。

## 預警聲

- 長度和舊版一樣，在該躲的那一刻收尾，尾巴不能拖過去。
- 每一招用不同材質，不只是不同音高。
- 程式裡的觸發點不動，只換聲音。

## 要跟著拍子的提示音

15 的做法。聲音就是題目，換音色不能換到時間。

- 先量舊檔的起音（音量第一次到最大值的 10%），新檔照著對齊。數字存在 `tools/sound/stop/old_onsets.json`，`check.py` 檢查相差不超過 1 毫秒。
- 每個音高各出一個檔。用一個檔改播放速度，起音會跟著伸縮。
- 照樣用 `PlayScheduled` 排時間，不經過 `SoundBoard`。音檔要 48 kHz、PCM、預先載入。
- 題目（車子、門鈴）和玩家的動作（招手、刷卡）用不同類的材質，混在一起也分得出誰在響。`check.py` 會找每個聲音最像的另一個檔案，必須是同一種聲音。
- 要騙人的聲音，前 0.08 秒必須和真的一樣，連音量也一樣。
- 太平的長音聽起來像機器：加一點自然衰減、起伏和氣聲。

## 要用耳朵找方向的關卡

12 的做法。

- 一個方向一種材質，露臉、出來、逃走也用同一種，玩家不必記音高。
- `tools/sound/dorm/check.py` 量每個聲音和別的方向最像的是哪一個，距離太近就是 BAD；同時檢查起音不晚於舊檔 20 毫秒、4 kHz 以上的能量不過多。
- 左右用聲道，前後用低通：在背後的聲音變悶、稍微小聲，轉過去就變清楚。
- 不該照的東西（校貓）用純音，鬼全部沒有明確音高。

## 夜裡或安靜的關卡

06 的做法。

- 玩家要靠耳朵判斷大小聲時，兩種狀態用不同材質的錄音。踮腳 −34、走路 −26、踩爛紙團 −19 LUFS。
- 材質的差別要和規則一致：現在地毯、木地板、會叫的木板、磁磚、石板傳的遠近都不同，所以各有走路與踮腳兩組聲音；規則上沒有差別的就用同一組。
- 掩護用的聲音（雷、書架滑動）比腳步大 5 LUFS 以上，而且結束得乾脆，玩家一聽就知道不能再跑。
- 角色的反應先給預告：館長先翻身（快吵醒了），再醒來，最後才噓人。

## 檔案規格

- WAV、44.1 kHz、16 位元、單聲道（15 是 48 kHz，和配樂一樣）。
- 開頭 12 毫秒內要有聲音（刻意淡入的霧聲例外），結尾淡到無聲。
- 命名：`動作_兩位數編號.wav`，小寫英文，例如 `push_03.wav`。動作講的是發生什麼事，不是用了什麼素材。

## 放在哪裡

```
tools/sound/kit.py                  各關共用的剪輯、調音與輸出
tools/sound/weave.py                06 起多用這份：自動找起音、把好幾個錄音對齊成一下、把錄音小段織成循環或有形狀的單發
tools/sound/<關>/make.py            配方：用哪些錄音、怎麼疊。要改聲音就改這裡再重跑
tools/sound/<關>/kenney/*.ogg       有用到的原始錄音（CC0）
tools/sound/<關>/patches/*.json     make.py 產生，game-sfx 的格式
Starter/Assets/Sound/Resources/Sound/<關>/*.wav、sounds.json    遊戲讀的成品
Starter/Assets/Sound/Resources/GameMixer.mixer                  四軌：Music、Effects、Interface、Ambience
Starter/Assets/Sound/CREDITS.md     來源與授權
```

15 不用 game-sfx 的格式：`python tools/sound/stop/make.py` 重做，`python tools/sound/stop/check.py` 檢查。

重做：`python tools/sound/info/make.py`，只重做幾個：`python tools/sound/info/make.py push stamp`。需要 game-sfx skill 的 `sfx.py`（位置可用環境變數 `GAME_SFX` 指定）和 ffmpeg。

## 在程式裡用

```csharp
var sound = SoundBoard.Open(transform, "Info");   // 資料夾名稱；關卡物件刪掉時一起收掉
sound.Play("push", 1, pan);                       // 名稱、音量倍率、左右、音高倍率
sound.Bed("fan", .5f);                            // 持續的環境聲，0 是淡出
sound.Bed("roll_small", level, pitch);            // 每格更新音高，例如滾動聲
```

- 設定頁的主音量是 `AudioListener.volume`，在混音器之後，對所有軌都有效。
- 所有配樂都走混音器的 Music 軌，檔案一律做到 −18 LUFS，音量在 `PalaceMusic.TrackGain` 調。
- 選單用 `SoundBoard.Open(transform,"Menu",true)`，關卡暫停時照樣出聲；其他手帳畫面用 `DisplaySettingsMenu.Cue(名稱)`。
- 資料夾不能叫 `Library`，`.gitignore` 會整個略過，06 用 `LibraryHall`。

## 驗收

1. `make.py` 沒有 FAIL，同一組版本的響度差在 1.5 dB 內。
2. Earshot 的 `realness` 批次檢查：接觸類應判為真實或不確定。設計音會偏向合成，這是預期的。濾得太窄、切得太短的真實錄音也會被判成合成，先放寬低通再換素材。
3. 最後由人耳決定。量測數字不能代替試聽，沒聽過就寫「未實聽」。
