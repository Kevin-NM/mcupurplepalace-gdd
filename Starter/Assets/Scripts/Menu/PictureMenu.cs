using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 設定裡的畫質頁：左邊選一檔，右邊逐項調。改了馬上看得到，離開時記住。
public sealed partial class DisplaySettingsMenu
{
    readonly List<(Fidelity.Item item, int pick, TextMeshProUGUI value)> dials = new();
    readonly List<(int kind, Image dot)> levels = new();
    TextMeshProUGUI pictureNote;
    static string PictureWord => Fidelity.Title(Fidelity.Current) + (Fidelity.Detected ? "（自動）" : "");

    void OpenPicture()
    {
        Sound("turn"); if (page == Page.Settings) { AudioListener.volume = savedVolume / 100f; }
        dials.Clear(); levels.Clear();
        var s = Fresh(Page.Picture); paper.Veil(s, new Color(.13f, .08f, .22f, .42f)); var book = Book(s, .56f);
        paper.Text(book, "畫質", new(-262, 222), new(380, 40), 26, MenuPaper.Ink);
        pictureNote = paper.Text(book, "", new(-262, 178), new(392, 30), Thumbs.Pick(15, 19), new Color32(120, 98, 136, 255));
        string[] rows = { "自動偵測", "低　順暢優先", "中　平衡", "高　最好看" };
        for (int i = 0; i < rows.Length; i++)
        {
            int kind = i - 1; float deep = Thumbs.Pick(48, 66); var row = paper.Group(book, rows[i], new(-262, 124 - Thumbs.Pick(54, 71) * i), new(372, deep)); var face = paper.Box(row, Vector2.zero, new(372, deep - 2), MenuPaper.Kraft); var dot = paper.Box(row, new(-158, 0), new(20, 20), MenuPaper.Plum); paper.Text(row, rows[i], new(18, 0), new(300, 38), Thumbs.Pick(19, 23), MenuPaper.Ink, TextAlignmentOptions.Left);
            levels.Add((kind, dot)); picks.Add(new MenuPaper.Pick { area = row, press = () => PickLevel(kind), look = on => face.color = on ? MenuPaper.Gold : MenuPaper.Kraft });
        }
        paper.Text(book, "右邊改任何一項就會變成自訂。\n覺得卡，先降「解析度比例」和「陰影」。", new(-262, Thumbs.Pick(-128, -190)), new(392, 60), Thumbs.Pick(15, 18), new Color32(120, 98, 136, 255), TextAlignmentOptions.Center, true);
        paper.Text(book, "自訂", new(262, 222), new(380, 40), 26, MenuPaper.Ink);
        for (int i = 0, n = 0; i < Fidelity.Count; i++)
        {
            var item = (Fidelity.Item)i; if (Thumbs.On && item is Fidelity.Item.Texture or Fidelity.Item.Sync) continue;      // 手機上不需要，讓其他列高一點
            float deep = Thumbs.Pick(40, 57); var row = paper.Group(book, Fidelity.Name(item), new(262, 170 - Thumbs.Pick(43, 61) * n++), new(380, deep)); var face = paper.Box(row, Vector2.zero, new(380, deep - 2), MenuPaper.Kraft); paper.Text(row, Fidelity.Name(item), new(-96, 0), new(160, 32), Thumbs.Pick(17, 21), MenuPaper.Ink, TextAlignmentOptions.Left);
            dials.Add((item, picks.Count, paper.Text(row, "", new(92, 0), new(176, 32), Thumbs.Pick(17, 21), MenuPaper.Plum))); picks.Add(new MenuPaper.Pick { area = row, press = () => { Fidelity.Set(item, Fidelity.Value(item) + 1); ShowPicture(); }, look = on => face.color = on ? MenuPaper.Gold : MenuPaper.Kraft });
        }
        Add(book, new(262, Thumbs.Pick(-212, -208)), new(220, Thumbs.Pick(46, 66)), Thumbs.Say("返回　Esc", "返回"), null, LeavePicture, Thumbs.Pick(18, 24), 0); ShowPicture();
    }
    void PickLevel(int kind)
    {
        if (kind >= 0) Fidelity.Use((Fidelity.Preset)kind); else if (Camera.main) Fidelity.Detect(Camera.main); ShowPicture();
    }
    void ShowPicture()
    {
        foreach (var (item, _, text) in dials) text.text = "‹　" + Fidelity.Word(item) + "　›";
        foreach (var (kind, dot) in levels) dot.color = (kind < 0 ? Fidelity.Detected : !Fidelity.Detected && kind == (int)Fidelity.Current) ? MenuPaper.Rose : new Color(.36f, .26f, .50f, .22f);
        pictureNote.text = Fidelity.Detected ? Thumbs.Say("這台電腦適合「", "這台裝置適合「") + $"{Fidelity.Title(Fidelity.Current)}」" : "目前是「" + Fidelity.Title(Fidelity.Current) + "」";
    }
    /// 右邊的項目用左右鍵調；其他時候照常移動。
    bool Adjusted(Keyboard k)
    {
        int way = k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame ? -1 : k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame ? 1 : 0; if (way == 0) return false;
        foreach (var (item, pick, _) in dials) if (pick == focus) { if (way < 0 && Fidelity.Value(item) == 0) { focus = 1; Sound("move"); return true; } if (way > 0 && Fidelity.Value(item) == Fidelity.Steps(item) - 1) return true; Fidelity.Set(item, Fidelity.Value(item) + way); Sound("notch"); ShowPicture(); return true; }
        return false;
    }
    void LeavePicture() { Fidelity.Save(); Sound("turn"); Spread(); }
}
