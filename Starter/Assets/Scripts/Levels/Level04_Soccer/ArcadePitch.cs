using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

namespace MingChuan.Level04_Soccer
{
public sealed partial class CurveBallGame
{
    readonly List<Texture2D> prints=new();
    readonly List<Material> inks=new();
    readonly List<Transform> players=new();
    Transform shadow;
    Material footballPrint;
    Image meter;

    static Color32 RGB(int c)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    static void RectPixels(Texture2D t,int x,int y,int w,int h,int c)
    {
        var color=RGB(c);
        for(int j=y;j<y+h;j++)
            for(int i=x;i<x+w;i++)
                if(i>=0 && j>=0 && i<t.width && j<t.height) t.SetPixel(i,j,color);
    }

    Texture2D Sheet(int w,int h)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Point;
        t.wrapMode=TextureWrapMode.Clamp;
        t.SetPixels32(new Color32[w*h]);
        prints.Add(t);
        return t;
    }

    void Print(Transform item,Texture2D t,bool alpha=false)
    {
        t.Apply();
        var mat=new Material(Resources.Load<Material>(alpha?"FogVeil":"FogPaper"));
        mat.SetTexture("_BaseMap",t);
        mat.SetColor("_BaseColor",Color.white);
        inks.Add(mat);
        item.GetComponent<Renderer>().sharedMaterial=mat;
    }

    // Rows are drawn from crown to boots. The two uniforms share a silhouette.
    void Figure(Transform parent,float x,int color)
    {
        string[] pattern={
            "......kk..kk....",
            "....kkbbkkbk....",
            "...kbbhhbbbbkk..",
            "..kbhhbbbbbbbbk.",
            "..kbbbbbbbkbbk..",
            "..kbbkbkksskbk..",
            "..kbkskssssskk..",
            "..kkskkssskksk..",
            "..kswwyssywwsk..",
            "..kswkyssykwsk..",
            "...ksssoosssk...",
            "....kksssskk....",
            "...kwwkookwwk...",
            "..krrrwwwwrrrk..",
            ".kwdrrryyrrrdwk.",
            ".ksskrrryrrkssk.",
            ".kooskryyrksook.",
            "..kkkrrrrrrkkk..",
            "....kwwwwwwk....",
            "...kbbbhhbbbk...",
            "...kbbkkkkbbk...",
            "...kwwk..kwwk...",
            "...krrk..krrk...",
            "..kwwwk..kwwwk..",
            ".kbbbhk..khbbbk.",
            ".kkkkkk..kkkkkk."};
        bool goalie=color==Violet;
        int[] palette={0x141531,0x332759,goalie?0xaf8cff:0x6765b0,0xffbb83,0xd76655,
            0xfffaf0,0xffe142,color,goalie?0x563390:0x9b2549};
        var sprite=Sheet(16,pattern.Length);
        for(int j=0;j<pattern.Length;j++)
            for(int i=0;i<pattern[j].Length;i++)
            {
                int key="kbhsowyrd".IndexOf(pattern[j][i]);
                if(key>=0) sprite.SetPixel(i,pattern.Length-j-1,RGB(palette[key]));
            }
        var actor=Part(new(x,1.08f,0),new(1.33f,2.16f,1),White,parent,PrimitiveType.Quad);
        Print(actor,sprite,true);
        players.Add(actor);
        var body=Part(new(x,1.08f,0),new(.83f,2.16f,.14f),Ink,parent,solid:true);
        body.GetComponent<Renderer>().enabled=false;
        Part(new(x,.015f,.02f),new(1.14f,.015f,.58f),0x125858,parent,PrimitiveType.Sphere);
    }

    void Stadium()
    {
        var sky=Sheet(768,224);
        var random=new System.Random(42);
        int R(int n)=>random.Next(n);
        void Box(int x,int y,int w,int h,int c)=>RectPixels(sky,x,y,w,h,c);
        for(int y=0;y<224;y++)
        {
            var c=Color.Lerp(RGB(0xff996e),RGB(0x463677),Mathf.Clamp01((y-56)/122f));
            for(int x=0;x<768;x++) sky.SetPixel(x,y,c);
        }
        for(int i=0;i<74;i++)
        {
            int x=R(768), y=85+R(95);
            Box(x,y,8+R(47),2,0xffac8c);
            Box(x+6,y+2,6+R(22),2,0xffac8c);
        }
        for(int x=0;x<768;x+=19)
        {
            int top=68+R(38);
            Box(x,0,19,top,0x554278);
            Box(x,top,19,2,0x8b6492);
            for(int y=64;y<top-3;y+=5)
                for(int j=2;j<18;j+=4) Box(x+j,y,2,2,R(3)==0?0xffcb83:0x8871a7);
        }
        Box(0,0,768,69,0x282451);
        int[] shirts={0xf77274,0xffd362,0x59d4ce,0x9189ed,0xf4efff,0x494578};
        for(int row=0;row<5;row++)
        {
            int y=17+row*10;
            Box(0,y-1,768,1,0x65518b);
            for(int x=0;x<768;x+=7)
            {
                if(x%108<10) continue;
                int b=y+R(3);
                Box(x,b,6,4,shirts[R(6)]);
                Box(x+1,b+4,4,3,0xffbc89);
                Box(x,b+6,5,2,0x171839);
                if(R(4)==0) Box(x-1,b+3,1,5,0xffce97);
            }
        }
        Box(0,67,768,3,0xffdc87);
        for(int x=0;x<768;x+=36)
        {
            Box(x,70,1,14,White);
            for(int j=0;j<12;j++) Box(x+j,77+j/3,1,7-j/3,(x/36)%2==0?0xed4265:0x47eaca);
        }
        for(int x=0;x<768;x+=64)
        {
            Box(x,3,62,11,(x/64)%2==0?0x6c44c6:0x137e89);
            for(int j=0;j<5;j++)
                for(int k=0;k<8;k++) Box(x+8+j*10+k/2,5+k,5,1,White);
        }
        for(int y=0;y<67;y++)
            for(int x=0;x<768;x++)
                sky.SetPixel(x,y,Color.Lerp(sky.GetPixel(x,y),RGB(0x29204f),.53f));
        Print(Part(new(0,6.99f,25),new(48,14,1),White,null,PrimitiveType.Quad),sky);
        for(int s=-1;s<=1;s+=2)
        {
            Part(new(s*10,2.9f,22),new(.25f,5.8f,.25f),Ink);
            Part(new(s*10,5.8f,22),new(4.3f,1.6f,.3f),Ink);
            for(int j=0;j<6;j++) for(int i=0;i<2;i++)
                Part(new(s*10+(j-2.5f)*.68f,5.5f+i*.66f,21.8f),new(.55f,.52f,.12f),0xfff6bd);
        }
        var grass=Sheet(512,512);
        for(int y=0;y<512;y++)
            for(int x=0;x<512;x++)
            {
                int c=(y/52)%2==0?0x238b6b:0x289c73;
                grass.SetPixel(x,y,RGB(c+R(5)*0x020302));
            }
        var ground=Part(new(0,-.01f,10),new(44,36,1),White,null,PrimitiveType.Quad);
        ground.localRotation=Quaternion.Euler(90,0,0);
        Print(ground,grass);
        for(int i=-7;i<=7;i++)
            Part(new(i*.5f,1.6f,16.12f),new(.014f,3.2f,.02f),0xa4b8cb);
        for(int i=1;i<8;i++)
            Part(new(0,i*.4f,16.12f),new(7.5f,.014f,.02f),0xa4b8cb);
    }

    void Football()
    {
        var t=Sheet(256,128);
        for(int y=0;y<128;y++) for(int x=0;x<256;x++)
        {
            float u=x*Mathf.PI/128, v=(y-64)*Mathf.PI/128;
            var d=new V(Mathf.Cos(u)*Mathf.Cos(v),Mathf.Sin(v),Mathf.Sin(u)*Mathf.Cos(v));
            float m=Mathf.Abs(d.y);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*.4f;
                m=Mathf.Max(m,Mathf.Abs(V.Dot(d,new(.8944f*Mathf.Cos(a),.4472f,.8944f*Mathf.Sin(a)))));
            }
            t.SetPixel(x,y,RGB(m>.948f?0x192044:m>.939f?0x758395:0xfff7da));
        }
        Print(ball,t);
        footballPrint=ball.GetComponent<Renderer>().sharedMaterial;
        shadow=Part(new(0,.025f,1.2f),new(.64f,.018f,.34f),0x105344,null,PrimitiveType.Sphere);
    }

    void AnimatePitch()
    {
        for(int i=0;i<players.Count;i++)
        {
            var t=players[i];
            float jump=Mathf.Abs(Mathf.Sin(elapsed*5+i*.85f));
            t.localPosition=new(t.localPosition.x,1.08f+.075f*jump,0);
            t.localRotation=Quaternion.Euler(0,0,3*Mathf.Sin(elapsed*5+i));
        }
        shadow.gameObject.SetActive(ball.gameObject.activeSelf);
        var p=ball.localPosition;
        shadow.localPosition=new(p.x,.025f,p.z);
        meter.fillAmount=charge/1.2f;
        meter.color=charge>=1?RGB(Gold):RGB(Mint);
    }
}
}
