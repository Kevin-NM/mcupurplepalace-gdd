using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;

namespace MingChuan.Level10_Society
{
/// 章節進度與已讀台詞。進度跟著存檔走（SaveData.court），已讀台詞是這台電腦的，用來判斷能不能快轉。
internal static class CourtProgress
{
    /// 已經演完幾章，0 到 3。
    internal static int Done;
    /// 測試換成別的名稱，才不會動到玩家的已讀紀錄。
    internal static string Slot="Court.";
    static HashSet<int> read; static bool dirty;

    static HashSet<int> Seen
    {
        get
        {
            if(read!=null) return read;
            read=new(); foreach(var s in PlayerPrefs.GetString(Slot+"Read","").Split(',')) if(int.TryParse(s,out int n)) read.Add(n);
            return read;
        }
    }
    /// 改過的台詞要重新算沒讀過，所以記內容的雜湊，不記第幾句。
    static int Hash(string t) { unchecked { int h=17; foreach(char c in t) h=h*31+c; return h; } }
    internal static bool Read(string text) => Seen.Contains(Hash(text));
    internal static void Mark(string text) { if(!Free.On && Seen.Add(Hash(text))) dirty=true; }
    internal static void Flush() { if(!dirty) return; dirty=false; PlayerPrefs.SetString(Slot+"Read",string.Join(",",Seen)); PlayerPrefs.Save(); }
    internal static void Forget() { read=null; }

    /// 一章演完就存一次自動存檔。關卡裡校園的鏡頭是關著的，存檔縮圖要借它拍一張。
    internal static bool Save(int chapter)
    {
        if(chapter>Done) Done=chapter;
        if(Free.On) return true;     // 自由模式不寫存檔，也不算讀過
        Flush();
        var registry=CampusZoneRegistry.Instance; if(!registry || !registry.saveProgress) return true;
        var campus=GameObject.FindWithTag("MainCamera"); var cam=campus?campus.GetComponent<Camera>():null; bool was=cam && cam.enabled;
        if(cam) cam.enabled=true;
        try { return SaveData.Write(0,registry); } finally { if(cam) cam.enabled=was; }
    }
}
}
