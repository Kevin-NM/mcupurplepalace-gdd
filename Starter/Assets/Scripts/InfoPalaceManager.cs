using System.Collections;
using UnityEngine;

/// 資訊宮殿流程：四關推進，全破後沿用 CoreDestroyed → DoorPortal（3 秒返校）→ BuildingInfection（青色淨化）。
public sealed class InfoPalaceManager : MonoBehaviour
{
    public PacketSimEngine engine;
    public PacketTableController table;
    public float nextStageDelay = 1.2f;

    public int Stage { get; private set; }
    public bool Completed { get; private set; }

    private static readonly Color Cyan = new Color(0.1f, 1f, 0.92f);
    private IInfoDisplay sign;

    private void OnEnable()
    {
        engine.Cleared += OnCleared;
        GameEvents.CoreDestroyed += OnDestroyed;
    }

    private void OnDisable()
    {
        engine.Cleared -= OnCleared;
        GameEvents.CoreDestroyed -= OnDestroyed;
    }

    private void Start()
    {
        sign = GetComponent<IInfoDisplay>();
        sign?.SetInfo("封包指令台", "按 E 或左鍵操作", Cyan);
        Load(0);
    }

    public void Replay()
    {
        Completed = false;
        table.Unlock();
        sign?.SetInfo("封包指令台", "按 E 或左鍵操作", Cyan);
        Load(0);
    }

    private void Load(int stage)
    {
        Stage = stage;
        var level = PacketLevelData.Levels[stage];
        engine.Load(new PacketBoard(level));
        table.Announce($"第 {stage + 1}／{PacketLevelData.Levels.Length} 題　{level.Title}", level.Hint, false);
    }

    private void OnCleared()
    {
        if (Completed) return;
        bool last = Stage == PacketLevelData.Levels.Length - 1;
        string title = $"第 {Stage + 1}／{PacketLevelData.Levels.Length} 題　{PacketLevelData.Levels[Stage].Title}";
        if (last)
        {
            table.Announce("資訊宮殿連線恢復", "全部封包送達，3 秒後返回校園", true);
            GameEvents.RaiseCoreDestroyed(PalaceId.Info);
            return;
        }
        table.Announce(title, "封包全部送達", true);
        StartCoroutine(Advance());
    }

    private IEnumerator Advance()
    {
        yield return new WaitForSeconds(nextStageDelay);
        if (!Completed) Load(Stage + 1);
    }

    // 正常過關與 F8 除錯共用同一條收尾路徑。
    private void OnDestroyed(PalaceId id)
    {
        if (id != PalaceId.Info || Completed) return;
        Completed = true;
        table.Lock();
        sign?.SetInfo("連線恢復", "正在返回校園", Cyan);
        StartCoroutine(Leave());
    }

    private IEnumerator Leave()
    {
        yield return new WaitForSeconds(nextStageDelay);
        table.Close();
    }
}
