using System;
using System.IO;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 存讀檔頁：手帳攤開，六張貼上去的照片。00 是自動存檔，01–05 手動。
public sealed partial class DisplaySettingsMenu
{
    readonly SaveData[] slots = new SaveData[6];
    bool saving;
    int confirm = -1;
    string feedback = "";
    TextMeshProUGUI feedbackText;

    void ReleaseSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].thumbnail) Destroy(slots[i].thumbnail);
            slots[i] = null;
        }
    }

    void Browse(bool save)
    {
        if (page != Page.Album) from = page;
        ReleaseSlots();
        for (int i = 0; i < slots.Length; i++) slots[i] = SaveData.Read(i);
        saving = save;
        feedback = save ? "選一格存檔" : "選一張照片回到那時候";
        Album(save ? 1 : 0);
        Sound("turn");
    }

    void Album(int at)
    {
        var s = Fresh(Page.Album, at);
        confirm = -1;
        paper.Veil(s, new Color(.13f, .08f, .22f, title ? .66f : .62f));
        var book = Book(s, .60f);
        book.anchoredPosition = new(0, 22);
        paper.Text(book, saving ? "儲存進度" : "讀取進度", new(-276, 262), new(400, 40), 26, MenuPaper.Ink);
        feedbackText = paper.Text(book, feedback, new(276, 262), new(450, 34), 18, MenuPaper.Plum);
        for (int i = 0; i < slots.Length; i++)
        {
            var data = slots[i]; bool broken = data == null && File.Exists(SaveData.FileName(i));
            int me = i; var card = paper.Group(book, "Slot " + i, new(i < 3 ? -276 : 276, 156 - 164 * (i % 3)), new(470, 150));
            paper.Box(card, new(3, -5), new(470, 150), new Color(.20f, .10f, .30f, .20f));
            var face = paper.Box(card, Vector2.zero, new(470, 150), Color.white);
            paper.Box(card, new(-122, 0), new(212, 122), new Color(.30f, .22f, .42f, .30f));
            if (data != null && data.thumbnail) paper.Photo(card, new(-122, 0), new(208, 117), data.thumbnail);
            else paper.Text(card, broken ? "無法讀取" : "空白", new(-122, 0), new(200, 40), 18, new Color(.36f, .26f, .50f, .7f));
            paper.Box(card, new(-122, 66), new(76, 21), i == 0 ? MenuPaper.Gold : new Color(.70f, .86f, .92f), "LibMenuTape", (i * 23 % 9) - 4);
            paper.Text(card, i == 0 ? "自動" : $"{i:00}", new(110, 50), new(228, 30), 19, i == 0 ? MenuPaper.Rose : MenuPaper.Plum, TextAlignmentOptions.Left);
            if (data != null)
            {
                var area = paper.Text(card, data.area, new(110, 19), new(228, 30), 19, MenuPaper.Ink, TextAlignmentOptions.Left);
                if (area.GetPreferredValues(data.area).x > 226) area.fontSize = 19 * 226 / area.GetPreferredValues(data.area).x;
                paper.Text(card, data.zone > 0 ? data.where : $"淨化 {data.count} / {Trial.Zones}", new(110, -11), new(228, 28), 17, data.zone > 0 ? MenuPaper.Rose : MenuPaper.Mint, TextAlignmentOptions.Left);
                for (int k = 0; k < Trial.Zones; k++) paper.Box(card, new(3 + 12.6f * k, -33), new(10, 7), k < data.count ? MenuPaper.Mint : new Color(.36f, .26f, .50f, .20f));
                paper.Text(card, data.timestamp, new(110, -54), new(228, 24), 15, new Color32(120, 98, 136, 255), TextAlignmentOptions.Left);
            }
            else paper.Text(card, saving && i > 0 ? "存在這裡" : i == 0 ? "過關或離開時自動存" : "還沒有紀錄", new(110, 8), new(228, 30), 17, new Color32(120, 98, 136, 255), TextAlignmentOptions.Left);
            var stamp = paper.Group(card, "Again", new(-122, -4), new(190, 44)); paper.Box(stamp, Vector2.zero, new(190, 44), MenuPaper.Rose); paper.Text(stamp, "再選一次確定", Vector2.zero, new(180, 38), 18, MenuPaper.Cream); stamp.localRotation = Quaternion.Euler(0, 0, 4);
            picks.Add(new MenuPaper.Pick
            {
                area = card, press = () => Choose(me),
                look = on => { face.color = on ? new Color32(255, 222, 140, 255) : Color.white; card.localScale = Vector3.Lerp(card.localScale, Vector3.one * (on ? 1.02f : 1), .3f); stamp.gameObject.SetActive(confirm == me); }
            });
        }
        Add(s, new(0, Thumbs.Pick(-330, -322)), new(240, Thumbs.Pick(46, 66)), Thumbs.Say("返回　Esc", "返回"), null, LeaveAlbum, Thumbs.Pick(18, 24), 0);
    }

    void Tell(string text) { feedback = text; if (feedbackText) feedbackText.text = text; }

    /// 關卡的暫停畫面叫出存檔頁。時間已經停住，存完或返回就交還給它。
    internal static void Store(Action back) { if (!shared) shared = FindFirstObjectByType<DisplaySettingsMenu>(); if (!shared) { back(); return; } shared.stored = back; shared.title = false; shared.opened = Time.frameCount; shared.Browse(true); }
    Action stored; int opened = -1;      // 打開存檔頁的那一下 Enter 或點擊，不能同時選到一格

    void LeaveAlbum()
    {
        if (confirm >= 0) { confirm = -1; Tell("已取消"); return; }
        ReleaseSlots();
        Sound("turn");
        if (stored != null) { var back = stored; stored = null; Clear(); page = Page.Closed; back(); return; }
        if (title) ShowTitle(latest != null ? 2 : 1);
        else ShowPause(saving ? 1 : 2);
    }

    void Choose(int slot)
    {
        if (saving && slot == 0) { Sound("no"); Tell("這格只給自動存檔用"); return; }
        if (!saving && slots[slot] == null) { Sound("no"); Tell("這格沒有可以讀的紀錄"); return; }
        if (confirm != slot && (saving ? File.Exists(SaveData.FileName(slot)) : !title))
        {
            confirm = slot;
            Tell(saving ? "會蓋掉原本的照片，再選一次確定" : "沒存的進度會消失，再選一次確定");
            return;
        }
        confirm = -1;
        if (saving)
        {
            if (!SaveData.Write(slot, CampusZoneRegistry.Instance)) { Sound("no"); Tell("存檔失敗，請檢查磁碟空間"); return; }
            Sound("save");
            ReleaseSlots();
            for (int i = 0; i < slots.Length; i++) slots[i] = SaveData.Read(i);
            feedback = $"已經存進 {slot:00}";
            Album(slot);
        }
        else
        {
            var data = slots[slot];
            StartCoroutine(Across(() => Load(data)));
        }
    }
}
