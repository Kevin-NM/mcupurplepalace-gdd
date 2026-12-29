using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// 每次打包前，把程式字串與劇本裡用到的字整理成 Letters.txt，給 Core/Letters.cs 先畫好。
/// 一個字只列一次：共用的程式（選單、校園）是第 0 組，之後依關卡編號。
public sealed class LetterList : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;
    public void OnPreprocessBuild(BuildReport report) => Write();

    [MenuItem("Purple Palace/Write Letter List")]
    public static void Write()
    {
        var groups=new SortedDictionary<int,List<string>>();
        void Add(int g,string text) { if(!groups.TryGetValue(g,out var l)) groups[g]=l=new(); l.Add(text); }
        foreach(var f in Directory.GetFiles(Application.dataPath+"/Scripts","*.cs",SearchOption.AllDirectories).Select(f=>f.Replace('\\','/')).OrderBy(f=>f,System.StringComparer.Ordinal))
        {
            var level=Regex.Match(f,@"/Level(\d\d)_"); var code=Regex.Replace(File.ReadAllText(f),@"(?m)^\s*//.*$","");
            Add(level.Success?int.Parse(level.Groups[1].Value):0,string.Concat(Regex.Matches(code,"\"(?:\\\\.|[^\"\\\\])*\"|'[^'\\\\]'").Select(m=>m.Value)));
        }
        foreach(var play in new[]{"CourtScript","CourtDrill"}) if(Resources.Load<TextAsset>(play) is { } script) Add(10,string.Join("\n",script.text.Split('\n').Where(l=>!l.StartsWith("#"))));
        var seen=new HashSet<char>(); var file=new StringBuilder("0\t"); for(char c='!';c<='~';c++) { seen.Add(c); file.Append(c); }
        foreach(var g in groups) { if(g.Key>0) file.Append(g.Key).Append('\t'); foreach(var text in g.Value) foreach(char c in text) if(c>'~' && !char.IsSurrogate(c) && !char.IsControl(c) && !char.IsWhiteSpace(c) && seen.Add(c)) file.Append(c); file.Append('\n'); }
        var path="Assets/LibraryHall/Resources/Letters.txt"; var now=file.ToString(); if(File.Exists(path) && File.ReadAllText(path)==now) return;
        File.WriteAllText(path,now,new UTF8Encoding(false)); AssetDatabase.ImportAsset(path); Debug.Log($"Letter list: {seen.Count} letters");
    }
}
