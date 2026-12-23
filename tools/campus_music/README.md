# 全遊戲配樂

封面、校園與 04 到 17 關（10、15 除外）的配樂。成品在 `Starter/Assets/StreamingAssets/Music/`，隨遊戲出貨。

1. `compose.py`：自己寫的譜。每一首都從同一句「校園動機」長出來，換速度、調子與樂器。17 有三個階段，各一首。
2. `cover.py`：把譜交給本機的 ACE-Step 1.5（MIT）重新演奏。描述只寫曲風、樂器與情緒，沒有作曲家、作品或遊戲名稱，也不拿現成音樂當參考音。每首最多三個候選：`a` 中等自由、`b` 貼近原譜、`c` 較自由。
3. `pick.py`：檢查破音、突然中斷、速度與和聲跑掉、雜訊、接點，剪成剛好整數小節的無縫循環，對到 −18 LUFS，再打分數。
4. `install.py`：選出要用的版本放進遊戲，記在 `picks.json`。`0` 是直接用程式演奏的譜。要換某一首：`python tools/campus_music/install.py CampusWalk=b`。

中間檔在 `local_test/BGM/`，不進 Git。分數只反映技術品質，好不好聽要用耳朵決定。
