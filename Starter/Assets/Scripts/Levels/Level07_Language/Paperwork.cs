using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 切割墊上的證件：護照、登機證，和每一班多出來的小張證件。能蓋章的地方各有一個範圍。
internal sealed class Paperwork : MonoBehaviour
{
    internal static readonly Quaternion Slope=Quaternion.Euler(-12,0,0);
    static readonly Quaternion flat=Quaternion.Euler(90,0,0);
    static readonly Vector3 passHome=new(-.62f,.02f,.06f), ticketHome=new(.80f,.02f,.405f);
    static readonly Color ink=new(.13f,.17f,.30f), dark=new(.04f,.05f,.12f);

    /// 小張證件，最多同時兩張，排在機票下面。
    sealed class Slip
    {
        internal Proof what; internal Transform root; internal Vector3 home; internal float size=1, lift, show; internal bool used;
        internal Material flag, picture, face; internal readonly Material[] icons=new Material[3]; internal readonly MeshFilter[] cells=new MeshFilter[3]; internal TMP_Text code, words;
    }
    readonly List<Slip> slips=new();
    readonly Dictionary<Collider,Proof> proofs=new();
    readonly List<GameObject> marks=new();
    readonly Mesh[] cell=new Mesh[16];
    Transform pass, left, right, ticket, note, group;
    Material photo, frame;
    readonly Material[] flags=new Material[3];
    readonly GameObject[] flagCards=new GameObject[3];
    TMP_Text person, home, date, code, list, arrow;
    Transform outline;
    float open, openTo, show, showTo, lift, ticketLift, noteAge=9, noteTo, noteShow, groupShow, groupTo;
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
        person=Bold(stage.Text3(left,new(-.183f,.066f,.215f),new(.30f,.13f),1.08f,dark,flat));
        home=Bold(stage.Text3(left,new(-.183f,.066f,.005f),new(.30f,.13f),.92f,dark,flat));
        date=stage.Text3(left,new(-.395f,.066f,-.405f),new(.70f,.17f),1.0f,ink,flat);
        date.fontStyle=FontStyles.Bold;
        Spot(left,new(-.56f,.05f,.11f),new(.40f,.06f,.54f),Proof.Photo);
        Spot(left,new(-.40f,.05f,-.345f),new(.72f,.06f,.30f),Proof.Date);
        Spot(pass,Vector3.up*.02f,new(1.66f,.05f,1.14f),Proof.Passport);

        ticket=stage.Take("Ticket",transform);
        // 直飛一面大國旗，轉機兩面小的。
        flagCards[0]=Flag(ticket,-.55f,-.215f,-.225f,-.002f,out flags[0]);
        flagCards[1]=Flag(ticket,-.565f,-.335f,-.215f,-.062f,out flags[1]);
        flagCards[2]=Flag(ticket,-.225f,.005f,-.215f,-.062f,out flags[2]);
        arrow=stage.Text3(ticket,new(-.28f,.018f,-.138f),new(.1f,.2f),1.3f,new Color(.80f,.36f,.16f),flat); arrow.text="→";
        code=stage.Text3(ticket,new(.02f,.018f,-.085f),new(.46f,.22f),1.6f,ink,flat);
        code.fontStyle=FontStyles.Bold;
        Spot(ticket,Vector3.up*.02f,new(1.22f,.05f,.53f),Proof.Ticket);

        for(int i=0;i<16;i++)
        {
            float u=(i%4)/4f, v=.75f-i/4*.25f;
            cell[i]=stage.Sheet(new(-.5f,0,-.5f),new(.5f,0,-.5f),new(.5f,0,.5f),new(-.5f,0,.5f));
            cell[i].uv=new Vector2[]{new(u,v),new(u+.25f,v),new(u+.25f,v+.25f),new(u,v+.25f)};
        }
        foreach(var (what,face) in new[]{(Proof.Tag,"LibTag"),(Proof.Form,"LibForm"),(Proof.Hour,"LibHour1"),(Proof.Cert,"LibCert")}) slips.Add(Make(what,face));

        // 便條紙是第一班的檢查表，後面的班次讓位給新證件。
        note=stage.Group("Checklist",new(.80f,.012f,-.17f),transform);
        note.localRotation=Quaternion.Euler(0,-3,0);
        var paper=stage.Own(stage.Paint("LibPaper")); paper.SetColor("_Tint",new Color(1,.88f,.42f));
        Loose(stage.Card("Note",stage.Sheet(new(-.56f,0,-.30f),new(.56f,0,-.30f),new(.56f,.03f,.30f),new(-.56f,.03f,.30f)),paper,note));
        list=stage.Text3(note,new(0,.034f,-.01f),new(1.02f,.56f),.88f,new Color(.36f,.22f,.12f),flat,TextAlignmentOptions.TopLeft);

        // 專機的團體照，整張蓋在墊子上。
        group=stage.Group("Group photo",new(0,.03f,0),transform);
        Loose(stage.Card("Card",stage.Sheet(new(-1.36f,0,-.61f),new(1.36f,0,-.61f),new(1.36f,.02f,.61f),new(-1.36f,.02f,.61f)),stage.Paint("LibGroupCard"),group));
        crowd=stage.Ink(2,null,Color.white);
        stage.Card("Faces",stage.Sheet(new(-1.29f,.012f,-.54f),new(1.29f,.012f,-.54f),new(1.29f,.026f,.36f),new(-1.29f,.026f,.36f)),crowd,group);
        group.gameObject.SetActive(false);

        // 紅章瞄準時的提示框。
        frame=stage.Glow(0,Color.black,Resources.Load<Texture2D>("LibSoft"));
        outline=stage.Card("Highlight",stage.Flat(1),frame,transform).transform;
        outline.gameObject.SetActive(false);
        Hide();
    }
    Material crowd;

    static void Loose(GameObject g) { var r=g.GetComponent<MeshRenderer>(); r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided; r.receiveShadows=true; }

    GameObject Flag(Transform parent,float x0,float x1,float z0,float z1,out Material m)
    {
        m=stage.Ink(1,null,Color.white);
        return stage.Card("Flag",stage.Sheet(new(x0,.016f,z0),new(x1,.016f,z0),new(x1,.016f,z1),new(x0,.016f,z1)),m,parent);
    }

    Slip Make(Proof what,string face)
    {
        const float W=.305f, H=.274f;
        var s=new Slip{what=what,root=stage.Group(what.ToString(),Vector3.zero,transform)};
        s.face=stage.Own(stage.Paint(face));
        Loose(stage.Card("Face",stage.Sheet(new(-W,.010f,-H),new(W,.010f,-H),new(W,.010f,H),new(-W,.010f,H)),s.face,s.root));
        var edge=stage.Own(stage.Paint("LibPaper"));
        Loose(stage.Card("Back",stage.Sheet(new(-W-.012f,.004f,-H-.012f),new(W+.012f,.004f,-H-.012f),new(W+.012f,.004f,H+.012f),new(-W-.012f,.004f,H+.012f)),edge,s.root));
        // 512 × 460 的印刷座標換成紙上的位置。
        Vector3 At(float x,float y) => new((x/512-.5f)*2*W,.014f,(.5f-y/460)*2*H);
        switch(what)
        {
            case Proof.Tag:
                var a=At(124,300); var b=At(304,180);
                Flag(s.root,a.x,b.x,a.z,b.z,out s.flag);
                s.code=stage.Text3(s.root,At(404,240),new(.24f,.2f),1.12f,ink,flat); s.code.fontStyle=FontStyles.Bold;
                s.words=stage.Text3(s.root,At(306,136),new(.44f,.09f),.70f,dark,flat); Bold(s.words);
                break;
            case Proof.Form:
                for(int i=0;i<3;i++)
                {
                    s.icons[i]=stage.Ink(0,Resources.Load<Texture2D>("LibXray"),new Color(.26f,.16f,.44f,1));
                    var g=stage.Card("Item",cell[0],s.icons[i],s.root); g.transform.localPosition=At(95+162*i,246); g.transform.localScale=new(.160f,1,.160f);
                    s.cells[i]=g.GetComponent<MeshFilter>();
                }
                s.words=stage.Text3(s.root,At(256,400),new(.58f,.09f),.74f,dark,flat); Bold(s.words);
                break;
            case Proof.Cert:
                s.picture=stage.Ink(2,null,Color.white); a=At(34,426); b=At(294,124);
                stage.Card("Pet",stage.Sheet(new(a.x,.014f,a.z),new(b.x,.014f,a.z),new(b.x,.014f,b.z),new(a.x,.014f,b.z)),s.picture,s.root);
                s.words=stage.Text3(s.root,At(408,222),new(.24f,.12f),.84f,ink,flat); s.words.fontStyle=FontStyles.Bold;
                break;
        }
        Spot(s.root,Vector3.up*.02f,new(W*2+.03f,.05f,H*2+.03f),what);
        s.root.gameObject.SetActive(false);
        return s;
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
    /// 證件上的小字：粗、深，太長就自己縮小。
    static TMP_Text Bold(TMP_Text t) { t.fontStyle=FontStyles.Bold; t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=.5f; return t; }
    static bool Small(Proof p) => p is Proof.Tag or Proof.Form or Proof.Hour or Proof.Cert;
    Slip Of(Proof p) => slips.Find(s=>s.what==p);

    /// 第一班的檢查表，每教一樣就多一行。
    internal void Checklist(int count)
    {
        noteTo=count>=0?1:0; if(count<0) return;
        string[] all={"去的地方，機票一樣","照片，動物和毛色一樣","效期，比今天晚"};
        list.text="<size=90%><b>檢查表</b></size>";
        for(int i=0;i<count && i<3;i++) list.text+=$"\n<color={(i==count-1?"#C02828":"#5C3A20")}>{all[i]}</color>";
        if(count==0) list.text+="\n轉地球儀找到地標\n綠章蓋在護照圓圈裡";
        noteAge=0;
    }

    internal static string Date(int days) => DateTime.Today.AddDays(days).ToString("yyyy.MM.dd");

    internal void Put(Guest c,Texture portrait)
    {
        Clean();
        photo.SetTexture("_BaseMap",portrait);
        person.text=c.name; home.text=c.home; date.text=Date(c.expires);
        bool via=c.ticketVia>=0;
        flagCards[0].SetActive(!via); flagCards[1].SetActive(via); flagCards[2].SetActive(via); arrow.gameObject.SetActive(via);
        Texture2D N(int i) => Resources.Load<Texture2D>("LibNation"+i);
        if(via) { flags[1].SetTexture("_BaseMap",N(c.ticketVia)); flags[2].SetTexture("_BaseMap",N(c.ticket)); }
        else flags[0].SetTexture("_BaseMap",N(c.ticket));
        code.text=Atlas.nations[c.ticket].code; code.fontSize=via?1.05f:1.6f; code.transform.localPosition=new(via?.128f:.02f,.018f,via?-.138f:-.085f);

        foreach(var s in slips) s.used=false;
        if(c.tag>=0) { var s=Of(Proof.Tag); s.used=true; s.flag.SetTexture("_BaseMap",N(c.tag)); s.code.text=Atlas.nations[c.tag].code; s.words.text=c.name+"的行李"; }
        if(c.listed!=null)
        {
            var s=Of(Proof.Form); s.used=true; s.words.text="";
            for(int i=0;i<3;i++) { s.cells[i].sharedMesh=cell[c.listed[i]]; s.words.text+=(i>0?"・":"")+Atlas.itemName[c.listed[i]]; }
        }
        if(c.hour>0) { var s=Of(Proof.Hour); s.used=true; s.face.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibHour"+c.hour)); }
        if(c.cert>=0) { var s=Of(Proof.Cert); s.used=true; s.picture.SetTexture("_BaseMap",stage.Pet(c.cert)); s.words.text=Atlas.petName[c.cert]; }
        var on=slips.FindAll(s=>s.used);
        for(int i=0;i<on.Count;i++) { on[i].home=on.Count==1?new(.80f,.02f,-.205f):new(i==0?.485f:1.125f,.02f,-.165f); on[i].size=on.Count==1?1.18f:1; on[i].root.gameObject.SetActive(true); on[i].show=0; }
        foreach(var s in slips) if(!s.used) s.root.gameObject.SetActive(false);
        open=0; show=0; showTo=1; openTo=1;
        pass.gameObject.SetActive(true); ticket.gameObject.SetActive(!c.bookOnly);
    }

    internal void Group(Texture faces) { groupTo=faces?1:0; if(!faces) return; crowd.SetTexture("_BaseMap",faces); group.gameObject.SetActive(true); }

    internal void Return() { openTo=0; showTo=0; }
    internal void Hide()
    {
        openTo=open=showTo=show=0; groupTo=groupShow=0; Clean();
        pass.gameObject.SetActive(false); ticket.gameObject.SetActive(false); group.gameObject.SetActive(false);
        foreach(var s in slips) { s.root.gameObject.SetActive(false); s.show=0; }
    }
    void Clean() { foreach(var m in marks) Destroy(m); marks.Clear(); }

    /// 把印痕留在紙上。p 是世界座標。
    internal void Print(Proof on,Vector3 p,string mark,Color color,float size)
    {
        var parent=on switch { Proof.Ticket=>ticket, Proof.Photo=>left, Proof.Date=>left, _=>Small(on)?Of(on).root:pass };
        var g=stage.Card("Stamp",stage.Flat(size),stage.Ink(0,Resources.Load<Texture2D>(mark),color),parent);
        var q=parent.InverseTransformPoint(p);
        g.transform.localPosition=new(q.x,on==Proof.Ticket || Small(on)?.022f:.070f,q.z);
        g.transform.localRotation=Quaternion.Euler(0,UnityEngine.Random.Range(-9f,9f),0);
        marks.Add(g);
    }

    internal Vector3 Center(Proof p) => p switch
    {
        Proof.Photo=>left.TransformPoint(new(-.56f,.06f,.11f)), Proof.Date=>left.TransformPoint(new(-.40f,.06f,-.36f)),
        Proof.Ticket=>ticket.position, _=>Small(p)?Of(p).root.position:pass.TransformPoint(new(.4f,.06f,-.03f))
    };

    /// 測試用：現在攤在桌上的每張紙的四個角（世界座標）。
    internal IEnumerable<(string name,Vector3 corner)> Corners()
    {
        IEnumerable<(string,Vector3)> Of4(string n,Transform t,float w,float h,float x=0) { for(int i=0;i<4;i++) yield return (n,t.TransformPoint(new(x+(i%3==0?-w:w),.02f,i<2?-h:h))); }
        if(pass.gameObject.activeSelf) foreach(var c in Of4("護照",pass,.82f,.56f)) yield return c;
        if(ticket.gameObject.activeSelf) foreach(var c in Of4("機票",ticket,.60f,.257f)) yield return c;
        foreach(var s in slips) if(s.root.gameObject.activeSelf) foreach(var c in Of4(s.what.ToString(),s.root,.317f,.286f)) yield return c;
        if(group.gameObject.activeSelf) foreach(var c in Of4("團體照",group,1.36f,.61f)) yield return c;
        if(note.gameObject.activeSelf) foreach(var c in Of4("檢查表",note,.56f,.30f)) yield return c;
    }

    internal void Tick(float dt,bool red)
    {
        // 先滑進來再攤開，收回時相反。
        if(showTo>0) { show=Mathf.MoveTowards(show,1,dt*2.6f); if(show>.75f) open=Mathf.MoveTowards(open,openTo,dt*2.8f); }
        else { open=Mathf.MoveTowards(open,0,dt*4.5f); if(open<=0) show=Mathf.MoveTowards(show,0,dt*3.4f); }
        if(show<=0 && showTo<=0 && pass.gameObject.activeSelf) { pass.gameObject.SetActive(false); ticket.gameObject.SetActive(false); foreach(var t in slips) t.root.gameObject.SetActive(false); }
        float s=Mathf.SmoothStep(0,1,show), o=Mathf.SmoothStep(0,1,open);
        lift=Mathf.Lerp(lift,hover is Proof.Photo or Proof.Date or Proof.Passport?1:0,1-Mathf.Exp(-12*dt));
        ticketLift=Mathf.Lerp(ticketLift,hover==Proof.Ticket?1:0,1-Mathf.Exp(-12*dt));
        pass.localPosition=Vector3.Lerp(new(.30f,.45f,2.0f),passHome+new Vector3(Mathf.Lerp(-.4f,0,o),.035f*lift,0),s);
        pass.localRotation=Quaternion.Euler(-4*lift,Mathf.Lerp(24,0,s),0);
        left.localRotation=Quaternion.Euler(0,0,-179*(1-o));
        ticket.localPosition=Vector3.Lerp(new(.9f,.45f,2.0f),ticketHome+new Vector3(0,.03f*ticketLift,0),s);
        ticket.localRotation=Quaternion.Euler(-4*ticketLift,Mathf.Lerp(-30,3,s),0);
        for(int i=0;i<slips.Count;i++)
        {
            var c=slips[i]; if(!c.root.gameObject.activeSelf) continue;
            c.lift=Mathf.Lerp(c.lift,hover==c.what?1:0,1-Mathf.Exp(-12*dt));
            c.show=showTo>0?Mathf.MoveTowards(c.show,open>.3f?1:0,dt*2.8f):Mathf.MoveTowards(c.show,0,dt*4);
            float q=Mathf.SmoothStep(0,1,c.show);
            c.root.localPosition=Vector3.Lerp(new(c.home.x+.2f,.45f,2.0f),c.home+Vector3.up*.05f*c.lift,q);
            c.root.localRotation=Quaternion.Euler(-5*c.lift,Mathf.Lerp(-30,i%2==0?-1.5f:2,q),0);
            c.root.localScale=Vector3.one*c.size*(.9f+.1f*q)*(1+.06f*c.lift);
        }
        noteAge+=dt; noteShow=Mathf.MoveTowards(noteShow,noteTo,dt*3);
        float n=(1+.16f*Mathf.Sin(Mathf.Min(1,noteAge*1.6f)*Mathf.PI*3)*Mathf.Max(0,1-noteAge*1.2f))*Mathf.SmoothStep(0,1,noteShow);
        note.gameObject.SetActive(n>.01f); note.localScale=new(Mathf.Max(n,.01f),1,Mathf.Max(n,.01f));
        groupShow=Mathf.MoveTowards(groupShow,groupTo,dt*2.4f); float gs=Mathf.SmoothStep(0,1,groupShow);
        if(groupShow<=0 && groupTo<=0) { if(group.gameObject.activeSelf) group.gameObject.SetActive(false); }
        else group.localPosition=Vector3.Lerp(new(0,.8f,-1.9f),new(0,.05f,-.04f),gs);
        bool mark=red && hover is not (Proof.None or Proof.Passport or Proof.Bag or Proof.Person or Proof.Animal);
        outline.gameObject.SetActive(mark);
        if(!mark) return;
        outline.position=Center(hover)+transform.up*.03f;
        outline.localScale=hover switch { Proof.Photo=>new(.72f,1,.86f), Proof.Date=>new(1.1f,1,.56f), Proof.Ticket=>new(1.7f,1,.84f), _=>new Vector3(.95f,1,.85f)*Of(hover).size };
        frame.SetColor("_Color",new Color(.75f,.10f,.12f)*(.75f+.25f*Mathf.Sin(Time.time*9)));
    }
}
}
