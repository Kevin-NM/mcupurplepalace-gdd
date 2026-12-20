using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 切割墊上的護照、登機證與檢查表。照片、效期、機票各有可蓋章的範圍。
internal sealed class Paperwork : MonoBehaviour
{
    internal static readonly Quaternion Slope=Quaternion.Euler(-12,0,0);
    static readonly Quaternion flat=Quaternion.Euler(90,0,0);
    static readonly Vector3 passHome=new(-.62f,.02f,.06f), ticketHome=new(.80f,.02f,.35f);
    readonly Dictionary<Collider,Proof> proofs=new();
    readonly List<GameObject> marks=new();
    Transform pass, left, right, ticket, note;
    Material photo, flag, frame;
    TMP_Text person, home, date, code, list;
    Transform outline;
    float open, openTo, show, showTo, lift, ticketLift, noteAge=9;
    internal Proof hover;
    CustomsStage stage;
    internal bool Open => open>.97f && show>.97f;

    internal void Build(CustomsStage owner)
    {
        stage=owner;
        transform.localPosition=new(-.70f,1.36f,.28f);
        transform.localRotation=Slope;
        pass=stage.Group("Passport",passHome,transform);
        pass.localScale=Vector3.one*.95f;
        left=stage.Take("PassL",pass); right=stage.Take("PassR",pass);
        foreach(var t in new[]{left,right}) { t.localPosition=Vector3.zero; t.localRotation=Quaternion.identity; }
        photo=stage.Ink(2,null,Color.white);
        stage.Card("Photo",stage.Sheet(new(-.742f,.062f,-.135f),new(-.376f,.062f,-.135f),new(-.376f,.062f,.353f),new(-.742f,.062f,.353f)),photo,left);
        var ink=new Color(.13f,.17f,.30f);
        person=stage.Text3(left,new(-.185f,.066f,.215f),new(.32f,.13f),.94f,ink,flat);
        home=stage.Text3(left,new(-.185f,.066f,.005f),new(.34f,.13f),.74f,ink,flat);
        date=stage.Text3(left,new(-.395f,.066f,-.405f),new(.70f,.17f),1.0f,ink,flat);
        date.fontStyle=FontStyles.Bold;
        Spot(left,new(-.56f,.05f,.11f),new(.40f,.06f,.54f),Proof.Photo);
        Spot(left,new(-.40f,.05f,-.345f),new(.72f,.06f,.30f),Proof.Date);
        Spot(pass,Vector3.up*.02f,new(1.66f,.05f,1.14f),Proof.Passport);
        ticket=stage.Take("Ticket",transform);
        flag=stage.Ink(1,null,Color.white);
        stage.Card("Flag",stage.Sheet(new(-.55f,.016f,-.225f),new(-.215f,.016f,-.225f),new(-.215f,.016f,-.002f),new(-.55f,.016f,-.002f)),flag,ticket);
        code=stage.Text3(ticket,new(.02f,.018f,-.085f),new(.46f,.22f),1.6f,ink,flat);
        code.fontStyle=FontStyles.Bold;
        Spot(ticket,Vector3.up*.02f,new(1.22f,.05f,.53f),Proof.Ticket);
        // 便條紙是目前要檢查的項目。
        note=stage.Group("Checklist",new(.80f,.012f,-.24f),transform);
        note.localRotation=Quaternion.Euler(0,-3,0);
        var paper=stage.Own(stage.Paint("LibPaper")); paper.SetColor("_Tint",new Color(1,.88f,.42f));
        var sheet=stage.Card("Note",stage.Sheet(new(-.56f,0,-.30f),new(.56f,0,-.30f),new(.56f,.03f,.30f),new(-.56f,.03f,.30f)),paper,note);
        sheet.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        list=stage.Text3(note,new(0,.034f,-.01f),new(1.02f,.54f),.98f,new Color(.36f,.22f,.12f),flat,TextAlignmentOptions.TopLeft);
        // 紅章瞄準時的提示框。
        frame=stage.Glow(0,Color.black,Resources.Load<Texture2D>("LibSoft"));
        outline=stage.Card("Highlight",stage.Flat(1),frame,transform).transform;
        outline.gameObject.SetActive(false);
        Hide();
    }

    void Spot(Transform parent,Vector3 p,Vector3 size,Proof what)
    {
        var c=new GameObject(what.ToString()).AddComponent<BoxCollider>();
        c.transform.SetParent(parent,false);
        c.transform.localPosition=p;
        c.size=size;
        proofs[c]=what;
    }

    internal Proof Of(Collider c) => proofs.TryGetValue(c,out var p)?p:Proof.None;

    internal void Checklist(int level)
    {
        string[] all={"目的地相符","照片是本人","護照沒過期","行李沒紫霧","沒露出尾巴"};
        int count=level switch { 0=>0, 1=>1, 2=>3, _=>5 };
        list.text="<b>檢查表</b>";
        for(int i=0;i<count;i++) list.text+=(i%2==0?"\n":"<pos=52%>")+$"<color={(level==1||level==2&&i>0||level==3&&i>2?"#C02828":"#5C3A20")}>{all[i]}</color>";
        if(count==0) list.text+="\n轉地球儀找到地標\n綠章蓋在護照圓圈裡";
        noteAge=0;
    }

    internal void Put(TravelCase c,Texture portrait)
    {
        Clean();
        photo.SetTexture("_BaseMap",portrait);
        person.text=c.name; home.text=c.home; date.text=c.date;
        flag.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibNation"+c.ticket));
        code.text=c.ticket<8?TravelCase.nations[c.ticket].code:"？？";
        open=0; show=0; showTo=1; openTo=1;
        pass.gameObject.SetActive(true); ticket.gameObject.SetActive(true);
    }

    internal void Return() { openTo=0; showTo=0; }
    internal void Hide() { openTo=open=showTo=show=0; Clean(); pass.gameObject.SetActive(false); ticket.gameObject.SetActive(false); }
    void Clean() { foreach(var m in marks) Destroy(m); marks.Clear(); }

    /// 把印痕留在紙上。p 是世界座標。
    internal void Print(Proof on,Vector3 p,string mark,Color color,float size)
    {
        var parent=on switch { Proof.Ticket=>ticket, Proof.Photo=>left, Proof.Date=>left, _=>pass };
        var g=stage.Card("Stamp",stage.Flat(size),stage.Ink(0,Resources.Load<Texture2D>(mark),color),parent);
        var q=parent.InverseTransformPoint(p);
        g.transform.localPosition=new(q.x,on==Proof.Ticket?.022f:.070f,q.z);
        g.transform.localRotation=Quaternion.Euler(0,UnityEngine.Random.Range(-9f,9f),0);
        marks.Add(g);
    }

    internal Vector3 Center(Proof p) => p switch
    {
        Proof.Photo=>left.TransformPoint(new(-.56f,.06f,.11f)), Proof.Date=>left.TransformPoint(new(-.40f,.06f,-.36f)),
        Proof.Ticket=>ticket.position, _=>pass.TransformPoint(new(.4f,.06f,-.03f))
    };

    internal void Tick(float dt,bool red)
    {
        // 先滑進來再攤開，收回時相反。
        if(showTo>0) { show=Mathf.MoveTowards(show,1,dt*2.6f); if(show>.75f) open=Mathf.MoveTowards(open,openTo,dt*2.8f); }
        else { open=Mathf.MoveTowards(open,0,dt*4.5f); if(open<=0) show=Mathf.MoveTowards(show,0,dt*3.4f); }
        if(show<=0 && showTo<=0 && pass.gameObject.activeSelf) { pass.gameObject.SetActive(false); ticket.gameObject.SetActive(false); }
        float s=Mathf.SmoothStep(0,1,show), o=Mathf.SmoothStep(0,1,open);
        lift=Mathf.Lerp(lift,hover is Proof.Photo or Proof.Date or Proof.Passport?1:0,1-Mathf.Exp(-12*dt));
        ticketLift=Mathf.Lerp(ticketLift,hover==Proof.Ticket?1:0,1-Mathf.Exp(-12*dt));
        pass.localPosition=Vector3.Lerp(new(.30f,.45f,2.0f),passHome+new Vector3(Mathf.Lerp(-.4f,0,o),.035f*lift,0),s);
        pass.localRotation=Quaternion.Euler(-4*lift,Mathf.Lerp(24,0,s),0);
        left.localRotation=Quaternion.Euler(0,0,-179*(1-o));
        ticket.localPosition=Vector3.Lerp(new(.9f,.45f,2.0f),ticketHome+new Vector3(0,.03f*ticketLift,0),s);
        ticket.localRotation=Quaternion.Euler(-4*ticketLift,Mathf.Lerp(-30,3,s),0);
        noteAge+=dt;
        float n=1+.16f*Mathf.Sin(Mathf.Min(1,noteAge*1.6f)*Mathf.PI*3)*Mathf.Max(0,1-noteAge*1.2f);
        note.localScale=new(n,1,n);
        bool mark=red && hover is Proof.Photo or Proof.Date or Proof.Ticket;
        outline.gameObject.SetActive(mark);
        if(!mark) return;
        outline.position=Center(hover)+transform.up*.03f;
        outline.localScale=hover switch { Proof.Photo=>new(.72f,1,.86f), Proof.Date=>new(1.1f,1,.56f), _=>new(1.7f,1,.84f) };
        frame.SetColor("_Color",new Color(.75f,.10f,.12f)*(.75f+.25f*Mathf.Sin(Time.time*9)));
    }
}
}
