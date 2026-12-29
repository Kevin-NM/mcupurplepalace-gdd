namespace MingChuan.Level01_Info
{
/// 一頁稿紙。needs 是這一題非用到不可的規則，驗證工具會證明少了它就無解。
internal sealed class WordPuzzle
{
    internal string title, lesson; internal string[] rows, hints, needs; internal int best;
    internal WordRules Open() => WordRules.Parse(rows);
}

/// 六頁題目。字是字塊，加 ! 的釘在紙上；b 小熊、f 紫霧、d 門、x 箱子、# 機櫃、. 空格。
/// 改動任何一格都要重跑 local_test/WordProof（步數、必要規則、和遊戲同一份程式）。
internal static class WordPuzzles
{
    /// 進關前的練習頁。
    internal static readonly WordPuzzle Try=new(){ title="練習", lesson="", best=11, needs=new[]{"門是贏"},
        hints=new[]{"「贏」要接在「門 是」的右邊","先往右推三格，再從上面往下推一格"},
        rows=new[]{
            "熊! 是! 我! .  .  .  .",
            ".   .   .   .  .  .  d",
            ".   b   贏  .  .  .  .",
            ".   .   .   門! 是! .  .",
            ".   .   .   .  .  .  ."}};
    internal static readonly WordPuzzle[] All={
        new(){ title="擋路的霧", lesson="句子散了，規則就沒了", best=8, needs=new[]{"霧是停"},
            hints=new[]{"霧會擋路，是因為有一句話這樣寫","把「霧 是 停」推散一個字"},
            rows=new[]{
                "熊! 是! 我! # # 門! 是! 贏!",
                ".   .   .   . f .   .   .",
                "b   霧  是  停 f .   d   .",
                ".   .   .   . f .   .   ."}},
        new(){ title="少了一個字", lesson="把句子補完整，規則就成立", best=18, needs=new[]{"門是贏"},
            hints=new[]{"門現在什麼都不是，看看那句還沒寫完的話","把「贏」推到「門 是」的右邊"},
            rows=new[]{
                "熊! 是! 我! . .  .  . .",
                ".   .   .   . .  #  . .",
                ".   .   .   . .  .  . .",
                "#   贏  .   . .  .  d .",
                ".   b   .   . 門! 是! . ."}},
        new(){ title="換個終點", lesson="終點不一定是門", best=25, needs=new[]{"霧是贏"},
            hints=new[]{"門被機櫃圍死了，誰還可以是「贏」？","把「停」推開，換「贏」接在「霧 是」後面"},
            rows=new[]{
                "熊! 是! 我! .  .  #  d #",
                ".   .   .   .  .  #  # #",
                "門! 是! 贏  .  .  .  f .",
                ".   .   .   .  .  .  . .",
                ".   .   .   霧! 是! 停 f .",
                ".   .   .   .  b  .  . f"}},
        new(){ title="拆不掉的規則", lesson="拆不掉，就再加一條", best=27, needs=new[]{"霧是推"},
            hints=new[]{"「霧 是 停」釘死了。同一個東西可以有兩條規則","用「霧」換掉「箱」，讓霧也能推"},
            rows=new[]{
                "熊! 是! 我! #  霧! 是! 停! #",
                ".   .   .   .  霧  f  .  門!",
                ".   .   .   .  .   f  .  是!",
                ".   箱  是  推 x   f  d  贏!",
                ".   .   .   #  b   f  .  .",
                ".   .   .   .  x   f  .  ."}},
        new(){ title="只有一個「是」", lesson="橫的直的，可以共用一個字", best=33, needs=new[]{"門是贏","cross"},
            hints=new[]{"整張稿紙只有一個「是」，它可以同時屬於兩句話","「門」放在「是」的上面，「贏」放在下面"},
            rows=new[]{
                ". .  .  . . .  .  .",
                ". b  .  # . .  d  .",
                ". .  .  . . .  .  .",
                ". .  贏 # . .  .  .",
                ". .  門 . . 熊 是 我",
                ". .  .  . . .  .  #"}},
        new(){ title="我是誰", lesson="換掉主詞，「我」就換人當", best=31, needs=new[]{"箱是我","門是贏"},
            hints=new[]{"小熊出不去，可是箱子在外面","從下面把「箱」往上推，擠掉「熊」"},
            rows=new[]{
                ".  .   .   f 門! 是! .  x",
                "熊 是! 我! f .   .   .  x",
                ".  .   .   f .   .   .  .",
                ".  箱  .   f .   .   .  .",
                ".  b   .   f .   .   贏 .",
                "霧! 是! 停! f .   .   #  d"}},
    };
}
}
