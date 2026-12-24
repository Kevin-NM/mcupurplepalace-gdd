using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;

/// 先把遊戲會用到的字畫進字型圖。字型是開遊戲時才從系統字型建立的，每個字第一次出現要花兩毫秒多，
/// 一句新台詞就會卡一下。這裡每幀只畫一點點，進關卡時先畫那一關的字。
/// 字的清單 Letters.txt 由 Editor/LetterList.cs 在打包前從程式與劇本整理出來，一行一組：共用的在 0，關卡在 1 到 17。
public sealed class Letters : MonoBehaviour
{
    const float Calm=3, Busy=8; const int Most=16;    // 每幀最多花幾毫秒（平常、進關卡的頭一秒多）、最多幾個字
    static readonly List<(int group,string text)> waiting=new(); static float hurry; TMP_FontAsset font;
    internal static int Left { get { int n=0; foreach(var w in waiting) n+=w.text.Length; return n; } }

    internal static void Begin(GameObject on,TMP_FontAsset font)
    {
        waiting.Clear(); var list=Resources.Load<TextAsset>("Letters"); if(!list || !font) return;
        foreach(var line in list.text.Split('\n')) { int at=line.IndexOf('\t'); if(at>0 && int.TryParse(line.Substring(0,at),out int g)) waiting.Add((g,line.Substring(at+1).TrimEnd('\r'))); }
        on.AddComponent<Letters>().font=font;
    }
    /// 要進第幾關了，那一關的字先畫。
    internal static void First(int level)
    {
        int i=waiting.FindIndex(w=>w.group==level); if(i<0) return; var g=waiting[i]; waiting.RemoveAt(i); waiting.Insert(0,g); hurry=Time.realtimeSinceStartup+1.6f;
    }

    IEnumerator Start()
    {
        yield return null; var watch=new Stopwatch(); float each=2.5f;
        while(waiting.Count>0)
        {
            var (group,text)=waiting[0]; float room=Time.realtimeSinceStartup<hurry?Busy:Calm; int n=Mathf.Clamp(Mathf.FloorToInt(room/each),1,Mathf.Min(text.Length,Most));
            watch.Restart(); font.TryAddCharacters(text.Substring(0,n),out string _); each=Mathf.Lerp(each,Mathf.Clamp((float)watch.Elapsed.TotalMilliseconds/n,.05f,20),.3f);
            if(n>=text.Length) waiting.RemoveAt(0); else waiting[0]=(group,text.Substring(n)); yield return null;
        }
        Destroy(this);
    }
}
