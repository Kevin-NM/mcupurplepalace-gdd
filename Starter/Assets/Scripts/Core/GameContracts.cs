// GameContracts.cs —《銘傳紫霧宮殿》全專案唯一共用契約檔
// 規則：外包 AI 不可修改本檔。所有遊戲腳本只透過本檔溝通，彼此「不直接引用」對方的類別。
// 依賴：僅 UnityEngine。
using System;
using UnityEngine;

/// 三座宮殿 ID。None = 室外安全區。
public enum PalaceId { None = 0, Info = 1, Design = 2, Dining = 3 }

/// 可被點擊的物件（桌面 ClickSelector 或日後 VR Interactor 呼叫）。
public interface IClickable
{
    bool CanClick { get; }
    void OnClick(Vector3 hitPoint);
}

/// 可顯示資訊牌的物件（InfoTag 實作）。
public interface IInfoDisplay
{
    void SetInfo(string title, string body, Color accent);
}

/// 玩家移動狀態（Rig_Desktop 的 PlayerMotor 實作；日後 Rig_VR 另寫 Adapter 實作）。
public interface IPlayerMotion
{
    bool IsMoving { get; }
    bool IsRunning { get; }
}

/// 天氣輸出的全域宮殿規則。由 WeatherRuleHub 計算並 Publish，其他腳本只讀。
[Serializable]
public struct PalaceRules
{
    public bool fog, rain, hot;
    public string summary;       // 顯示用一句話

    public static PalaceRules Standard => new PalaceRules
    {
        summary = "一般天氣：沒有特別變化"
    };
}

public static class WeatherRules
{
    public static PalaceRules Current { get; private set; } = PalaceRules.Standard;
    public static event Action<PalaceRules> Changed;

    public static void Publish(PalaceRules rules)
    {
        Current = rules;
        Changed?.Invoke(rules);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Current = PalaceRules.Standard; Changed = null; }
}

/// 目前玩家（任一 Rig）的共用入口。Rig 上的腳本在 OnEnable 註冊、OnDisable 取消。
public static class PlayerContext
{
    public static bool PanelOpen { get; internal set; }
    public static Transform Root;            // 啟用中的 Rig 根物件（Tag = Player）
    public static IPlayerMotion Motion;

    public static PalaceId Zone { get; private set; } = PalaceId.None;
    public static event Action<PalaceId> ZoneChanged;

    public static bool IsRunning => Motion != null && Motion.IsRunning;

    /// 玩家眼睛位置。
    public static Vector3 HeadPosition
    {
        get
        {
            var cam = Camera.main;
            if (cam) return cam.transform.position;
            return Root ? Root.position + Vector3.up * 1.6f : Vector3.zero;
        }
    }

    public static bool IsPlayer(Collider c)
    {
        return Root && c && (c.transform == Root || c.transform.IsChildOf(Root));
    }

    public static void SetZone(PalaceId zone)
    {
        if (Zone == zone) return;
        Zone = zone;
        ZoneChanged?.Invoke(zone);
    }

    /// 唯一合法瞬移方式：關 CharacterController → 改座標 → 重開。
    public static void Teleport(Vector3 position, float yawDegrees)
    {
        if (!Root) return;
        var cc = Root.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        Root.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
        if (cc) cc.enabled = true;
        Physics.SyncTransforms();
    }

    public static void Teleport(Transform point)
    {
        if (point) Teleport(point.position, point.eulerAngles.y);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Root = null; Motion = null;
        PanelOpen = false; Zone = PalaceId.None; ZoneChanged = null;
    }
}

/// 全域遊戲事件。流程：PalaceCore → CoreDestroyed → DoorPortal 傳回室外 → PalacePurified → BuildingInfection 變色 → AllPurified。
public static class GameEvents
{
    public static event Action<PalaceId> CoreDestroyed;   // PalaceCore 發出；DoorPortal 接收（傳回室外）
    public static event Action<PalaceId> PalacePurified;  // DoorPortal 發出；BuildingInfection 接收（換回乾淨材質）
    public static event Action AllPurified;               // BuildingInfection 發出（最後一棟淨化時）

    public static void RaiseCoreDestroyed(PalaceId id) => CoreDestroyed?.Invoke(id);
    public static void RaisePalacePurified(PalaceId id) => PalacePurified?.Invoke(id);
    public static void RaiseAllPurified() => AllPurified?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { CoreDestroyed = null; PalacePurified = null; AllPurified = null; }
}

/// 專案固定的 Layer 名稱（需在 Tags and Layers 手動建立）。
public static class GameLayers
{
    public const string Player = "Player";     // 兩個 Rig
    public const string Obstacle = "Obstacle"; // 宮殿牆壁、掩體
}
