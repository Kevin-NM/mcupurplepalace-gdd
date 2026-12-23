using System;
using System.Collections.Generic;

namespace MingChuan.Level11_Teaching
{
/// 一趟考試的步驟。七節課、兩次下課，最後一節分三段拆穿紫霧。
internal enum Step { Learn, Easy, Plain, Hall, Roll, Dark, Stair, Hard, Profs, Eyes, Boxes, Won }

/// 這一步的題目。遊戲照著擺，答案也只看這裡。
internal sealed class Question
{
    internal Step step;
    internal int odd=-1, guestStage;            // 考場的異常；-1 是正常
    internal int kid=-1, tell=-1;               // 冒充的同學與他露出的破綻
    internal readonly int[] look=new int[3];    // 走廊：真的 EE-008 的地墊、窗簾、掛牌
    internal readonly int[] wrong={-1,-1,-1,-1};// 每扇門哪一樣不對；-1 是真的
    internal readonly int[,] door=new int[4,3]; // 每扇門實際的樣子
    internal int[] diffs=Array.Empty<int>();    // 鏡子裡不一樣的東西
    internal readonly int[] faults={-1,-1,-1};  // 三位教授的破綻；-1 是真的
    internal readonly string[] labels=new string[3]; // 三個交卷箱的字
    internal int right;                         // 門、教授、箱子的正確編號

    /// 交卷是 0、翹課是 1；其他步驟是編號（點名是同學，其他是第幾扇、第幾位、第幾個）。
    internal bool Good(int answer) => step switch
    {
        Step.Learn or Step.Easy or Step.Plain or Step.Dark or Step.Hard => answer==(odd>=0?1:0),
        Step.Roll or Step.Eyes => answer==kid,
        Step.Hall or Step.Profs or Step.Boxes => answer==right,
        Step.Stair => Array.IndexOf(diffs,answer)>=0,
        _ => false
    };
}

/// 第 11 關的全部規則，不碰 Unity。遊戲、tools/exam_proof 與測試共用這一份。
/// 答錯只退一節，而且不會退過存點（第 2 節，以及第 4 節起的每一節）；下課和最後一節答錯就在原地換一題；同一節第二次答錯也是。
internal sealed class ExamRun
{
    internal const int Periods=7, Steps=(int)Step.Won, KidCount=7, Tells=5, Features=3, MirrorCount=7, Faults=5, Diffs=2;
    internal const int Hot=14, Guest=31, OddCount=32;
    /// 0 一眼看出，1 要找，2 要和正常的考場比較。
    internal static readonly int[] tier={1,0,1,0,0,0,1,0,0,1,0,0,0,1,1, 0,0,1,1,1,1,1,1,2,2,2,2,2,2,2,1,1};
    /// 停電那一節只用閃電一亮就看得出來的大東西。
    internal static readonly int[] darkPool={1,4,5,7,11,12,16,22};
    internal static readonly string[] fakeLabels={"交倦處","父卷處","交卷廚","文卷處","交卷虎"};
    internal const string TrueLabel="交卷處";

    static readonly int[] period={1,2,3,0,4,5,0,6,7,7,7,7}, back={0,1,1,3,4,5,6,7,8,9,10,11};
    internal static int PeriodOf(Step s) => period[(int)s];
    internal static Step BackOf(Step s) => (Step)back[(int)s];
    internal static bool Exam(Step s) => s is Step.Learn or Step.Easy or Step.Plain or Step.Dark or Step.Hard;

    // 圖鑑：考場 32、冒充 5、門 3、鏡子 7、教授 5、最後兩格是認識第 8 號與全部答對。
    internal const int StampTell=32, StampDoor=37, StampMirror=40, StampFault=47, StampEight=52, StampPerfect=53, Stamps=54;

    readonly Random dice;
    internal readonly bool hasTemp;
    internal Step step=Step.Learn;
    internal int misses, guestSeen, furthest;
    internal readonly int[] tries=new int[Steps+1];
    internal readonly bool[] plan=new bool[Steps+1];
    internal readonly HashSet<int> used=new(), found=new();
    internal readonly List<int> stamps=new();   // 這一趟蓋到的章
    readonly bool[] told=new bool[Steps+1];
    int lastOdd=-1, lastKid=-1, lastTell=-1;
    internal Question q;
    /// 自由模式的調整：怪事難度（0 明顯、1 原本、2 隱密）、答錯不退回去。
    internal int level=1; internal bool calm;

    internal ExamRun(int seed,bool hasTemp) { dice=new Random(seed); this.hasTemp=hasTemp; NewPlan(); Ask(); }

    int Roll(int n) => dice.Next(n);
    int Other(int n,int not) { if(not<0) return Roll(n); int k=Roll(n-1); return k>=not?k+1:k; }
    void Shuffle<T>(IList<T> a) { for(int i=a.Count-1;i>0;i--) { int k=Roll(i+1); (a[i],a[k])=(a[k],a[i]); } }

    /// 四節要判斷的考試裡有 2 或 3 節有異常，而且前兩節至少有一節，先讓人看過怪東西長什麼樣子。
    void NewPlan()
    {
        var slots=new[]{(int)Step.Easy,(int)Step.Plain,(int)Step.Dark,(int)Step.Hard};
        do { int odd=2+Roll(2); Shuffle(slots); for(int i=0;i<4;i++) plan[slots[i]]=i<odd; } while(!plan[(int)Step.Easy] && !plan[(int)Step.Plain]);
    }

    /// 這一步能出哪些難度。答錯過就放軟一級。
    internal static int[] Ladder(Step s,int missed) => s switch
    {
        Step.Easy => new[]{0},
        Step.Plain => missed>0?new[]{0}:new[]{0,1},
        Step.Hard => missed>1?new[]{0}:missed>0?new[]{1}:new[]{1,2},
        _ => new[]{0}
    };

    /// 同一趟不重複異常；這一節的難度全出過才重洗，也不會連續兩次同一個。
    /// 「多一個同學」是跨節的：第 3 節以後才會來，每被抓到一次，下次就更大膽。
    int Pick(Step s)
    {
        if(level==1 && s is Step.Plain or Step.Hard && level==1 && guestSeen<3 && lastOdd!=Guest && tries[(int)s]==0 && dice.NextDouble()<.35) { lastOdd=Guest; return Guest; }
        var pool=new List<int>(); int[] allow=level==1?Ladder(s,tries[(int)s]):new[]{level};
        bool Fits(int i) => i!=Guest && (i!=Hot || hasTemp) && (s==Step.Dark?Array.IndexOf(darkPool,i)>=0:Array.IndexOf(allow,tier[i])>=0);
        for(int pass=0;pool.Count==0;pass++)
        {
            if(pass==1) used.RemoveWhere(Fits);
            for(int i=0;i<OddCount;i++) if(Fits(i) && !used.Contains(i) && i!=lastOdd) pool.Add(i);
        }
        int id=pool[Roll(pool.Count)]; used.Add(id); lastOdd=id; return id;
    }

    /// 出這一步的題目。
    internal Question Ask()
    {
        q=new Question{step=step}; found.Clear();
        switch(step)
        {
            case Step.Easy: case Step.Plain: case Step.Dark: case Step.Hard:
                if(plan[(int)step]) { q.odd=Pick(step); q.guestStage=Math.Min(2,guestSeen); }
                break;
            case Step.Roll: case Step.Eyes:
                q.kid=lastKid=Other(KidCount,lastKid);
                // 第一次點名不出要走到前面才看得到的眼睛；最後一節一定是眼睛。
                q.tell=step==Step.Eyes?Tells-1:lastTell=Other(Tells-1,lastTell);
                break;
            case Step.Hall:
                for(int f=0;f<Features;f++) q.look[f]=Roll(3);
                var order=new List<int>{-1,0,1,2}; Shuffle(order);
                for(int d=0;d<4;d++)
                {
                    q.wrong[d]=order[d]; if(order[d]<0) q.right=d;
                    for(int f=0;f<Features;f++) q.door[d,f]=order[d]==f?Other(3,q.look[f]):q.look[f];
                }
                break;
            case Step.Stair:
                var all=new List<int>(); for(int i=0;i<MirrorCount;i++) all.Add(i); Shuffle(all);
                q.diffs=all.GetRange(0,Diffs).ToArray();
                break;
            case Step.Profs:
                var bad=new List<int>{0,1,2,3,4}; Shuffle(bad); q.right=Roll(3);
                for(int i=0,k=0;i<3;i++) q.faults[i]=i==q.right?-1:bad[k++];
                break;
            case Step.Boxes:
                var names=new List<string>(fakeLabels); Shuffle(names); q.right=Roll(3);
                for(int i=0,k=0;i<3;i++) q.labels[i]=i==q.right?TrueLabel:names[k++];
                break;
        }
        return q;
    }

    void Stamp(int id) { if(!stamps.Contains(id)) stamps.Add(id); }

    /// 回答這一步。對了就往前，錯了照 BackOf 退；鏡子要兩樣都找到才算過。回傳這個答案對不對。
    internal bool Answer(int a)
    {
        if(step==Step.Won) return false;
        if(step==Step.Stair && found.Contains(a) && found.Count<q.diffs.Length) return true;
        if(!q.Good(a))
        {
            if(step==Step.Stair) return false; // 摸錯東西不算錯，只說一聲
            misses++; tries[(int)step]++;
            if(step==Step.Hall) return false; // 走廊開錯門只看到笑話，門不會重排
            var to=calm || tries[(int)step]>1?step:BackOf(step); // 同一節第二次答錯就在原地重考，不再退
            // 重考的那幾節重新決定有沒有異常，不能用上一次的結果推。
            for(int i=(int)to;i<=(int)step;i++) if(i is (int)Step.Easy or (int)Step.Plain or (int)Step.Dark or (int)Step.Hard) plan[i]=dice.NextDouble()<.6;
            step=to; Ask(); return false;
        }
        switch(step)
        {
            case Step.Roll: Stamp(StampTell+q.tell); break;
            case Step.Eyes: Stamp(StampTell+q.tell); break;
            case Step.Hall: for(int f=0;f<Features;f++) Stamp(StampDoor+f); break;
            case Step.Stair: found.Add(a); foreach(int d in found) Stamp(StampMirror+d); if(found.Count<q.diffs.Length) return true; break;
            case Step.Profs: foreach(int f in q.faults) if(f>=0) Stamp(StampFault+f); break;
            case Step.Boxes: Stamp(StampEight); if(misses==0) Stamp(StampPerfect); break;
            default: if(q.odd>=0) { Stamp(q.odd); if(q.odd==Guest) guestSeen++; } break;
        }
        step++; furthest=Math.Max(furthest,(int)step);
        if(step!=Step.Won) Ask(); else q=new Question{step=Step.Won};
        return true;
    }

    /// 自由模式直接從某一步開始。
    internal void From(Step s) { step=s; furthest=(int)s; Ask(); }
    /// 從存點重來：退到這一步的存點，換一題，不算答錯。
    internal void Again() { step=BackOf(step); Ask(); }

    // ---------------------------------------------------------------- 紫色字條：一趟只會撿到一次
    static readonly string[] slips={null,"別急著交卷嘛。再考一節就好。",null,"點名的時候，老師每次都只念到 7 號。","被你看出來了。我以為我學得很像。",null,"我只是想跟大家坐在同一間教室。","鐘一響，大家就回家了。那我呢？",null,null,null,null};
    /// 剛做完 s 這一步，有沒有還沒看過的字條；看過就不再出現。
    internal string Slip(Step s) { int i=(int)s; if(i>=slips.Length || slips[i]==null || told[i]) return null; told[i]=true; return slips[i]; }
    internal static int SlipCount { get { int n=0; foreach(var s in slips) if(s!=null) n++; return n; } }

    /// 這一步的規則，一行寫完。黑板、上方的牌子和提示都用這裡的字。
    internal static (string head,string rule) Rule(Step s) => s switch
    {
        Step.Learn => ("第 1 節　記住考場","這一節一定正常：看清楚，再到講台交卷"),
        Step.Hall => ("下課　走廊","只有一扇門和布告上的一模一樣"),
        Step.Roll => ("第 4 節　點名","有一位同學是冒充的，他身上會露出紫色"),
        Step.Dark => ("第 5 節　停電","等閃電亮起來，再看有沒有怪東西"),
        Step.Stair => ("下課　樓梯間","鏡子裡有兩樣東西和外面不一樣"),
        Step.Profs => ("第 7 節　誰是教授","紫霧冒充教授，指出真的那一位"),
        Step.Eyes => ("第 7 節　他躲起來了","他混進同學裡，眼睛在黑暗中會發亮"),
        Step.Boxes => ("第 7 節　交卷","三個箱子只有一個是真的，看清楚上面的字"),
        _ => ($"第 {PeriodOf(s)} 節","一切正常就交卷，有怪東西就翹課")
    };
}
}
