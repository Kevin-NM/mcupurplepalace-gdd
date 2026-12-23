# 第 10 關配樂

七首都是自製，成品放 `Starter/Assets/StreamingAssets/Music/`，隨遊戲出貨：CourtTrial 開庭、CourtTestimony 證詞、CourtCross 詰問、CourtChase 追擊、CourtTruth 真相、CourtVictory 勝訴、CourtRecess 休庭與調查。

- `compose.py`：程式譜曲，七首都有。`python tools/court_music/compose.py [Trial ...]`，會直接寫進 `LocalMusic/`。
- 本機 ACE-Step 1.5（MIT）生成的候選：只給曲風、樂器、速度與情緒的英文描述，不給作曲家、作品或遊戲名稱，也不用任何現有音樂當參考音。
- `loop.py`：把候選剪成無縫循環。起點與終點都落在重音上，長度是兩小節的倍數，響度對到 −18 LUFS。

目前追擊曲用 ACE-Step 的第 2 個候選（剛好 32 小節，接點相似度最高），其他六首用程式譜曲。詰問、勝訴、真相也生成過候選，但能剪出的循環只有 35 到 50 秒，詰問曲會連續聽很久，所以先用 71 秒的程式譜曲版。要換就把另一個版本複製成同名檔案；試聽頁 `local_test/sound-review/10-試聽.html` 兩種都有。

追擊曲的描述：Fast heroic pursuit theme, driving string ostinato, punchy drums, electric bass, bold brass melody, urgent and triumphant, everything closing in on the truth, energetic retro video game soundtrack, instrumental, no vocals。150 拍、D 小調、90 秒。
