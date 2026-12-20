using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class SilentLibrary : MonoBehaviour
{
    readonly List<Material> palette = new();
    readonly Transform[] gates = new Transform[3], books = new Transform[3];
    readonly int[] lanes = {-1,1,0};
    readonly string[] titles = {"月下校園","潮汐筆記","晨曦之書"};
    Camera eye;
    Light lamp;
    TMP_Text status, hint, aim;
    AudioSource source;
    AudioClip ring, alarm;
    Action<bool> finish;
    Vector3 pos;
    float yaw, pitch, noise, scan, warning, victory;
    int room;
    bool open;
    Material wood, brass, mint, violet, ink;

    Material Paint(int rgb,float glow=.32f)
    {
        Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=c;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",c*glow);
        palette.Add(m);
        return m;
    }

    static Transform Part(Transform parent,Vector3 p,Vector3 size,Material m,PrimitiveType shape=PrimitiveType.Cube)
    {
        var g=GameObject.CreatePrimitive(shape);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent,false);
        g.transform.localPosition=p;
        g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=m;
        return g.transform;
    }

    static Transform Group(Transform parent,Vector3 p)
    {
        var t=new GameObject("Assembly").transform;
        t.SetParent(parent,false);
        t.localPosition=p;
        return t;
    }

    void Build()
    {
        wood=Paint(0x633649);
        brass=Paint(0xffb743,.85f);
        mint=Paint(0x68ffda,1.4f);
        violet=Paint(0x673f86);
        ink=Paint(0x201833);
        var covers=new[]{Paint(0x26858a),Paint(0xb54a57),violet,Paint(0x405189),Paint(0xc78b55)};
        Part(transform,new(0,0,12),new(10,.1f,26),ink);
        Part(transform,new(0,4,12),new(10,.2f,26),wood);
        Part(transform,new(0,2,-1),new(10,4,.2f),violet);
        for(int s=-1;s<=1;s+=2)
        {
            Part(transform,new(s*4.6f,2,12),new(.2f,4,26),ink);
            for(int i=0;i<12;i++)
            {
                Part(transform,new(s*4.45f,2,i*2),new(.1f,2.7f,1.65f),violet);
                Part(transform,new(s*4.37f,2,i*2),new(.08f,3,.055f),brass);
                Part(transform,new(s*4.37f,2,i*2),new(.08f,.055f,1.7f),brass);
            }
        }
        for(int i=0;i<3;i++)
        {
            float z=8*i;
            Part(transform,new(0,.06f,z+4),new(2,.02f,7.9f),violet);
            for(int s=-1;s<=1;s+=2)
                Part(transform,new(s*.91f,.08f,z+4),new(.035f,.01f,8),brass);
            Part(transform,new(0,3.65f,z+3),new(.85f,.22f,.85f),brass,PrimitiveType.Cylinder);
            Part(transform,new(0,3.44f,z+3),new(.65f,.5f,.65f),mint,PrimitiveType.Sphere);
            for(int lane=-1;lane<=1;lane++)
            {
                var shelf=Group(transform,new(3*lane,0,z+5));
                Part(shelf,new(0,2,0),new(3,4,.4f),wood);
                for(int row=0;row<5;row++)
                {
                    Part(shelf,new(0,.3f+row*.66f,-.31f),new(3,.09f,.4f),wood);
                    for(int j=0;j<12;j++)
                    {
                        int k=j+row*7+lane+3+i;
                        float h=.38f+.05f*(k%5);
                        Part(shelf,new(-1.32f+j*.24f,.35f+row*.66f+h/2,-.32f),
                            new(.21f,h,.27f),covers[(k*3+j/3)%5]);
                    }
                }
                Part(shelf,new(0,1.55f,-.52f),new(.61f,.61f,.09f),ink).localRotation=Quaternion.Euler(0,0,45);
                Part(shelf,new(0,1.55f,-.59f),Vector3.one*.24f,lane==lanes[i]?mint:brass,PrimitiveType.Sphere);
                if(lane==lanes[i]) gates[i]=shelf;
            }
            var book=books[i]=Group(transform,new(3*lanes[i],1.42f,z+6.85f));
            Part(book,Vector3.zero,new(.54f,.74f,.17f),brass);
            Part(book,new(0,0,-.1f),new(.45f,.65f,.04f),ink);
            Part(book,new(0,0,-.14f),new(.21f,.21f,.04f),mint).localRotation=Quaternion.Euler(0,0,45);
            book.gameObject.SetActive(false);
            Part(transform,new(0,2,z+8),new(10,4,.12f),violet);
        }
    }

    public void Begin(Action<bool> done)
    {
        finish=done;
        transform.position=new(1800,100,0);
        Build();
        eye=Group(transform,Vector3.zero).gameObject.AddComponent<Camera>();
        eye.nearClipPlane=.035f;
        eye.farClipPlane=32;
        eye.fieldOfView=74;
        eye.clearFlags=CameraClearFlags.SolidColor;
        lamp=eye.gameObject.AddComponent<Light>();
        lamp.type=LightType.Spot;
        lamp.color=new Color(1,.82f,.42f);
        lamp.range=9;
        lamp.spotAngle=42;
        lamp.intensity=24;
        var hand=Group(eye.transform,new(.26f,-.19f,.46f));
        Part(hand,Vector3.zero,new(.108f,.15f,.108f),brass,PrimitiveType.Cylinder);
        Part(hand,Vector3.zero,new(.12f,.052f,.12f),mint,PrimitiveType.Cylinder);
        Part(hand,new(0,.13f,0),new(.16f,.024f,.16f),ink,PrimitiveType.Cylinder);
        source=gameObject.AddComponent<AudioSource>();
        ring=PaperChime.Make("Page",.55f,false,659,988,1318);
        alarm=PaperChime.Make("Silence",.45f,true,294,220,147);
        var canvas=new GameObject("Library",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        canvas.transform.SetParent(transform,false);
        canvas.GetComponent<Canvas>().sortingOrder=500;
        var scaler=canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1280,720);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        TMP_Text Label(float y,int size)
        {
            var t=new GameObject("Caption",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(canvas.transform,false);
            t.rectTransform.sizeDelta=new(1240,92);
            t.rectTransform.anchoredPosition=new(0,y);
            t.font=CampusZoneRegistry.Instance.Font;
            t.fontSize=size;
            t.alignment=TextAlignmentOptions.Center;
            t.gameObject.AddComponent<Shadow>().effectDistance=new(2,-2);
            return t;
        }
        status=Label(301,28);
        hint=Label(-298,23);
        aim=Label(0,30);
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        ResetRoom();
    }

    void ResetRoom()
    {
        open=false;
        scan=yaw=pitch=0;
        noise=18;
        pos=new(0,1.55f,room*8+.8f);
        gates[room].localPosition=new(3*lanes[room],0,8*room+5);
        books[room].gameObject.SetActive(false);
        eye.transform.localPosition=pos;
        eye.transform.localRotation=Quaternion.identity;
    }

    void Update()
    {
        float dt=Time.deltaTime;
        if(room==3)
        {
            if((victory-=dt)<=0) finish(true);
            return;
        }
        var k=Keyboard.current;
        if(k==null) return;
        if(k.escapeKey.wasPressedThisFrame){ finish(false); return; }
        if(k.rKey.wasPressedThisFrame) ResetRoom();
        Vector2 mouse=Mouse.current?.delta.ReadValue()??Vector2.zero;
        yaw+=mouse.x*.12f;
        pitch=Mathf.Clamp(pitch-mouse.y*.12f,-70,70);
        eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
        bool quiet=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed;
        bool lit=k.spaceKey.isPressed||Mouse.current?.leftButton.isPressed==true;
        lamp.enabled=lit;
        Vector3 dir=new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        var next=pos+Quaternion.Euler(0,yaw,0)*dir.normalized*(dt*(quiet?1.65f:4));
        float wall=room*8+5, x=3*lanes[room];
        next.x=Mathf.Clamp(next.x,-4.15f,4.15f);
        next.z=Mathf.Clamp(next.z,wall-4.6f,wall+2.55f);
        if(Mathf.Abs(next.z-wall)<.85f && (gates[room].localPosition.y<2 || Mathf.Abs(next.x-x)>1.16f))
        {
            if(Mathf.Abs(pos.z-wall)<.85f) next.x=pos.x;
            else next.z=pos.z;
        }
        bool walking=(next-pos).sqrMagnitude>0;
        pos=next;
        eye.transform.localPosition=pos;
        noise=Mathf.Clamp(noise+dt*(walking&&!quiet?26:-20),walking&&quiet?27:18,60);
        warning-=dt;
        if(noise>=60)
        {
            source.PlayOneShot(alarm);
            ResetRoom();
            warning=1.6f;
        }
        var book=books[room];
        Vector3 target=open?book.localPosition:new Vector3(x,1.55f,wall-.59f);
        Vector3 delta=target-pos;
        bool focused=lit && Vector3.Angle(eye.transform.forward,delta)<15 && delta.magnitude<6;
        status.color=noise>45?new Color(1,.4f,.35f):new Color(1,.91f,.64f);
        status.text=$"06   靜音金燈・無聲尋書     {room}/3   《{titles[room]}》      {noise:0} / 60 dB";
        aim.text=focused?"<color=#66FFCC>＋</color>":"＋";
        string tip;
        if(!open)
        {
            scan=Mathf.Clamp01(scan+dt*(focused?1.2f:-2));
            tip=scan>0?$"書道顯影   {scan:P0}":"對準青色珠子，持續照光打開隱藏書道";
            if(scan>=1){ open=true; source.PlayOneShot(ring); }
        }
        else
        {
            var gate=gates[room];
            gate.localPosition=Vector3.MoveTowards(gate.localPosition,new(x,4,wall),dt*5);
            book.gameObject.SetActive(focused && gate.localPosition.y>2);
            tip="穿過書道，照亮漂浮的藏書";
            if(focused && delta.magnitude<1.7f && pos.z>wall+.25f)
            {
                tip="按 E 收書";
                if(k.eKey.wasPressedThisFrame)
                {
                    book.gameObject.SetActive(false);
                    source.PlayOneShot(ring);
                    if(++room<3) ResetRoom();
                    else
                    {
                        victory=1.6f;
                        status.text="應兆紀念圖書館　　3 / 3";
                        hint.text="藏書歸位，紫霧散去";
                        aim.text="";
                    }
                    return;
                }
            }
        }
        hint.text=(warning>0?"太大聲了！按住 Shift 放輕腳步":tip)+"\nWASD 移動　Shift 潛行　左鍵 / 空白鍵 金燈　R 重試　Esc 返校";
    }

    void OnDestroy()
    {
        foreach(var m in palette) Destroy(m);
        Destroy(ring);
        Destroy(alarm);
    }
}
