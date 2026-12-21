namespace MingChuan.Level10_Society
{
internal enum Who { None, Judge, Eagle, Ali, Goose, Fox, Bear, Fog }

/// 一句台詞：誰說、什麼表情、說什麼。
internal readonly struct Say
{
    internal readonly Who who; internal readonly int face; internal readonly string text;
    internal Say(Who who,int face,string text) { this.who=who; this.face=face; this.text=text; }
}

internal sealed class Statement
{
    internal string text;
    internal Say[] press;
    internal Statement(string text,params Say[] press) { this.text=text; this.press=press; }
}

/// 一段證詞與它唯一的破綻。
internal sealed class Testimony
{
    internal string title;
    internal Who witness;
    internal Statement[] lines;
    internal int[] weak;          // 有矛盾的句子（可接受其中任一句）
    internal int proof;           // 要出示的證物
    internal string hintWhere, hintWhat, hintStrong;
    internal Say[] gotcha;
}

internal sealed class Evidence
{
    internal string name, part, about, clue, icon, found;
}

/// 《失蹤的社科公正天平》：三件證物、三段證詞與台詞。推理只靠畫面上看得到的證物與證詞。
internal static class CourtCase
{
    internal static readonly Evidence[] items={
        new(){ name="半杯珍奶", part="Tea", icon="LibIconTea", about="在四樓天平台座旁找到的半杯珍珠奶茶。杯身印著 U 二餐的標誌。",
            clue="杯底貼紙：「U 二餐 10:15 取餐　取餐名：狐小紅」", found="杯底有一張取餐貼紙！「10:15 取餐，取餐名：狐小紅」……" },
        new(){ name="門禁卡", part="Card", icon="LibIconCard", about="在三樓往四樓的樓梯間撿到的 BB 大樓門禁卡。名字被紫霧糊掉了。",
            clue="背面缺了一角，印著一枚洋紅色的狐狸掌印。", found="背面缺了一角……還印著一枚洋紅色的掌印！是狐狸的掌印。" },
        new(){ name="撕下的紙條", part="Note", icon="LibIconNote", about="在一樓電梯門口撿到、被撕下來的紙。正面是讀書會傳單。",
            clue="背面手寫：「電梯維修中！今天 9:00～12:00 請改走樓梯」", found="背面有手寫字：「電梯維修中，今天 9:00～12:00 請改走樓梯」！" },
    };

    internal static readonly Say[] opening={
        new(Who.Judge,0,"肅靜！現在開庭，審理「社科公正天平失蹤案」。"),
        new(Who.Eagle,0,"今早 10:30，四樓模擬法庭的公正天平不翼而飛。"),
        new(Who.Eagle,0,"而被告阿里，就睡在空蕩蕩的台座旁邊。罪證確鑿！"),
        new(Who.Ali,1,"我、我只是在沙發上睡著了啦……"),
        new(Who.Bear,0,"（別慌。證物一定藏著線索，每一面都要轉過來看看！）"),
        new(Who.Judge,0,"辯方律師，開庭前請先檢查這三件證物。"),
    };

    internal static readonly Say[] summonGoose={
        new(Who.Judge,0,"辯方準備好了吧？檢方，請傳喚證人。"),
        new(Who.Eagle,0,"傳喚第一位證人：今天早上一直在四樓的熱心鵝學長！"),
        new(Who.Goose,0,"嘎！我就是社科系最熱心的鵝學長！什麼都可以問我！"),
        new(Who.Judge,0,"那麼，請證人陳述當天早上看到的事。"),
    };

    internal static readonly Testimony goose=new(){
        title="證詞：案發當天早上", witness=Who.Goose, weak=new[]{2}, proof=2,
        lines=new[]{
            new Statement("我是社科系四年級，人稱「熱心鵝學長」！",
                new Say(Who.Goose,0,"每天第一個到系上的就是我！今天 9 點就到了！")),
            new Statement("早上 10 點，我在四樓的模擬法庭幫忙布置。",
                new Say(Who.Goose,0,"布置到一半肚子餓，就下樓去買早餐。")),
            new Statement("10:10 我搭電梯回到四樓，天平還好好的在台座上！",
                new Say(Who.Goose,0,"電梯又快又涼，誰要爬樓梯？我每天都搭！")),
            new Statement("10:30 我再經過，天平不見了，只剩阿里睡在旁邊！",
                new Say(Who.Goose,1,"他睡到口水都流出來了，一定是偷完累了！"), new Say(Who.Ali,1,"我、我才沒有流口水！")),
        },
        hintWhere="律師……他說他是怎麼回到四樓的？那句好像怪怪的。",
        hintWhat="就是這句！可是……有哪件證物跟「電梯」有關？",
        hintStrong="紙條！紙條背面寫了電梯的事！",
        gotcha=new[]{
            new Say(Who.Bear,0,"請看這張紙條！背面寫著「電梯維修中，今天 9:00～12:00 請改走樓梯」！"),
            new Say(Who.Bear,0,"10:10 電梯在維修。證人，你是怎麼「搭電梯」回到四樓的？"),
            new Say(Who.Goose,2,"嘎、嘎啊啊——！？電、電梯在維修？！"),
            new Say(Who.Eagle,1,"什、什麼……！"),
            new Say(Who.Judge,1,"證人，請解釋清楚！"),
            new Say(Who.Goose,3,"好、好啦……我是爬樓梯上去的。爬到三樓就腿軟，太丟臉了才說搭電梯……"),
            new Say(Who.Goose,1,"啊！可是我想起來了！在三樓樓梯間，有人撞了我一下！"),
            new Say(Who.Goose,1,"她的手上沾滿洋紅色的顏料，抱著畫筒往四樓衝上去！"),
            new Say(Who.Judge,1,"洋紅色的顏料……？"),
            new Say(Who.Eagle,2,"……哼。檢方剛好找到一位今早在附近的設計系學生。傳喚證人！"),
        }};

    internal static readonly Say[] summonFox={
        new(Who.Fox,0,"大家好～我是設計系的狐小紅。好多人看著我，好害羞喔～"),
        new(Who.Bear,0,"（她的手上……沾著洋紅色的顏料。）"),
        new(Who.Judge,0,"請證人陳述今早的行蹤。"),
    };

    internal static readonly Testimony alibi=new(){
        title="證詞：我的不在場證明", witness=Who.Fox, weak=new[]{1,2}, proof=0,
        lines=new[]{
            new Statement("我一早就在趕設計系的海報作業～",
                new Say(Who.Fox,0,"你看，手上都是顏料，忙到沒空洗呢～")),
            new Statement("10 點到 10 點半，我都在山腳的二餐排隊。",
                new Say(Who.Fox,0,"排了好久才買到珍奶，累死人家了～")),
            new Statement("所以我根本沒上過四樓，天平跟我一點關係也沒有！",
                new Say(Who.Fox,1,"鵝學長看到的一定不是我啦，洋紅色顏料到處都有嘛。")),
        },
        hintWhere="她說一直待在二餐、沒上過四樓……真的嗎？",
        hintWhat="就是這句！有哪件證物寫著時間和名字？",
        hintStrong="珍奶！把珍奶翻過來，杯底的貼紙！",
        gotcha=new[]{
            new Say(Who.Bear,0,"請看這杯珍奶！它就放在四樓天平台座的旁邊。"),
            new Say(Who.Bear,0,"杯底的取餐貼紙寫著：「10:15 取餐，取餐名：狐小紅」！"),
            new Say(Who.Bear,0,"10:15 才在二餐買的珍奶，怎麼會在 10:30 前出現在四樓？除非是你自己帶上去的！"),
            new Say(Who.Fox,2,"呀啊！我、我的珍奶！"),
            new Say(Who.Fox,1,"那、那是……被風吹上四樓的啦！"),
            new Say(Who.Judge,1,"被、被風吹上四樓……？"),
            new Say(Who.Eagle,2,"……檢方頭好痛。"),
            new Say(Who.Fox,1,"好啦！我是上去過四樓！但我只是去看風景而已～"),
            new Say(Who.Judge,0,"證人，請重新陳述。"),
        }};

    internal static readonly Testimony card=new(){
        title="證詞：我只是去看風景", witness=Who.Fox, weak=new[]{1,2}, proof=1,
        lines=new[]{
            new Statement("我只是去四樓陽台看看風景，找畫海報的靈感～",
                new Say(Who.Fox,0,"四樓的風景好美喔，紫紫的……啊不是，藍藍的！")),
            new Statement("而且模擬法庭要刷門禁卡才進得去。",
                new Say(Who.Fox,0,"沒有卡，連門都打不開呢～")),
            new Statement("門禁卡？我碰都沒碰過！所以我不可能拿走天平！",
                new Say(Who.Fox,1,"人家連門禁卡長什麼樣子都不知道～")),
        },
        hintWhere="她說碰都沒碰過門禁卡……門禁卡背面有什麼？",
        hintWhat="就是這句！有哪件證物沾著洋紅色的顏料？",
        hintStrong="門禁卡！背面的洋紅色掌印！",
        gotcha=new[]{
            new Say(Who.Bear,0,"請看這張門禁卡！它掉在三樓往四樓的樓梯間。"),
            new Say(Who.Bear,0,"卡片缺了一角，背面還有一枚洋紅色的狐狸掌印，和你手上的顏料一模一樣！"),
            new Say(Who.Bear,0,"碰都沒碰過的卡，怎麼會印著你的掌印？"),
            new Say(Who.Fox,2,"不……不可能……人家的完美計畫……！"),
            new Say(Who.Fox,3,"呀啊啊啊啊啊——！！"),
        }};

    internal static readonly Testimony[] rounds={goose,alibi,card};

    internal static readonly Say[] finale={
        new(Who.Fog,0,"嘻嘻嘻！天平要染成紫色，誰都別想公平！"),
        new(Who.Judge,2,"原來是紫霧在搗蛋！辯方律師，這一槌交給你！"),
    };

    internal static readonly Say[] verdict={
        new(Who.Fox,4,"咦……我怎麼在這裡？好像做了一場紫色的夢……"),
        new(Who.Judge,0,"本庭宣判——被告阿里，無罪！"),
    };

    internal static readonly Say[] scold={
        new(Who.Eagle,0,"哼，這件證物和那句證詞有什麼矛盾？"),
        new(Who.Judge,2,"辯方，本庭的耐心是有限的！"),
    };

    internal static readonly Say[] guilty={
        new(Who.Judge,2,"辯方的主張毫無根據。本庭宣判——"),
        new(Who.Ali,3,"嗚嗚……我要被關進紫霧裡了……"),
    };
}
}
