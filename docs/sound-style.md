# 音效風格

2026-12-22 起的共用做法，已用在 01《語法改寫室》、02《靈感滾雪球》與 03《滑盤特快車》。之後各關換音效時照這份做。04–17 與校園目前還是舊音效，換一關、改一關。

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

## 檔案規格

- WAV、44.1 kHz、16 位元、單聲道。
- 開頭 12 毫秒內要有聲音（刻意淡入的霧聲例外），結尾淡到無聲。
- 命名：`動作_兩位數編號.wav`，小寫英文，例如 `push_03.wav`。動作講的是發生什麼事，不是用了什麼素材。

## 放在哪裡

```
tools/sound/kit.py                  各關共用的剪輯、調音與輸出
tools/sound/<關>/make.py            配方：用哪些錄音、怎麼疊。要改聲音就改這裡再重跑
tools/sound/<關>/kenney/*.ogg       有用到的原始錄音（CC0）
tools/sound/<關>/patches/*.json     make.py 產生，game-sfx 的格式
Starter/Assets/Sound/Resources/Sound/<關>/*.wav、sounds.json    遊戲讀的成品
Starter/Assets/Sound/Resources/GameMixer.mixer                  四軌：Music、Effects、Interface、Ambience
Starter/Assets/Sound/CREDITS.md     來源與授權
```

重做：`python tools/sound/info/make.py`，只重做幾個：`python tools/sound/info/make.py push stamp`。需要 game-sfx skill 的 `sfx.py`（位置可用環境變數 `GAME_SFX` 指定）和 ffmpeg。

## 在程式裡用

```csharp
var sound = SoundBoard.Open(transform, "Info");   // 資料夾名稱；關卡物件刪掉時一起收掉
sound.Play("push", 1, pan);                       // 名稱、音量倍率、左右、音高倍率
sound.Bed("fan", .5f);                            // 持續的環境聲，0 是淡出
sound.Bed("roll_small", level, pitch);            // 每格更新音高，例如滾動聲
```

- 設定頁的主音量是 `AudioListener.volume`，在混音器之後，對所有軌都有效。
- 混音器目前只有 01、02、03 的音效與 `Rewrite.ogg`、`Roll.ogg`、`Slide.ogg`（加上尖峰的 `SlideRush.ogg`）走。其他關換音效時，配樂也一起接到 Music 軌。

## 驗收

1. `make.py` 沒有 FAIL，同一組版本的響度差在 1.5 dB 內。
2. Earshot 的 `realness` 批次檢查：接觸類應判為真實或不確定。設計音會偏向合成，這是預期的。濾得太窄、切得太短的真實錄音也會被判成合成，先放寬低通再換素材。
3. 最後由人耳決定。量測數字不能代替試聽，沒聽過就寫「未實聽」。
