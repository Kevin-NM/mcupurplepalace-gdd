using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level01_Info
{
/// 編輯室的介面：左上是第幾頁，右上是現在成立的規則（用小字塊排出來），下面是提示與按鍵。中間全部留給稿紙。
internal sealed class WordHud : MonoBehaviour
{
    internal static readonly Color Paper=new(1,.98f,.92f,.97f), Ink=new(.15f,.17f,.27f), Soft=new(.40f,.46f,.52f), Teal=new(.05f,.46f,.46f), Red=new(.82f,.18f,.15f);
    internal StageHud hud;
    Image page, rules, lost, bubble, titlePlate, titleEdge; TMP_Text pageHead, pageName, pageSteps, rulesHead, lostText, lostKeys, bubbleText, titleText, titleBody;
    readonly Sprite[] tiles=new Sprite[9]; readonly List<Image> dots=new(); readonly List<(RectTransform row,Image[] cells,float[] pop)> rows=new(); readonly List<string> shown=new();
    internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new();
    float titleAge=9, titleLife=1, age, bubbleLeft, lostPop; bool playing, isLost;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(new Color(1,.98f,.92f,.97f),Ink,controls); hud.shoutHeight=150;
        var R=transform; var mid=Vector2.one*.5f;
        var strip=hud.Picture("LibCard",R,new(.5f,0),new(0,20),new(640,25),new Color(.08f,.16f,.20f,.66f)); strip.transform.SetSiblingIndex(1); strip.enabled=!Thumbs.On;
        var atlas=Resources.Load<Texture2D>("LibWordChip"); float s=atlas.width/3f;
        for(int k=0;k<9;k++) tiles[k]=Sprite.Create(atlas,new Rect(k%3*s+3,atlas.height-(k/3+1)*s+3,s-6,s-6),mid,100,0,SpriteMeshType.FullRect);
        page=hud.Picture("LibCard",R,new(0,1),Thumbs.On?new(Thumbs.Edge.x+232,-62):new(126,-58),new(228,92),Paper); page.rectTransform.localScale=Vector3.one*Thumbs.Pick(1,1.12f);
        pageHead=hud.Text("",page.transform,new(.5f,1),new(0,-17),new(204,18),13,Soft); pageName=hud.Text("",page.transform,mid,new(0,3),new(204,30),21,Ink); pageName.fontStyle=FontStyles.Bold; pageSteps=hud.Text("",page.transform,new(1,0),new(-52,17),new(84,18),13,Soft,TextAlignmentOptions.Right);
        for(int i=0;i<6;i++) dots.Add(hud.Picture("LibCard",page.transform,new(0,0),new(26+i*16,17),new(10,10),Soft));
        rules=hud.Picture("LibCard",R,new(1,1),new(-84,-100),new(136,180),Paper); rulesHead=hud.Text("現在的規則",rules.transform,new(.5f,1),new(0,-16),new(120,18),13,Soft);
        for(int i=0;i<7;i++)
        {
            var row=new GameObject("Rule",typeof(RectTransform)).GetComponent<RectTransform>(); row.SetParent(rules.transform,false); row.anchorMin=row.anchorMax=new(.5f,1); row.sizeDelta=new(108,30); var c=new Image[3];
            for(int k=0;k<3;k++) { c[k]=new GameObject("Tile",typeof(RectTransform)).AddComponent<Image>(); var r=c[k].rectTransform; r.SetParent(row,false); r.sizeDelta=new(30,30); r.anchoredPosition=new((k-1)*34,0); c[k].raycastTarget=false; }
            rows.Add((row,c,new float[1])); row.gameObject.SetActive(false);
        }
        lost=hud.Picture("LibCard",R,new(.5f,0),new(0,68),new(400,62),Red); lostText=hud.Text("現在沒有人是「我」",lost.transform,mid,new(0,11),new(370,26),19,Color.white); lostText.fontStyle=FontStyles.Bold; lostKeys=hud.Text(Thumbs.Say("按 Z 退一步，或按 R 整頁重來","按「退一步」，或按「重來」整頁重來"),lost.transform,mid,new(0,-13),new(370,22),15,new Color(1,.93f,.86f));
        bubble=hud.Picture("LibCard",R,mid,Vector2.zero,new(260,64),Paper); bubbleText=hud.Text("",bubble.transform,mid,new(0,1),new(230,54),16,Ink); bubbleText.enableWordWrapping=true;
        titleEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(572,112),Teal); titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(560,100),new Color(1,.98f,.92f,1));
        titleText=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-32),new(520,42),28,Teal); titleText.fontStyle=FontStyles.Bold; titleBody=hud.Text("",titlePlate.transform,new(.5f,0),new(0,26),new(520,28),17,Ink);
        foreach(var t in new[]{pageHead,pageName,pageSteps,rulesHead,lostText,lostKeys,titleText,titleBody}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.6f; t.enableWordWrapping=false; }
        void Box(string n,TMP_Text t,Image plate) => boxes.Add((n,t,plate.rectTransform));
        Box("頁數",pageHead,page); Box("題名",pageName,page); Box("步數",pageSteps,page); Box("規則",rulesHead,rules); Box("沒有我",lostText,lost); Box("沒有我的按鍵",lostKeys,lost); Box("對話",bubbleText,bubble); Box("標題",titleText,titlePlate); Box("標題內文",titleBody,titlePlate);
        lost.gameObject.SetActive(false); bubble.gameObject.SetActive(false); Show(false); Play(false);
    }
    void Show(bool on) { titlePlate.gameObject.SetActive(on); titleEdge.gameObject.SetActive(on); }
    internal void Play(bool on) { playing=on; page.gameObject.SetActive(on); rules.gameObject.SetActive(on); if(!on) { Lost(false); bubbleLeft=0; bubble.gameObject.SetActive(false); hud.Say(""); } }

    internal void Page(int n,WordPuzzle z,int steps)
    {
        pageHead.text=$"語法改寫室　第 {n+1}/6 頁"; pageName.text=z.title; pageSteps.text=steps+" 步";
        for(int i=0;i<6;i++) dots[i].color=i<n?Teal:i==n?new Color(.98f,.66f,.16f):new Color(.80f,.80f,.76f);
    }

    /// 同一條規則寫了兩次只列一次；新出現的那條跳一下。
    internal void Rules(IReadOnlyList<Sentence> list)
    {
        var now=new List<string>(); int k=0;
        foreach(var s in list)
        {
            if(now.Contains(s.Text) || k>=rows.Count) continue; var (row,cells,pop)=rows[k]; now.Add(s.Text); row.gameObject.SetActive(true); row.anchoredPosition=new(0,-46-k*35);
            cells[0].sprite=tiles[s.noun]; cells[1].sprite=tiles[4]; cells[2].sprite=tiles[5+WordRules.Index(s.power)]; if(!shown.Contains(s.Text)) pop[0]=1; k++;
        }
        int used=k; for(;k<rows.Count;k++) rows[k].row.gameObject.SetActive(false);
        float h=used==0?64:34+used*35; rules.rectTransform.sizeDelta=new(136,h); float big=Thumbs.Pick(1,1.3f); rules.rectTransform.localScale=Vector3.one*big; rules.rectTransform.anchoredPosition=new(-84*big-Thumbs.Edge.z,(-12-h*.5f)*big); rulesHead.text=used==0?"沒有規則":"現在的規則"; shown.Clear(); shown.AddRange(now);
    }
    internal int RuleRows { get { int n=0; foreach(var r in rows) if(r.row.gameObject.activeSelf) n++; return n; } }

    internal void Lost(bool on) { if(on && !isLost) lostPop=1; isLost=on; lost.gameObject.SetActive(on); if(on) hud.Say(""); }
    internal bool IsLost => lost.gameObject.activeSelf;
    internal string Bubbled => bubble.gameObject.activeSelf?bubbleText.text:"";

    internal void Bubble(string text,float seconds)
    {
        bubbleText.text=text; bubbleLeft=seconds; bubble.gameObject.SetActive(true); float w=Mathf.Clamp(bubbleText.GetPreferredValues(text,2000,54).x,100,192); var p=bubbleText.GetPreferredValues(text,w+2,400); bubbleText.rectTransform.sizeDelta=new(w+4,p.y+4); bubble.rectTransform.sizeDelta=new(w+32,p.y+24);
    }
    internal void Hush() { bubbleLeft=0; bubble.gameObject.SetActive(false); }

    internal void Title(string head,string body,Color accent,float seconds)
    {
        titleText.text=head; titleText.color=accent; titleEdge.color=accent; titleBody.text=body; float w=Mathf.Clamp(Mathf.Max(titleText.GetPreferredValues(head,1200,42).x,titleBody.GetPreferredValues(body,1200,28).x)+80,360,820);
        titlePlate.rectTransform.sizeDelta=new(w,100); titleEdge.rectTransform.sizeDelta=new(w+12,112); titleText.rectTransform.sizeDelta=new(w-40,42); titleBody.rectTransform.sizeDelta=new(w-40,28); titleAge=0; titleLife=seconds; Show(true);
    }
    internal void Untitle() { titleLife=Mathf.Min(titleLife,titleAge+.2f); }

    /// speaker 是「我」頭頂的畫面座標（像素）。
    internal void Tick(float dt,Vector2 speaker)
    {
        hud.Tick(dt); age+=dt; titleAge+=dt;
        foreach(var (row,cells,pop) in rows) { pop[0]=Mathf.MoveTowards(pop[0],0,dt*2.6f); row.localScale=Vector3.one*(1+.22f*pop[0]*Mathf.Abs(Mathf.Cos(pop[0]*9))); foreach(var c in cells) c.color=Color.Lerp(Color.white,new Color(.55f,1,.95f),pop[0]*.6f); }
        lostPop=Mathf.MoveTowards(lostPop,0,dt*2.4f); if(isLost) lost.rectTransform.localScale=Vector3.one*(1+.12f*lostPop+.012f*Mathf.Sin(age*4));
        if(bubbleLeft>0)
        {
            bubbleLeft-=dt; if(bubbleLeft<=0) bubble.gameObject.SetActive(false);
            var size=((RectTransform)transform).rect.size; float big=Thumbs.Pick(1,1.35f); bubble.rectTransform.localScale=Vector3.one*big; var b=bubble.rectTransform.sizeDelta*big; var p=new Vector2((speaker.x/Screen.width-.5f)*size.x,(speaker.y/Screen.height-.5f)*size.y+b.y*.5f+8);
            p.x=Mathf.Clamp(p.x,-size.x*.5f+b.x*.5f+10,size.x*.5f-b.x*.5f-12); float roof=playing?size.y*.5f-24-rules.rectTransform.sizeDelta.y*Thumbs.Pick(1,1.3f)-b.y*.5f:size.y*.5f-b.y*.5f-12; p.y=Mathf.Clamp(p.y,-size.y*.5f+110,Mathf.Max(-size.y*.5f+110,roof)); bubble.rectTransform.anchoredPosition=p;
        }
        float a=Mathf.Clamp01(Mathf.Min(titleAge*6,(titleLife-titleAge)*4)); if(titleAge>titleLife && titlePlate.gameObject.activeSelf) Show(false);
        titlePlate.rectTransform.localScale=titleEdge.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Exp(-titleAge*10)); titleText.alpha=titleBody.alpha=a; var q=titlePlate.color; q.a=a; titlePlate.color=q; q=titleEdge.color; q.a=a; titleEdge.color=q;
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue; t.ForceMeshUpdate(); var b=t.textBounds; var r=plate.rect; r.xMin+=4; r.xMax-=4; r.yMin+=3; r.yMax-=3;
            foreach(var corner in new[]{b.min,b.max}) { var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner)); if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; } }
        }
        var plates=new List<(string,Image)>{("頁數卡",page),("規則卡",rules),("沒有我",lost),("對話",bubble),("標題",titlePlate)}; plates.RemoveAll(p=>!p.Item2.gameObject.activeInHierarchy);
        for(int i=0;i<plates.Count;i++) for(int j=i+1;j<plates.Count;j++) if(Rect(plates[i].Item2).Overlaps(Rect(plates[j].Item2))) bad.Add(plates[i].Item1+"蓋到"+plates[j].Item1);
        return bad;
    }
    static Rect Rect(Image i) { var c=new Vector3[4]; i.rectTransform.GetWorldCorners(c); return new Rect(c[0].x,c[0].y,c[2].x-c[0].x,c[2].y-c[0].y); }
    void OnDestroy() { foreach(var s in tiles) if(s) Destroy(s); }
}
}
