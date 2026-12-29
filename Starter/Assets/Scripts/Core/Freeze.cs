using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using UnityEngine;

namespace MingChuan.CampusCore
{
/// 把關卡的中途進度變成一串字、再變回來，給存檔用。只認遊戲自己的類別、數字、字串與集合；委派和 Unity 物件跳過。
/// 同一個物件被兩個地方指著，變回來還是同一個。開頭記著所有欄位的樣子，程式改版後對不上就整包不用，不會讀出一半壞掉的進度。
internal static class Freeze
{
    internal static string Pack(Type type,object value)
    {
        using var memory=new MemoryStream(); using(var zip=new DeflateStream(memory,System.IO.Compression.CompressionLevel.Optimal,true)) using(var w=new BinaryWriter(zip,Encoding.UTF8)) { w.Write(Shape(type)); new Writer(w).Put(type,value); }
        return Convert.ToBase64String(memory.ToArray());
    }
    /// 對不上或壞掉就丟例外，由呼叫的人決定怎麼辦。
    internal static object Unpack(Type type,string text)
    {
        using var memory=new MemoryStream(Convert.FromBase64String(text)); using var zip=new DeflateStream(memory,CompressionMode.Decompress); using var r=new BinaryReader(zip,Encoding.UTF8);
        if(r.ReadUInt64()!=Shape(type)) throw new InvalidDataException("進度是別的版本存的"); return new Reader(r).Take(type);
    }

    /// 把整個物件現在的樣子存下來；skip 是不會變的欄位（地圖、排好的表）。
    internal static string Moment<T>(T value,params string[] skip) where T:class { left=skip; try { return Pack(typeof(T),value); } finally { left=none; } }
    /// 倒回原本那個物件裡：唯讀的陣列與清單換內容，其他直接換。畫面拿著的是同一個物件，不用重建。
    internal static bool Pour<T>(string text,T into,params string[] skip) where T:class
    {
        if(string.IsNullOrEmpty(text)) return false; left=skip;
        try
        {
            var from=(T)Unpack(typeof(T),text);
            foreach(var f in Fields(typeof(T)))
            {
                var v=f.GetValue(from); if(!f.IsInitOnly) { f.SetValue(into,v); continue; } var old=f.GetValue(into);
                if(old is Array a && v is Array b) { if(a.Length==b.Length) Array.Copy(b,a,a.Length); } else if(old is IList l && v is IList n) { l.Clear(); foreach(var x in n) l.Add(x); } else if(f.FieldType.IsValueType) f.SetValue(into,v);
            }
            return true;
        }
        catch(Exception e) { Debug.LogWarning("這一刻接不回來，從這一段開頭開始："+e.Message); return false; }
        finally { left=none; }
    }

    // ---------------------------------------------------------------- 有哪些欄位
    static readonly string[] none=Array.Empty<string>(); static string[] left=none;
    static readonly Dictionary<Type,FieldInfo[]> known=new();
    static IEnumerable<FieldInfo> Fields(Type t)
    {
        if(!known.TryGetValue(t,out var all))
        {
            var l=new List<FieldInfo>(); for(var c=t;c!=null && c!=typeof(object) && c!=typeof(ValueType);c=c.BaseType) foreach(var f in c.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)) if(!Skipped(f)) l.Add(f);
            l.Sort((a,b) => { int d=string.CompareOrdinal(a.Name,b.Name); return d!=0?d:string.CompareOrdinal(a.DeclaringType.FullName,b.DeclaringType.FullName); }); known[t]=all=l.ToArray();
        }
        foreach(var f in all) if(Array.IndexOf(left,f.Name)<0) yield return f;
    }
    static bool Skipped(FieldInfo f) => f.IsNotSerialized || typeof(Delegate).IsAssignableFrom(f.FieldType) || typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType) || f.FieldType.IsPointer || f.FieldType==typeof(IntPtr);
    static bool Is(Type t,Type open) => t.IsGenericType && t.GetGenericTypeDefinition()==open;
    static bool Plain(Type t) => t.IsPrimitive || t.IsEnum || t==typeof(string);
    /// 只有這些能存：遊戲自己的類別、基本型別與值。
    static bool Ours(Type t) => t.IsValueType || t.Assembly==typeof(Freeze).Assembly;

    static ulong Shape(Type root)
    {
        ulong h=14695981039346656037; void Add(string s) { foreach(char c in s) { h^=c; h*=1099511628211; } }
        var seen=new HashSet<Type>(); var queue=new Queue<Type>(); queue.Enqueue(root);
        while(queue.Count>0)
        {
            var t=queue.Dequeue(); if(!seen.Add(t)) continue; Add(t.FullName ?? t.Name); if(Plain(t) || t==typeof(System.Random)) continue; if(Nullable.GetUnderlyingType(t) is { } inner) { queue.Enqueue(inner); continue; }
            if(t.IsArray) { queue.Enqueue(t.GetElementType()); continue; } if(t.IsGenericType && !t.IsValueType) { foreach(var a in t.GetGenericArguments()) queue.Enqueue(a); continue; }
            foreach(var f in Fields(t)) { Add(f.Name); queue.Enqueue(f.FieldType); }
        }
        return h;
    }

    // ---------------------------------------------------------------- 寫
    sealed class Same : IEqualityComparer<object> { bool IEqualityComparer<object>.Equals(object a,object b) => ReferenceEquals(a,b); int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o); }
    sealed class Writer
    {
        readonly BinaryWriter w; readonly Dictionary<object,int> met=new(new Same()); internal Writer(BinaryWriter w) => this.w=w;
        internal void Put(Type t,object v)
        {
            if(t.IsEnum) t=Enum.GetUnderlyingType(t);
            if(t.IsPrimitive) { Number(t,v); return; } if(t==typeof(string)) { w.Write(v!=null); if(v!=null) w.Write((string)v); return; }
            if(Nullable.GetUnderlyingType(t) is { } inner) { w.Write(v!=null); if(v!=null) Put(inner,v); return; }
            if(t.IsValueType) { foreach(var f in Fields(t)) Put(f.FieldType,f.GetValue(v)); return; }
            if(v==null) { w.Write((byte)0); return; } if(met.TryGetValue(v,out int id)) { w.Write((byte)1); w.Write(id); return; } w.Write((byte)2); met[v]=met.Count;
            if(t==typeof(System.Random)) return;
            if(t.IsArray) { var a=(Array)v; var e=t.GetElementType(); for(int d=0;d<a.Rank;d++) w.Write(a.GetLength(d)); foreach(var x in a) Put(e,x); return; }
            if(Is(t,typeof(Dictionary<,>))) { var g=t.GetGenericArguments(); var d=(IDictionary)v; w.Write(d.Count); foreach(DictionaryEntry x in d) { Put(g[0],x.Key); Put(g[1],x.Value); } return; }
            if(t.IsGenericType) { var e=t.GetGenericArguments()[0]; var all=new List<object>(); foreach(var x in (IEnumerable)v) all.Add(x); if(Is(t,typeof(Stack<>))) all.Reverse(); w.Write(all.Count); foreach(var x in all) Put(e,x); return; }
            var real=v.GetType(); if(!Ours(real)) throw new InvalidDataException("不能存 "+real); w.Write(real==t?"":real.FullName); foreach(var f in Fields(real)) Put(f.FieldType,f.GetValue(v));
        }
        void Number(Type t,object v)
        {
            switch(Type.GetTypeCode(t))
            {
                case TypeCode.Boolean: w.Write((bool)Convert.ChangeType(v,t)); break; case TypeCode.Single: w.Write((float)v); break; case TypeCode.Double: w.Write((double)v); break; case TypeCode.Char: w.Write((int)(char)v); break;
                case TypeCode.UInt64: w.Write(Convert.ToUInt64(v)); break; default: w.Write(Convert.ToInt64(v)); break;
            }
        }
    }

    // ---------------------------------------------------------------- 讀
    sealed class Reader
    {
        readonly BinaryReader r; readonly List<object> met=new(); internal Reader(BinaryReader r) => this.r=r;
        internal object Take(Type t)
        {
            if(t.IsEnum) return Enum.ToObject(t,Number(Enum.GetUnderlyingType(t))); if(t.IsPrimitive) return Number(t); if(t==typeof(string)) return r.ReadBoolean()?r.ReadString():null;
            if(Nullable.GetUnderlyingType(t) is { } inner) return r.ReadBoolean()?Take(inner):null;
            if(t.IsValueType) { object s=Activator.CreateInstance(t); foreach(var f in Fields(t)) f.SetValue(s,Take(f.FieldType)); return s; }
            byte kind=r.ReadByte(); if(kind==0) return null; if(kind==1) return met[r.ReadInt32()]; int at=met.Count; met.Add(null);
            if(t==typeof(System.Random)) return met[at]=new System.Random();
            if(t.IsArray) return List(t,at);
            if(Is(t,typeof(Dictionary<,>))) { var g=t.GetGenericArguments(); var d=(IDictionary)Activator.CreateInstance(t); met[at]=d; int n=Count(); for(int i=0;i<n;i++) { var k=Take(g[0]); d[k]=Take(g[1]); } return d; }
            if(t.IsGenericType)
            {
                var e=t.GetGenericArguments()[0]; var c=Activator.CreateInstance(t); met[at]=c; int n=Count(); if(c is IList l) { for(int i=0;i<n;i++) l.Add(Take(e)); return c; }
                var add=t.GetMethod(Is(t,typeof(Stack<>))?"Push":Is(t,typeof(Queue<>))?"Enqueue":"Add"); for(int i=0;i<n;i++) add.Invoke(c,new[]{Take(e)}); return c;
            }
            string name=r.ReadString(); var real=name==""?t:typeof(Freeze).Assembly.GetType(name,true); if(!Ours(real) || !t.IsAssignableFrom(real)) throw new InvalidDataException("不認得 "+name);
            var o=FormatterServices.GetUninitializedObject(real); met[at]=o; foreach(var f in Fields(real)) f.SetValue(o,Take(f.FieldType)); return o;
        }
        int Count() { int n=r.ReadInt32(); if(n<0 || n>200000) throw new InvalidDataException("數量不對"); return n; }
        object List(Type t,int at)
        {
            var e=t.GetElementType(); int rank=t.GetArrayRank(); var size=new int[rank]; for(int d=0;d<rank;d++) size[d]=Count(); var a=Array.CreateInstance(e,size); met[at]=a; var i=new int[rank];
            for(long n=a.LongLength;n>0;n--) { a.SetValue(Take(e),i); for(int d=rank-1;d>=0 && ++i[d]==size[d] && d>0;d--) i[d]=0; } return a;
        }
        object Number(Type t) => Type.GetTypeCode(t) switch { TypeCode.Boolean=>r.ReadBoolean(), TypeCode.Single=>r.ReadSingle(), TypeCode.Double=>r.ReadDouble(), TypeCode.Char=>(char)r.ReadInt32(), TypeCode.UInt64=>r.ReadUInt64(), _=>Convert.ChangeType(r.ReadInt64(),t) };
    }
}

/// 每一關的中途進度（標了 [Kept] 的欄位），整包跟著存檔走。
internal static class LevelNotes
{
    const BindingFlags all=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
    static IEnumerable<(ZoneId zone,FieldInfo field,KeptAttribute kept)> Fields()
    {
        for(int i=1;i<=17;i++) { var t=CampusZoneRegistry.Game((ZoneId)i); foreach(var f in t.GetFields(all)) if(f.GetCustomAttribute<KeptAttribute>() is { } k) yield return ((ZoneId)i,f,k); }
    }
    static object Blank(FieldInfo f,KeptAttribute k) => k.fresh || f.FieldType.IsValueType?Activator.CreateInstance(f.FieldType,true):null;

    [Serializable] sealed class Note { public string at,text; } [Serializable] sealed class Book { public List<Note> notes=new(); }

    /// 有進度的欄位才寫，沒玩到一半的關卡不佔地方。
    internal static string Pack()
    {
        var book=new Book(); foreach(var (z,f,k) in Fields())
        {
            var v=f.GetValue(null); if(v==null || f.FieldType.IsValueType && v.Equals(Blank(f,k))) continue;
            try { book.notes.Add(new Note{at=(int)z+"."+f.Name,text=Freeze.Pack(f.FieldType,v)}); } catch(Exception e) { Debug.LogWarning($"{z} 的中途進度存不起來：{e.Message}"); }
        }
        return JsonUtility.ToJson(book);
    }
    /// 讀檔：沒寫到的欄位都清空。別的版本存的就當作沒有。
    internal static void Unpack(string text)
    {
        var got=new Dictionary<string,string>(); if(!string.IsNullOrEmpty(text)) try { foreach(var n in JsonUtility.FromJson<Book>(text).notes) got[n.at]=n.text; } catch(Exception e) { Debug.LogWarning("中途進度讀不出來："+e.Message); }
        // 同一關的幾個欄位要嘛全部接得上，要嘛全部從頭
        var bad=new HashSet<ZoneId>(); var back=new List<(ZoneId zone,FieldInfo field,KeptAttribute kept,object value)>();
        foreach(var (z,f,k) in Fields()) { object v=Blank(f,k); if(got.TryGetValue((int)z+"."+f.Name,out var s)) try { v=Freeze.Unpack(f.FieldType,s); } catch(Exception e) { bad.Add(z); Debug.LogWarning($"{z} 的中途進度接不上，從頭開始：{e.Message}"); } back.Add((z,f,k,v)); }
        foreach(var (z,f,k,v) in back) f.SetValue(null,bad.Contains(z)?Blank(f,k):v);
    }
    internal static List<(FieldInfo,object)> Lift() { var l=new List<(FieldInfo,object)>(); foreach(var (_,f,_) in Fields()) l.Add((f,f.GetValue(null))); return l; }
    internal static void PutBack(List<(FieldInfo field,object value)> l) { foreach(var (f,v) in l) f.SetValue(null,v); }
}
}
