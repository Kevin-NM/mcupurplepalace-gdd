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

    void BuildArena()
    {
        transform.position=new V(4100,110,0);
        view=Group("Penalty camera",Eye).gameObject.AddComponent<Camera>();
        view.transform.localRotation=Quaternion.Euler(15,0,0);
        view.fieldOfView=44;
        view.farClipPlane=50;
        view.clearFlags=CameraClearFlags.SolidColor;
        view.backgroundColor=new Color32(45,31,80,255);
        Stadium();
        turf=Part(new(0,0,0),new(41,.01f,50),0x13b180);
        lights=Group("Floodlights",V.zero);
        for(int s=-1;s<=1;s+=2)
        {
            Part(new(6*s,.02f,11),new(.07f,.02f,10),White);
            Part(new(3.82f*s,1.6f,16),new(.14f,3.3f,.14f),White);
        }
        Part(new(0,.02f,6),new(12,.02f,.07f),White);
        Part(new(0,3.27f,16),new(7.8f,.14f,.14f),White);
        Part(new(0,1.6f,16.2f),new(7.5f,3.2f,.1f),0x282658,solid:true);

        for(int i=0;i<3;i++)
        {
            boards[i]=Part(new((i-1)*2.75f,i==1?1:2.3f,15.55f),new(1.65f,1.42f,.1f),Violet,solid:true);
            Part(new(0,0,.6f),new(1.09f,1.11f,.12f),Gold,boards[i]);
            Part(new(0,0,-.57f),new(.59f,.68f,.08f),0x633299,boards[i]).localRotation=Quaternion.Euler(0,0,45);
            Part(new(0,0,-.65f),new(.36f,.42f,.2f),White,boards[i]).localRotation=Quaternion.Euler(0,0,45);
        }
        wall=Group("Paper wall",new(0,0,9.5f));
        for(int i=-1;i<=1;i++) Figure(wall,i*.93f,0xf06072);
        keeper=Group("Keeper",new(0,0,15));
        Figure(keeper,0,Violet);
        keeper.localScale=new(2.4f,1.5f,1);

        ball=Part(V.zero,V.one*.46f,White,null,PrimitiveType.Sphere);
        Football();
        target=Part(V.zero,V.one*.23f,Gold,null,PrimitiveType.Sphere);
        mark=Group("Foot position",V.zero);
        for(int side=-1;side<=1;side++)
            Part(new(side*.14f,0,0),new(.32f,.02f,.08f),Mint,mark).localRotation=Quaternion.Euler(0,side*28,0);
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
        var plate=new GameObject("Score ribbon",typeof(RectTransform)).AddComponent<Image>();
        plate.transform.SetParent(canvas,false);
        plate.transform.SetAsFirstSibling();
        plate.rectTransform.sizeDelta=new Vector2(y>0?780:910,y>0?56:83);
        plate.rectTransform.anchoredPosition=new Vector2(0,y);
        plate.color=new Color32(21,22,51,232);
        if(y<0)
        {
            meter=new GameObject("Charge",typeof(RectTransform)).AddComponent<Image>();
            meter.transform.SetParent(plate.transform,false);
            meter.rectTransform.sizeDelta=new Vector2(910,6);
            meter.rectTransform.anchoredPosition=new Vector2(0,39);
            meter.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,2,2),Vector2.one*.5f);
            meter.type=Image.Type.Filled;
            meter.fillMethod=Image.FillMethod.Horizontal;
        }
        text.font=font;
        text.fontSize=25;
        text.alignment=TextAlignmentOptions.Center;
        text.outlineWidth=.23f;
        text.raycastTarget=false;
        return text;
    }

}
}
