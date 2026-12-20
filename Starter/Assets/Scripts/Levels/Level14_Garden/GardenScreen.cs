using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame
{
    const int Width=432, Height=243, Ink=0x19263C, Gold=0xFFD77A;
    readonly Color32[] framePixels=new Color32[Width*Height], background=new Color32[Width*Height];
    Texture2D screen;
    string lastHint;
    static Color32 RGB(int c)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    void Dot(int x,int y,int c)
    {
        y+=17;
        if((uint)x<Width && (uint)y<Height) framePixels[(Height-1-y)*Width+x]=RGB(c);
    }
    void RectPx(int x,int y,int w,int h,int c)
    {
        for(int j=0;j<h;j++) for(int i=0;i<w;i++) Dot(x+i,y+j,c);
    }
    void Disc(int x,int y,int radius,int color)
    {
        for(int j=-radius;j<=radius;j++)
        {
            int dx=(int)Mathf.Sqrt(radius*radius-j*j);
            RectPx(x-dx,y+j,2*dx+1,1,color);
        }
    }

    void BuildScreen()
    {
        var canvas=new GameObject("明園",typeof(RectTransform)).AddComponent<Canvas>();
        canvas.transform.SetParent(transform,false);
        canvas.gameObject.layer=5;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=eye;
        canvas.planeDistance=1;
        var scaler=canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(Width*3,Height*3);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        screen=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
        screen.filterMode=FilterMode.Point;
        screen.wrapMode=TextureWrapMode.Clamp;
        var image=new GameObject("Garden",typeof(RectTransform)).AddComponent<RawImage>();
        image.gameObject.layer=5;
        image.transform.SetParent(canvas.transform,false);
        image.rectTransform.sizeDelta=scaler.referenceResolution;
        image.texture=screen;
        if(!font)
        {
            font=TMP_FontAsset.CreateFontAsset("Microsoft JhengHei","Regular",60);
            ownsFont=true;
        }
        TMP_Text Label(int x,int y,int w,int h,int size,string text,int color=0xFFF4D8)
        {
            var t=new GameObject("標籤",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.gameObject.layer=5;
            t.transform.SetParent(image.transform,false);
            t.rectTransform.sizeDelta=new(w*3,h*3);
            t.rectTransform.anchoredPosition=new((x-Width*.5f)*3,(Height*.5f-y-17)*3);
            t.alignment=TextAlignmentOptions.Center;
            if(font) t.font=font;
            t.fontSize=size;
            t.text=text;
            t.color=RGB(color);
            return t;
        }
        Label(55,-9,106,16,25,"明園  /  四季轉盤",Gold);
        hint=Label(266,-9,316,16,24,"");
        Label(168,217,336,16,21,"WASD 行走     空白鍵 換季     1－4 選季     R 回岸     Esc 返校");
        seasonText=Label(384,47,22,22,30,"");
        for(int i=0;i<4;i++)
        {
            int x=384+(i==1?27:i==3?-27:0);
            int y=47+(i==0?-27:i==2?27:0);
            Label(x,y,22,18,22,Seasons[i],Ink);
        }
        Label(384,96,92,15,20,"空白鍵 轉動",Gold);
        progress=Label(384,122,92,16,23,"");
        Label(384,188,90,30,18,"春藤　夏荷\n秋葉　冬冰");
    }

    void DrawBase()
    {
        Array.Fill(framePixels,RGB(Ink));
        DrawTerrain();
        RectPx(336,0,96,208,0x253B50);
        RectPx(336,0,1,208,Gold);
        RectPx(344,108,80,1,0x62828C);
        Disc(384,47,37,Gold);
        Disc(384,47,36,Ink);
        Disc(384,47,34,0x395469);
        Disc(384,47,22,Ink);
        for(int i=0;i<4;i++)
        {
            int x=384+(i==1?27:i==3?-27:0);
            int y=47+(i==0?-27:i==2?27:0);
            Disc(x,y,11,Ink);
            Disc(x,y,9,Accent[i]);
        }
        for(int row=0;row<13;row++)
            for(int col=0;col<21;col++)
            {
                int x=16*col,y=16*row;
                char c=Cell(col,row);
                if(c=='V')
                {
                    // A frozen river does not make the thorn bank passable.
                    if(season==0)
                    {
                        RectPx(x+1,y,14,16,0x215441);
                        for(int j=0;j<4;j++)
                        {
                            RectPx(x+2,y+j*4,12,3,0xACBC51);
                            RectPx(x+3,y+j*4,10,1,0xF1F68F);
                            int u=x+(j%2==0?0:11);
                            RectPx(u,y+j*4,5,3,0x64BF55);
                            RectPx(u+1,y+j*4,2,2,0xFFB8DB);
                        }
                    }
                    else for(int j=0;j<4;j++)
                    {
                        RectPx(x,y+j*4,16,2,0x654051);
                        RectPx(x+(j*5)%14,y+j*4-1,2,3,0xCF9770);
                    }
                }
                if(c=='L')
                {
                    if(season==1)
                    {
                        Disc(x+8,y+9,8,0x176854);
                        Disc(x+8,y+7,7,0x65C751);
                        RectPx(x+4,y+4,7,2,0xCBF586);
                        RectPx(x+7,y+7,2,7,0x248959);
                        RectPx(x+10,y+4,4,4,0xff87b6);
                    }
                    else
                    {
                        RectPx(x,y,16,16,0x236193);
                        for(int j=0;j<4;j++) RectPx(x+(j%2)*6,y+j*4,8,1,0x61BADA);
                    }
                }
            }
        Pavilion(168,45);
        Array.Copy(framePixels,background,background.Length);
        seasonText.text=Seasons[season];
        seasonText.color=RGB(Accent[season]);
    }

    void DrawFrame(bool walking)
    {
        Array.Copy(background,framePixels,framePixels.Length);
        float t=Time.time;
        float angle=(season-Mathf.Clamp01(1-(t-changed)*5))*Mathf.PI*.5f;
        Disc(384+Mathf.RoundToInt(15*Mathf.Sin(angle)),47-Mathf.RoundToInt(15*Mathf.Cos(angle)),3,Gold);
        for(int i=0;i<4;i++)
        {
            int x=354+i*20;
            Disc(x,149,9,Ink);
            if(found[i]) Flower(x,156,i);
            else Disc(x,149,3,0x51667B);
        }
        Altar(200,190,count==4);
        // Golden plate and matching latch.
        Disc(56,168,8,Ink);
        Disc(56,168,6,opened?0x72E6A7:Gold);
        if(!opened && season!=2)
            for(int i=0;i<19;i++)
            {
                int x=47+i*5%16,y=160+i*7%15;
                RectPx(x,y,5,4,0x893934);
                RectPx(x,y,4,3,i%2==0?0xDB582A:0xFF982C);
                Dot(x+1,y,0xFFE161);
            }
        RectPx(270,59,4,21,0x9F3646);
        RectPx(283,59,4,21,0x9F3646);
        RectPx(267,58,23,4,0x382846);
        RectPx(268,61,21,1,Gold);
        if(!opened)
        {
            RectPx(273,64,11,14,0x743553);
            RectPx(275,68,7,5,Gold);
            Dot(278,70,Ink);
        }
        for(int row=0;row<13;row++) for(int col=0;col<21;col++)
        {
            int i=Flowers.IndexOf(Cell(col,row));
            if(i>=0 && !found[i]) Flower(col*16+8,row*16+14+Mathf.RoundToInt(Mathf.Sin(t*3+i)),i);
        }
        float age=t-changed;
        for(int i=0;i<(finishAt>0?100:age<.85f?56:11);i++)
        {
            int x=(int)(i*79+Mathf.Sin(t+i)*8+9*t)%330;
            int y=(int)(i*47+29*t)%207;
            RectPx(x,y,2,2,Accent[finishAt>0?i%4:season]);
            Dot(x+2,y,0xFFF9D6);
        }
        Bear(Mathf.RoundToInt(position.x*16)+8,Mathf.RoundToInt(position.y*16)+15,
            facing,walking?1+(int)(t*10)%2:0);
        string next=Hint();
        if(next!=lastHint) { hint.text=lastHint=next; progress.text=$"四季花　{count} / 4"; }
        screen.SetPixels32(framePixels);
        screen.Apply(false);
    }
}
}