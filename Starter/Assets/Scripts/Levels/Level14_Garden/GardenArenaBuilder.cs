namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame
{
    // All sprite anchors are bottom centre. Ink zero is transparent.
    static readonly int[] FurInk = {
        0,0x391F30,0x88412C,0xC57039,0xEFAC55,0xFFDD98,0xF58468,
        0xFFF8D7,0xB52643,0xFD4343
    };
    static readonly string[] Front = {
        "..1111....1111..",
        ".14433111133441.",
        ".14623444432641.",
        ".12344444444321.",
        "..1343333333321.",
        ".143333333333321",
        ".133113333113321",
        ".133715555173321",
        ".136655115566321",
        "..1235555553321.",
        "...12233333221.."
    };
    static readonly string[] Back = {
        "..1111....1111..",
        ".14433111133441.",
        ".14323444432341.",
        ".12344444444321.",
        "..1344333333321.",
        ".143333333333321",
        ".133333333333321",
        ".133333333333221",
        ".123333333332221",
        "..1223333332221.",
        "...12222222221.."
    };
    static readonly string[] Profile = {
        "..1111....1111..",
        ".14433111133441.",
        ".14623444432221.",
        ".12344444444321.",
        "..1343333333321.",
        "..1433333333331.",
        "..1333333311331.",
        "..13333333715511",
        "..12333366555511",
        "...123333355551.",
        "....1222333321.."
    };
    static readonly string[] Scarf = {
        "..1189999999981.",
        ".1999188888811..",
        ".18113435555321.",
        ".11.12335555321.",
        ".....122333221.."
    };

    void Bear(int x,int y,int facing,int frame)
    {
        bool side=facing==1 || facing==2;
        bool flip=facing==1 || (!side && frame==2);
        var head=side?Profile:facing==3?Back:Front;
        int left=x-8, top=y-18;
        void Stamp(string line,int row)
        {
            for(int i=0;i<line.Length;i++)
            {
                if(line[i]!='.') Dot(left+(flip?15-i:i),top+row,FurInk[line[i]-'0']);
            }
        }
        RectPx(x-5,y-1,11,1,0x544040);
        for(int i=0;i<head.Length;i++) Stamp(head[i],i);
        for(int i=0;i<Scarf.Length;i++) Stamp(Scarf[i],10+i);
        if(facing==3)
        {
            RectPx(x-1,y-6,4,3,0x88412C);
            RectPx(x,y-5,2,2,0xEFAC55);
        }
        if(side)
        {
            Stamp("....1231333231..",13);
            Stamp(".....12123221...",14);
        }
        Stamp(".....12222221...",15);
        if(frame==0)
        {
            Stamp("....1332112331..",16);
            Stamp("....1111..1111..",17);
        }
        else
        {
            bool stride=side && frame==2;
            Stamp(stride?"......1213331...":"...13331..1221..",16);
            Stamp(stride?"........11111...":"...11111..1111..",17);
        }
    }

    static readonly int[] BloomShade={0xAC225E,0x304BAB,0xC34021,0x0B7658};
    static readonly int[] BloomMid={0xFF669E,0x56B4FF,0xFF8638,0x31E5A2};
    static readonly int[] BloomTip={0xFFD9E5,0xB8F5FF,0xFFF198,0xD1FFAB};
    static readonly string[] Petals={
        "....kk.kk....",
        "...kttkttk...",
        "...ktmmmmtk..",
        ".kkkmmmmmkkk.",
        "kttmmkkkmmtmk",
        "ktmmkwyykmmmk",
        ".kmmkyygkmmk.",
        "ktmmkgggkmmmk",
        "ktmmmkkkmmmmk",
        ".kkkmmmmmkkk.",
        "...ktmmmmtk..",
        "...kmmkmmk...",
        "....kk.kk...."
    };

    void Flower(int x,int y,int index)
    {
        for(int j=0;j<Petals.Length;j++)
        for(int i=0;i<Petals[j].Length;i++)
        {
            int c=Petals[j][i] switch {
                'k'=>BloomShade[index], 'm'=>BloomMid[index], 't'=>BloomTip[index],
                'w'=>0xFFFFFF, 'y'=>0xFFEF65, 'g'=>0xEC9A22, _=>0
            };
            if(c!=0) Dot(x-6+i,y-13+j,c);
        }
    }

    void Pavilion(int x,int y)
    {
        const int dark=0x33253B, red=0xA82B3B, vermilion=0xED5140, gold=0xFFBD50;
        void B(int dx,int dy,int w,int h,int c)=>RectPx(x+dx,y-28+dy,w,h,c);
        B(-17,23,34,4,dark);
        B(-16,24,32,2,0xAD6060);
        B(-16,23,32,1,0xFF9863);
        B(-7,24,14,4,dark);
        B(-6,24,12,1,0xFFD095);
        B(-6,26,12,1,0xFF9568);
        B(-15,12,30,4,dark);
        B(-14,13,28,2,red);
        B(-7,12,14,4,0x49334D);
        B(-6,13,12,1,gold);
        for(int half=0;half<2;half++)
        {
            void Pair(int offset,int row,int w,int h,int color)=>
                B(half==0?offset:-offset-w,row,w,h,color);
            Pair(10,14,4,10,dark);
            Pair(11,15,2,8,red);
            Pair(11,16,1,6,vermilion);
            Pair(10,16,4,1,gold);
            Pair(10,22,4,1,gold);
            Pair(6,19,5,4,dark);
            Pair(6,19,5,1,vermilion);
            Pair(7,20,1,3,red);
            Pair(9,20,1,3,red);
            Pair(16,11,1,9,red);
            Pair(14,14,5,4,dark);
            Pair(15,13,3,6,red);
            Pair(15,14,3,3,vermilion);
            Pair(16,14,1,3,gold);
            Pair(15,17,3,1,gold);
            for(int i=0;i<21;i++)
            {
                int edge=i<16?12:12-(i-15)*(i-15)/5;
                int peak=i<10?2+i*2/3:i<16?8:edge-2;
                Pair(i,peak,1,edge-peak+2,dark);
                Pair(i,peak+1,1,edge-peak,i%4==1?0x478999:0x244F70);
                Pair(i,peak,1,1,i%3==0?0xFFDE7C:gold);
                Pair(i,edge,1,1,0x60B9B6);
                Pair(i,edge+1,1,1,dark);
            }
        }
        B(-2,1,4,2,dark);
        B(-1,0,2,4,gold);
        B(-1,1,1,1,0xFFFFBD);
    }

    void Altar(int x,int y,bool ready)
    {
        int rim=ready?0xFFCD39:0xA8887C;
        for(int j=0;j<15;j++)
        {
            int k=System.Math.Abs(j-7);
            int w=12-(k*k/7);
            RectPx(x-w,y-18+j,w*2,4,0x47334C);
            RectPx(x-w+1,y-17+j,w*2-2,2,0x87505A);
            RectPx(x-w+1,y-18+j,w*2-2,1,rim);
            if(k<6) RectPx(x-w+3,y-18+j,w*2-6,1,ready?0xFFF0A8:0x59425B);
        }
        for(int i=0;i<4;i++)
        {
            int px=x+(i==1?5:i==3?-5:0),py=y-11+(i==0?-4:i==2?4:0);
            RectPx(px-2,py-1,4,2,BloomMid[i]);
            RectPx(px-1,py-2,2,4,BloomMid[i]);
            Dot(px-1,py-1,BloomTip[i]);
        }
        RectPx(x-1,y-12,2,2,0xFFED85);
    }
}
}
