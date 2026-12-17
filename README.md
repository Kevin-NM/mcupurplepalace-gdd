# 銘傳紫霧宮殿

以銘傳桃園校區為藍本、由天氣改變潛行規則的 Unity 課堂作品。設計與實作規格見 [GDD](GDD.md)。

用 Unity Hub 加入 `Starter/`，使用 Unity 6000.3.27f1 開啟，等待套件解析後載入 `Assets/Scenes/Main.unity`。

按 Play 後用 WASD 移動、Shift 奔跑、滑鼠轉向。Esc 釋放游標，左鍵重新鎖定。往正前方走可測試 20° 斜坡。

主鏡頭的 B2 點擊系統會偵測準星前方 5 公尺內的物件，略過 Player 層和 Trigger。準星變黃時按左鍵可互動，重新鎖定游標的那一擊不會觸發互動。測試時需在目標或其父物件掛上實作 `IClickable` 的元件，並在目標使用非 Trigger 碰撞器。目前場景只有地面與斜坡，準星會保持白色。
