namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame
{
    // The five leaf tones run from outline to sunlit tips. Keep the same
    // silhouette between seasons so obstacles remain easy to recognize.
    static readonly int[,] GroveColors = {
        // leaves                                   lawn                          lake
        {0x763f67,0xae5172,0xe67a96,0xffacc1,0xffe5d6, 0x69a753,0x97cb63,0xbbe679, 0x247d9c,0x42b6c5,0x91e0d5},
        {0x174757,0x19645c,0x289063,0x65bf51,0xc0e773, 0x459954,0x79bb51,0xa8db62, 0x1a668d,0x219fc1,0x72decf},
        {0x783946,0xa24637,0xde6234,0xff9b39,0xffda69, 0xbc803d,0xe4af4c,0xf6cc70, 0x3c6a94,0x579eb5,0xa4dbd2},
        {0x354978,0x466a91,0x7fa6ce,0xc2e5fc,0xfffafa, 0x9ebddc,0xd6e9f6,0xfffcff, 0x578bc1,0x89caec,0xd1fbff}
    };

    static readonly string[] TreeCrown = {
        "     00000      ",
        "   0034343000   ",
        "  034443333430  ",
        " 0343343233330  ",
        " 04333333232230 ",
        "042322322233330 ",
        "033323222323230 ",
        "032223323322220 ",
        "022332222221220 ",
        " 0122221212210  ",
        "  011121211100  ",
        "   000111000    ",
        "     50005      ",
        "    0567650     ",
        "   056665650    ",
        "    5555555     "
    };

    static bool IsWaterTile(char tile)=>tile is '~' or 'V' or 'L' or '=';

    void DrawTerrain()
    {
        int Tone(int index)=>GroveColors[season,index];
        // Position-seeded scatter stays still when players turn the dial.
        var rng=new System.Random(1403);
        for(int row=0;row<13;row++)
        for(int col=0;col<21;col++)
        {
            int x=col*16,y=row*16;
            char tile=Cell(col,row);
            int rough=rng.Next(100);
            if(IsWaterTile(tile))
            {
                RectPx(x,y,16,16,Tone(9));
                for(int i=0;i<2;i++)
                {
                    int a=x+1+(rough+5*i)%8,b=y+2+i*7+rough%4;
                    if(season==3)
                    {
                        // Parallel facets across the frozen surface.
                        for(int n=0;n<5;n++) RectPx(a+n,b-n/2,i+1,1,Tone(10));
                        if(rough%4==0) RectPx(a+3,b-1,2,1,0xffffff);
                    }
                    else
                    {
                        RectPx(a,b+1,4,1,Tone(8));
                        RectPx(a+2,b,4,1,Tone(10));
                        Dot(a+6,b-1,Tone(10));
                    }
                }
                bool north=!IsWaterTile(Cell(col,row-1)), south=!IsWaterTile(Cell(col,row+1));
                bool west=!IsWaterTile(Cell(col-1,row)), east=!IsWaterTile(Cell(col+1,row));
                // Cutaway earthen banks on the far edge, low foam on the near.
                for(int n=0;n<16;n++)
                {
                    int a=x+n,b=y+n,d=(n+rough)%7<3 ? 1:0;
                    if(north)
                    {
                        RectPx(a,y,1,4+d,Tone(8));
                        RectPx(a,y,1,2+d,season==3?0x6490ae:0x875644);
                        RectPx(a,y,1,1+d,Tone(5));
                        if(d!=0) Dot(a,y+5,Tone(10));
                    }
                    if(south)
                    {
                        RectPx(a,y+14,1,2,Tone(10));
                        Dot(a,y+15,Tone(5));
                    }
                    if(west) RectPx(x,b,2+d,1,Tone(8));
                    if(east) RectPx(x+14,b,2,1,Tone(10));
                }
                if(tile=='=') DrawFootbridge(x,y,IsWaterTile(Cell(col,row-1)) && Cell(col,row-1)!='=' &&
                    Cell(col,row+1)!='=');
                continue;
            }

            RectPx(x,y,16,16,Tone(6));
            for(int i=0;i<4;i++)
            {
                int a=x+(rough+i*7)%13,b=y+1+(rough+i*3)%14;
                int c=i%2==0?Tone(7):Tone(5);
                Dot(a,b-1,c);
                Dot(a+1,b,c);
                Dot(a+2,b-1,c);
            }
            if(tile==':')
            {
                // Join path centres with a continuous, irregular stone border.
                bool top=Cell(col,row-1)==':',bottom=Cell(col,row+1)==':';
                bool left=Cell(col-1,row)==':',right=Cell(col+1,row)==':';
                for(int n=0;n<16;n++)
                {
                    int fringe=(n+rough)%6<2?1:0;
                    if((n<2+fringe&&!top)||(n>13-fringe&&!bottom)) continue;
                    int a=left?0:2+fringe,b=right?16:14-fringe;
                    RectPx(x+a,y+n,b-a,1,season==3?0xb5aeba:0xeec487);
                    if(!left) Dot(x+a,y+n,0xc39368);
                    if(!right) Dot(x+b-1,y+n,0xffe2ab);
                }
                RectPx(x+4+rough%5,y+5,3,1,0xffe4b8);
                RectPx(x+6+rough%4,y+10,2,1,0xc38a60);
            }
            else if(tile=='.' && rough%5==0)
            {
                int a=x+3+rough%10,b=y+5+rough%7;
                RectPx(a,b,1,4,Tone(5));
                RectPx(a+1,b+2,2,1,Tone(5));
                RectPx(a-1,b,3,1,0xfff6c8);
                RectPx(a,b-1,1,3,0xfff6c8);
                Dot(a,b,0xff8147);
            }
            else if(tile=='#')
            {
                RectPx(x,y,16,16,Tone(5));
                RectPx(x+2,y+10,13,4,0x375960);
                RectPx(x+4,y+14,9,2,0x375960);
                for(int j=0;j<16;j++)
                for(int i=0;i<16;i++)
                {
                    int v=TreeCrown[j][i]-'0';
                    if(v<0) continue;
                    int c=v switch {5=>0x543c46,6=>0x90533c,7=>0xeaa060,_=>Tone(v)};
                    if(rough%3==0 && v==3 && j<6) c=Tone(4);
                    Dot(x+(rough%2==0?i:15-i),y+j,c);
                }
            }
        }
    }

    void DrawFootbridge(int x,int y,bool horizontal)
    {
        for(int n=0;n<16;n++)
        for(int w=1;w<15;w++)
        {
            int c=w==1||w==14?0x683f43:w==2||w==13?0xffcf77:
                (n%4) switch {0=>0x875345,1=>0xffcd86,_=>0xd88a54};
            if((w==4||w==11)&&n%4==2) c=0x8a5741;
            Dot(x+(horizontal?n:w),y+(horizontal?w:n),c);
        }
    }
}
}
