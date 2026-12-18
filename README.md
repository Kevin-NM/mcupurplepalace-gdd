# 銘傳紫霧宮殿

以銘傳桃園校區為藍本、由天氣改變潛行規則的 Unity 課堂作品。設計與實作規格見 [GDD](GDD.md)。

用 Unity Hub 加入 `Starter/`，使用 Unity 6000.3.27f1 開啟，等待套件解析後載入 `Assets/Scenes/Main.unity`。

按 Play 後用 WASD 移動、Shift 奔跑、滑鼠轉向。Esc 釋放游標，左鍵重新鎖定。往正前方走可測試 20° 斜坡。

主鏡頭的 B2 點擊系統會偵測準星前方 3.6 公尺內的物件，略過 Player 層和 Trigger。準星變黃時按左鍵可互動，重新鎖定游標的那一擊不會觸發互動。測試時需在目標或其父物件掛上實作 `IClickable` 的元件，並在目標使用非 Trigger 碰撞器。目前大樓外牆沒有點擊功能，準星會保持白色。

## P4 紙箱偽裝

在 Main 按 Play，按 **C** 或滑鼠右鍵套上紙箱，再按一次解除。紙箱內靜止時可見度為 0，移動時為 0.5，移速減半且無法奔跑。解除後可見度和移速恢復正常。紙箱無法防止近距離接觸被抓。

一般天氣下沒有時間限制。把 `Starter/Assets/StreamingAssets/weather.json` 的 `AirTemperature` 改成 33 並存檔，確認高溫生效後進箱，畫面下方會顯示熱度條與剩餘時間。從零熱度開始，4 秒後自動解除，冷卻 3 秒才能再進箱。提前出箱時每秒消退 2 秒熱度。一般天氣下累積的箱內時間也會計入途中升溫後的限制。測試後可將氣溫改回 24.5。

## P6 感染核心

資訊宮殿已改為[封包指令台](docs/資訊宮殿_封包大冒險指令台.md)。走近機房中央的沙盤，按 E 或左鍵進入。用箭頭和跳板安排路線，按 RUN 讓封包小車抵達同色端口。左鍵放置或旋轉，右鍵收回，1、2 選道具，空白鍵執行或停止，R 歸位，Esc 離開並保留道具。四關全過後 3 秒返校，資訊樓轉為青色。

設計和餐飲目前仍使用三擊流程。進入宮殿後往前走，讓準星對準漂浮的雕塑或湯鍋。準星變黃後按左鍵三次，頭頂資訊牌會顯示剩餘次數。每次命中會閃光並放大，最後一次會在 0.5 秒內縮小消失，接著自動回到室外。三棟淨化後顯示「ALL PURIFIED」。

要換成掃描模型，可在 Main 的 `Palace_Design/Core` 下替換造型子物件，保留根物件上的 PalaceCore 和 InfoTag。將模型中心對齊根物件並調整大小。預設在執行時停用 MeshCollider，若根物件沒有啟用中的碰撞器，會依模型範圍建立 BoxCollider。腳本不改模型材質。

## P3 宮殿門

在 Main 按 Play，走向大樓正面的門，或在 3.6 公尺內用準星對準門板按左鍵。進入宮殿後轉身，走進或點擊出口即可回到原大樓前。所有門共用 0.75 秒傳送冷卻。目前只有餐飲宮殿有巡邏守衛，被抓後會回到該宮殿起點。設計宮殿正改為[攝影玩法](docs/設計宮殿_奇蹟快門畫廊.md)，完成前暫用三擊核心。

Editor 或 Development Build 可按 F8 模擬摧毀核心。每次依資訊、設計、學餐順序選第一座未完成的宮殿，與目前位置無關。約 1 秒後（資訊宮殿為 3 秒）回到對應門外並封門，再過 0.6 秒啟動大樓淨化。

## P2 大樓淨化

在 Main 按 Play，走上好漢坡。依序選取 `BLD_Info`、`BLD_Design`、`BLD_Dining`，在 Inspector 的 Building Infection 元件選單執行 **Test Purify**。每棟約 2 秒由下往上還原牆面和窗戶，紫燈熄滅，資訊牌標題轉綠並顯示「已淨化」。三棟完成後顯示「ALL PURIFIED」。這個選單只測大樓效果，不會封門。

大樓沿用 Floor 預製物件。Targets 留空時自動收集子物件的 MeshRenderer，Clean Material 留空會還原各材質槽。中文資訊牌勾選 Use System Font 使用微軟正黑體，其他平台可直接指定 Font。

## P1 天氣規則

在 Main 按 Play，起點左前方有天氣看板。修改 `Starter/Assets/StreamingAssets/weather.json` 存檔後，每 0.5 秒檢查一次。F5 立即重讀，F6 依序預覽晴、霧、雨、高溫，再回到最新觀測。檔案損壞會保留上次規則並顯示讀取失敗。

測試自動更新時，留在校門、退出 F6 覆寫，依下表修改第一站的 `WeatherElement`。每次存檔後不按 F5，確認一秒內看板與效果同步，上一種效果已關閉。最後一列恢復預設值。

| Weather | AirTemperature | RelativeHumidity | 校門效果 |
|---|---:|---:|---|
| 濃霧 | 24 | 95 | 戶外起霧 |
| 雨 | 24 | 60 | 雨粒子播放 |
| 高溫 | 33 | 60 | 紅燈閃爍 |
| 晴 | 24.5 | 70 | 霧、雨、紅燈都關閉 |

可同時設定 `Weather` 為「陣雨」、`RelativeHumidity` 為 0.95、`AirTemperature` 為 33，確認濃霧、降雨和紅燈一起出現。溫度改為 -99 後應顯示 --°C，紅燈熄滅。展示物件由 `_Systems` 上的 WeatherDemo 在執行時建立，預設使用微軟正黑體，其他平台請指定 Board Font。

線上模式需在 StreamingAssets 放入單行金鑰 `cwa_api_key.txt`，取消 WeatherRuleHub 的 Use Local File，預設每 600 秒查詢新屋。金鑰檔已排除於 Git，**發佈前請移出 StreamingAssets**，避免隨遊戲打包。

## B3 立體資訊牌

從起點看向斜坡，可見「HaoHan / 20° ramp」。繞行時牌面應朝向鏡頭，頭部距牌中心超過 12 公尺時隱藏。示範使用 TMP 預設 Liberation Sans，中文內容請在 `font` 指定包含所需字形的 TMP 字型資產。

在物件根節點掛上 `InfoTag`，用 `heightOffset` 設定相對原點的世界高度，`sizeMul` 調整尺寸，`showDistance = 0` 取消距離限制。呼叫 `SetInfo(title, body, accent)` 可更新內容。`SetVisible(false)` 會持續隱藏，直到呼叫 `SetVisible(true)` 恢復距離判斷。
