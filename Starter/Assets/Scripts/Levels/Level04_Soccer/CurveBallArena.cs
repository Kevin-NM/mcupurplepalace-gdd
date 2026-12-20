using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

namespace MingChuan.Level04_Soccer
{
public sealed partial class CurveBallGame : MonoBehaviour
{
    Material Paint(int rgb)
    {
        if (!palette.TryGetValue(rgb,out var mat))
        {
            mat = new Material(Resources.Load<Material>("FogPaper"));
            mat.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            palette.Add(rgb,mat);
        }
        return mat;
    }

    Transform Part(V p,V size,int color,Transform parent=null,PrimitiveType shape=PrimitiveType.Cube,bool solid=false)
    {
        var obj=GameObject.CreatePrimitive(shape);
        obj.transform.SetParent(parent ? parent : transform,false);
        obj.transform.localPosition=p;
        obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=Paint(color);
        obj.GetComponent<Collider>().enabled=solid;
        return obj.transform;
    }

    Transform Group(string label,V p)
    {
        Transform t=new GameObject(label).transform;
        t.SetParent(transform,false);
        t.localPosition=p;
        return t;
    }

    void Figure(Transform parent,float x,int color)
    {
        Part(new(x,.76f,0),new(.83f,1.5f,.14f),color,parent,solid:true);
        Part(new(x,1.8f,0),new(.76f,.72f,.15f),Ink,parent,solid:true);
        for(int side=-1;side<=1;side+=2)
            Part(new(x+.17f*side,1.8f,-.09f),new(.2f,.08f,.04f),Gold,parent).localRotation=Quaternion.Euler(0,0,side*22);
    }

    void BuildArena()
    {
        transform.position=new V(4100,110,0);
        view=Group("Penalty camera",Eye).gameObject.AddComponent<Camera>();
        view.transform.localRotation=Quaternion.Euler(15,0,0);
        view.fieldOfView=44;
        view.farClipPlane=50;
        view.clearFlags=CameraClearFlags.SolidColor;
        view.backgroundColor=new Color32(45,31,80,255);
        for(int i=0;i<14;i++)
            Part(new(0,-.08f,i*2-3),new(42,.14f,2),i%2==0?0x306167:0x33546a);
        turf=Part(new(0,0,0),new(41,.01f,50),0x13b180);
        lights=Group("Floodlights",V.zero);
        for(int i=-9;i<=9;i++)
        {
            Part(new(i*2,2,21),new(1.95f,5+Mathf.Cos(i*3),1),i%2==0?0x663989:0x512e70);
            Part(new(i*2,5.6f,21),new(1.6f,.24f,.2f),Gold);
            Part(new(i*2,5.6f,20.84f),new(1.86f,.58f,.1f),White,lights);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Part(new(6*s,.02f,11),new(.07f,.02f,10),White);
            Part(new(3.82f*s,1.6f,16),new(.14f,3.3f,.14f),White);
        }
        Part(new(0,.02f,6),new(12,.02f,.07f),White);
        Part(new(0,3.27f,16),new(7.8f,.14f,.14f),White);
        Part(new(0,1.6f,16.2f),new(7.5f,3.2f,.1f),Ink,solid:true);
        for(int i=-7;i<=7;i++) Part(new(i*.5f,1.6f,16.1f),new(.018f,3.2f,.03f),0x755285);
        for(int i=0;i<3;i++)
        {
            boards[i]=Part(new((i-1)*2.75f,i==1?1:2.3f,15.55f),new(1.65f,1.42f,.1f),Violet,solid:true);
            Part(new(0,0,-.65f),new(.36f,.42f,.2f),White,boards[i]).localRotation=Quaternion.Euler(0,0,45);
        }
        wall=Group("Paper wall",new(0,0,9.5f));
        for(int i=-1;i<=1;i++) Figure(wall,i*.93f,0xf06072);
        keeper=Group("Keeper",new(0,0,15));
        Figure(keeper,0,Violet);
        keeper.localScale=new(2.4f,1.5f,1);
        Part(new(0,1,0),new(2.1f,.28f,.16f),Violet,keeper);
        ball=Part(V.zero,V.one*.46f,White,null,PrimitiveType.Sphere);
        Part(new(0,0,-.47f),V.one*.23f,Ink,ball);
        target=Part(V.zero,V.one*.23f,Gold,null,PrimitiveType.Sphere);
        mark=Part(V.zero,new(.88f,.05f,.4f),Mint);
        ring=Group("Counter",new(0,.06f,2.65f));
        for(int i=0;i<24;i++)
        {
            var q=Quaternion.Euler(0,i*15,0);
            Part(q*V.forward*1.15f,new(.26f,.03f,.08f),Gold,ring).localRotation=q;
        }
        for(int i=0;i<dots.Length;i++)
        {
            var line=dots[i]=Group("Trail",V.zero).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.sharedMaterial=Paint(Mint);
            line.startWidth=line.endWidth=.04f;
            line.positionCount=2;
        }
        string weather=WeatherRuleHub.Instance?.Latest?.weather ?? "";
        wind=weather.Contains("雨")||weather.Contains("強風");
        if(wind) for(int i=0;i<70;i++)
            rain.Add(Part(new(Mathf.Sin(i*9)*8,i%7,i%17),new(.012f,.16f,.01f),0x93cedf));
    }

    TMP_Text Label(Transform canvas,float y)
    {
        var text=new GameObject("Label",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(canvas,false);
        text.rectTransform.anchoredPosition=new Vector2(0,y);
        text.rectTransform.sizeDelta=new Vector2(1240,100);
        text.font=font;
        text.fontSize=25;
        text.alignment=TextAlignmentOptions.Center;
        text.outlineWidth=.23f;
        text.raycastTarget=false;
        return text;
    }

}
}
