namespace MingChuan.Level16_Side
{
/// 夜市、公寓、屋頂與側門前的提示。平常只給一句線索，停太久或跌倒三次才把做法講明白。
internal static class SideHints
{
    internal static string For(FoldTrip t,int chapter,float stay,float fallen,out bool plain)
    {
        var b=t.body; float x=b.X; bool f=b.flat; plain=stay>26 || fallen>=3; int Step(string g) => t.world.now.step[t.world.Gear(g)];
        switch(chapter*10+t.mark)
        {
            case 10:
                if(x<7.4f) return f?"":"攤子的招牌也只有一張紙厚";
                if(!f) return x>11.5f?plain?"站在路的盡頭按 Tab，傘的影子就變成地面":"路斷了。布上那幾塊傘的影子，看起來像什麼？":"";
                return x>14?"影子只有攤平的時候踩得到。跳過去！":"";
            case 11:
                if(Step("lamp")==0) return "燈離布太近了？影子好小，跳不上牆。再踩一次踏板";
                if(Step("lamp")==2) return "影子太大，跳不上去。踩地上的星星踏板，把燈推遠一點";
                return f?"踩著影子往上，一階一階翻過圍牆":plain?"影子的高度剛剛好。走到影子左邊按 Tab，再往上跳":"影子剛好排成樓梯了";
            case 12: case 13: return x>82?"":f?"光照過來以前，先跳到有邊框的小島":x>63?plain?"等光掃過去、離開你前面的影子，再按 Tab":"撐開的時候，燈籠看不見你":plain?"紅眼燈籠只看得到攤平的東西。等光走遠再壓平":"大眼燈籠在找攤平的紙片。它看得到立起來的你嗎？";
            case 14:
                if(t.world.FoeUp(0)) return f?"紙人整個擋在路上。撐開看看他有多厚":plain?"撐開以後，從旁邊往巡邏紙人的正面撞過去":"巡邏的紙人正面很大，側面呢？";
                return x>105?"往前走，翻到下一頁":f?x>95?"摺摺的背又長又穩，慢慢走過去":"":plain?"站在路邊按 Tab，摺摺會把身體伸成一座橋":"那隻睡著的貓，就是海報上走失的摺摺";
            case 20:
                if(b.y<.5f) return f?"":"先跳上前面那座陽台"; if(b.y<2.5f) return f?"往右跳，上面那座陽台變近了":"按 Tab 從正面壓平，遠處的陽台就會靠過來";
                return f?b.aside?"從側面看，左邊就是下一座陽台":"這一面沒有路了。按 Tab 撐開，再按 Q 從側面壓平":plain?"按 Q，從側面把整棟公寓壓平":"正面走到底了。這一頁還可以從側面壓：按 Q";
            case 21: return f?b.aside?"往左跳，閣樓就在旁邊":"往右上跳":b.y>6?"再按一次 Q，換側面看看":"輪流從正面（Tab）和側面（Q）壓，陽台會一座一座接起來";
            case 22:
                if(Step("lock")==1) return "門開了，橋也彈出來了，往前走"; if(f) return b.aside?"這幾張畫片要從正面看":"還沒疊成鑰匙。撐開以後，再踩踏板換位置"; return plain?"左右各有一塊踏板會帶動兩張畫片。先對好圓環，再對鑰匙柄，最後對齒":"踩踏板讓畫片換位置，再按 Tab 看看疊起來像不像鑰匙";
            case 23:
                if(Step("stair")==1) return "天橋彈出來了，走過去翻到下一頁"; if(f) return b.aside?"還沒對上虛線裡的房子和太陽。撐開再踩一次":"這幾張畫片要從側面看，按 Q"; return plain?"第二塊踏板會讓太陽多走一步。對好虛線以後按 Q":"前面掛著屋頂和太陽。這次要從側面疊，按 Q 試試";
            case 30:
                if(x<4) return "";
                return x<9?"":f?"撐開的那一下，黃色彈頁會彈起來。站上去按 Tab":x>11.9f && x<14.7f?"站在彈頁上，壓平再撐開":plain?"站到黃色彈頁上，按 Tab 壓平，再按一次撐開，然後往前":"對面屋頂太高。地上的黃色彈頁是立體書的機關";
            case 31: return x<33?f?"立牌從側面看是一根柱子。撐開看看":plain?"直接往大明星立牌跑過去，把它推倒":"大明星立牌好高。背面寫著「其實很薄」…":"";
            case 32:
                if(f && x>63.4f && b.y>7) return "踩著彈頁撐開，彈上去以後在空中再壓平"; if(!f && x>63) return ""; return f?x>54?"衣服曬在很遠的地方，攤平以後就踩得到":"":x>49?plain?"在屋頂邊按 Tab，踩著衣服跳到水塔上":"曬在遠處的衣服，壓平以後會跑到哪裡？":"";
            case 33: return x<84?"前面的軌道有前有後。深呼吸，等一下要跑起來了":"";
            case 35: return "翻到最後一頁，側門就在那裡";
        }
        return "";
    }
    /// 側門前的三根霧釘：影子、彈頁、推倒，各用一種學過的翻法。
    internal static string Pins(FoldTrip t,float stay,out bool plain)
    {
        plain=stay>30; var b=t.body; bool f=b.flat; float x=b.X;
        if(!t.pulled[0] && x<194) return f?"踩著影子往上跳，就碰得到霧釘":plain?"走到最左邊按 Tab，踩著兩塊影子往上跳":"左邊的霧釘釘得好高，旁邊有兩塊影子";
        if(!t.pulled[1] && x<204) return f?"站在彈頁上撐開，它會把你彈上去":plain?"站到黃色彈頁上，壓平再撐開":"中間的霧釘下面有一張彈頁";
        if(!t.pulled[2]) return t.world.now.step[t.world.Gear("bouncer")]==0?f?"立牌壓平以後是一根柱子。先撐開":plain?"往右邊「不准縫門」的立牌直直撞過去":"右邊那塊大立牌後面藏著一根霧釘":"霧釘露出來了，走過去拔掉它";
        return !t.pulled[0]?"左邊還有一根霧釘":"中間還有一根霧釘";
    }
}
}
