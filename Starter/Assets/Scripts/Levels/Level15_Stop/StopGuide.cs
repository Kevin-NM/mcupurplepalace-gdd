using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level15_Stop
{
/// 「跟著點」提示：聽不出拍子也能看著按。兩顆鍵外面有往內收的圈，收到底就是該按的那一下；幽靈車打叉。上面一小條預告接下來六拍。
/// 只看正在跑的車和 beat（已經扣掉聲音的延遲，和判定同一個），自己不記任何進度，所以暫停、重來一班車之後都對得上。
internal sealed class StopGuide : MonoBehaviour
{
    /// 記住的選擇，第一次玩預設開。
    internal static bool On { get => PlayerPrefs.GetInt(StopTuner.Slot+"Guide",1)==1; set { PlayerPrefs.SetInt(StopTuner.Slot+"Guide",value?1:0); PlayerPrefs.Save(); } }
    internal static string Word => "提示"+(On?"開":"關");

    internal const float Lead=2, Far=1.15f, Late=.35f;       // 圈提早幾拍出現、從多大開始、過了多久才完全消失（拍）
    const float Reel=78, Now=-218, Ahead=6;                   // 預告：一拍多寬、「現在」在哪裡、看得到幾拍
    static readonly Color Wave=new(1,.60f,.12f), Tap=new(.30f,1,.62f), No=new(1,.36f,.34f), Dark=new(.12f,.05f,.08f,.86f);
    static readonly Vector2 Mid=Vector2.one*.5f;

    /// 一邊一組：鍵的位置、圈、叉。
    sealed class Side { internal RectTransform root; internal Image pad, icon, cross, stop, glow, burst; internal readonly Image[] rings=new Image[4], rims=new Image[4]; internal readonly float[] size=new float[4]; internal int used; internal float hit, after=9; }
    sealed class Mark { internal Image plate, icon; internal TMP_Text text; internal int look=-1; }
    readonly Side[] sides={new(),new()}; readonly List<Mark> marks=new(); StageHud hud; RectTransform strip; Image gate; CanvasGroup group; Texture2D[] paints; Sprite hoop, band, rim, disc; float span;
    internal bool Holding { get; private set; }               // 正在打叉：這班不能按

    internal void Build(StageHud hud)
    {
        this.hud=hud; var canvas=gameObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=Thumbs.On?810:490;       // 觸控的鍵在 800，叉要蓋在鍵上面
        var s=gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution=new(1280,720); s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand; group=gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts=group.interactable=false;
        Paint(); span=Thumbs.On?204:112;
        for(int i=0;i<2;i++)
        {
            var a=sides[i]; a.root=new GameObject(i==0?"Wave side":"Tap side",typeof(RectTransform)).GetComponent<RectTransform>(); a.root.SetParent(transform,false); a.root.sizeDelta=Vector2.one*span;
            if(!Thumbs.On) { a.pad=hud.Picture("LibCard",a.root,Mid,Vector2.zero,Vector2.one*span,Dark); a.pad.sprite=hoop; a.pad.type=Image.Type.Simple; a.pad.color=new(1,.95f,.83f,.55f); a.icon=hud.Picture(i==0?"LibMouseL":"LibMouseR",a.root,Mid,Vector2.zero,Vector2.one*(span*.78f),Color.white); }
            a.glow=Round(a.root,disc,span,Color.clear); a.burst=Round(a.root,band,span,Color.clear);
            for(int k=0;k<4;k++) { var r=a.rings[k]=Round(a.root,rim,span,Color.white); a.rims[k]=Round(r.rectTransform,band,span,i==0?Wave:Tap); r.gameObject.SetActive(false); }
            a.stop=Round(a.root,band,span*1.06f,No); a.cross=hud.Picture("LibCross",a.root,Mid,Vector2.zero,Vector2.one*(span*.95f),new(No.r,No.g,No.b,Thumbs.On?.40f:.92f));
        }
        var plate=hud.Picture("LibCard",transform,new(.5f,1),new(0,-92),new(560,58),Dark); strip=plate.rectTransform; plate.gameObject.AddComponent<RectMask2D>();
        gate=hud.Picture("LibCard",strip,Mid,new(Now,0),Vector2.one*50,new(1,.95f,.83f,.95f)); gate.sprite=hoop; gate.type=Image.Type.Simple;
        for(int i=0;i<16;i++) { var m=new Mark{plate=hud.Picture("LibCard",strip,Mid,Vector2.zero,new(36,36),Color.white)}; m.icon=hud.Picture("LibMouseL",m.plate.transform,Mid,Vector2.zero,new(46,46),Color.white); m.text=hud.Text("",m.plate.transform,Mid,new(0,1),new(120,32),20,new(.20f,.10f,.11f)); m.text.fontStyle=FontStyles.Bold; m.text.enableWordWrapping=false; m.plate.gameObject.SetActive(false); marks.Add(m); }
        Show(false);
    }
    Image Round(RectTransform on,Sprite sprite,float size,Color color) { var i=hud.Picture("LibCard",on,Mid,Vector2.zero,Vector2.one*size,color); i.sprite=sprite; i.type=Image.Type.Simple; return i; }
    /// 圈分兩層：下面一圈寬的深色，上面一圈細一點的顏色。橘色的地磚、夜裡的馬路和發亮的販賣機上都要一眼看得到。
    void Paint()
    {
        const int n=256; var made=new List<Texture2D>(); Sprite Draw(System.Func<float,float> inside,Color32 ink)
        {
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp}; var c=new Color32[n*n]; for(int y=0;y<n;y++) for(int x=0;x<n;x++) { float dx=(x+.5f)/n*2-1, dy=(y+.5f)/n*2-1; ink.a=(byte)(255*Mathf.Clamp01(inside(Mathf.Sqrt(dx*dx+dy*dy))*n*.5f)); c[y*n+x]=ink; }
            t.SetPixels32(c); t.Apply(true,true); made.Add(t); return Sprite.Create(t,new Rect(0,0,n,n),Mid,100,0,SpriteMeshType.FullRect);
        }
        var white=new Color32(255,255,255,255); hoop=Draw(r=>.03f-Mathf.Abs(r-.93f),white); band=Draw(r=>.062f-Mathf.Abs(r-.885f),white); rim=Draw(r=>.108f-Mathf.Abs(r-.885f),new Color32(44,14,34,255)); disc=Draw(r=>.98f-r,white); paints=made.ToArray();
    }

    internal void Show(bool on) { if(gameObject.activeSelf!=on) gameObject.SetActive(on); if(!on) { Holding=false; foreach(var a in sides) { a.used=0; a.after=9; } } }
    /// 兩顆鍵在畫面上的位置：觸控時就是那兩顆大鍵，電腦上放在小熊兩邊的地上。
    void Place()
    {
        var edge=Thumbs.Edge; for(int i=0;i<2;i++) { var r=sides[i].root; r.anchorMin=r.anchorMax=Thumbs.On?new(i,0):new(.5f,0); r.anchoredPosition=Thumbs.On?(i==0?new(edge.x+138,edge.y+150):new(-edge.z-138,edge.y+150)):new(i==0?-400:400,92); }
        strip.anchoredPosition=new(0,-92-edge.w);
    }

    /// reel：要不要畫上面那條預告。練習時教學卡已經畫了八拍，只留圈。
    internal void Tick(IReadOnlyList<BusRun> live,double beat,bool reel,float dt)
    {
        Place(); foreach(var a in sides) { a.used=0; a.hit=Mathf.MoveTowards(a.hit,0,dt*5); a.after+=dt; } Holding=false; bool demo=false; int used=0; strip.gameObject.SetActive(reel);
        foreach(var r in live)
        {
            double b=beat-r.at;
            if(r.Hold && !r.caught && b>=-.4 && b<3.9) { Holding=true; demo|=r.demo; }
            if(reel && r.Hold) Put(ref used,(r.waves.Count>0?r.waves[0].beat:r.at+3)-beat,2);
            foreach(var n in r.Notes)
            {
                double left=n.beat-beat; var a=sides[n.what==Press.Wave?0:1];
                if(left<=0 && left>-.12 && n.grade is not (Grade.Miss or Grade.Skipped) && a.after>.12f) { a.hit=1; a.after=(float)-left*.5f; }       // 該按的那一刻：不管有沒有按到，鍵都亮一下
                if(reel && !n.Done) Put(ref used,left,n.what==Press.Wave?0:1);
                if(n.Done || left>Lead || left<-Late || a.used>=4) continue;
                float size=1+Far*Mathf.Max(0,(float)left)/Lead; int k=a.used++; a.size[k]=size; var ring=a.rings[k]; ring.rectTransform.localScale=Vector3.one*size;
                // 快到的時候變亮；到了以後停在鍵上慢慢淡掉
                float near=Mathf.Clamp01(1-Mathf.Abs((float)left)/.35f), alpha=left<0?1+(float)left/Late:Mathf.Clamp01((Lead-(float)left)*5+.3f); if(r.demo) alpha*=.55f; var c=Color.Lerp(n.what==Press.Wave?Wave:Tap,Color.white,near*.35f); c.a=alpha; a.rims[k].color=c; ring.color=new(1,1,1,alpha*.92f);
            }
        }
        foreach(var a in sides)
        {
            for(int k=0;k<4;k++) if(a.rings[k].gameObject.activeSelf!=k<a.used) a.rings[k].gameObject.SetActive(k<a.used);
            a.cross.gameObject.SetActive(Holding); a.stop.gameObject.SetActive(Holding); if(Holding) { float p=1+.05f*Beat.Pulse(beat); a.cross.rectTransform.localScale=a.stop.rectTransform.localScale=Vector3.one*p; var c=a.cross.color; c.a=(Thumbs.On?.40f:.92f)*(demo?.6f:1); a.cross.color=c; }
            // 收到底的一閃：鍵整顆亮起來，再往外散開一圈
            float f=Mathf.Clamp01(a.after/.26f), q=1-f; var ink=a==sides[0]?Wave:Tap; bool lit=q>0; a.glow.gameObject.SetActive(lit); a.burst.gameObject.SetActive(lit); if(lit) { var c=Color.Lerp(Color.white,ink,f*.6f); c.a=.72f*q*q; a.glow.color=c; c=Color.Lerp(Color.white,ink,f); c.a=q; a.burst.color=c; a.burst.rectTransform.localScale=Vector3.one*(1+.42f*(1-q*q)); }
            if(a.icon) { a.icon.rectTransform.localScale=Vector3.one*(1+.10f*a.hit); a.icon.color=Holding?new(.62f,.55f,.60f):Color.white; }
        }
        gate.rectTransform.localScale=Vector3.one*(1+.08f*Beat.Pulse(beat)); for(int i=0;i<marks.Count;i++) if(marks[i].plate.gameObject.activeSelf!=i<used) marks[i].plate.gameObject.SetActive(i<used);
    }
    /// 預告裡的一格。look：0 招手、1 嗶卡、2 別按。
    void Put(ref int used,double left,int look)
    {
        if(left>Ahead+.6 || left<(look==2?-.9:-.3) || used>=marks.Count) return; var m=marks[used++]; m.plate.rectTransform.anchoredPosition=new(Now+Reel*(float)left,0); if(m.look==look) return; m.look=look;
        bool no=look==2, mouse=!no && !Thumbs.On; m.icon.gameObject.SetActive(mouse); if(mouse) m.icon.sprite=hud.Icon(look==0?"LibMouseL":"LibMouseR"); m.text.text=no?"別按":mouse?"":look==0?"招":"嗶";
        m.plate.rectTransform.sizeDelta=no?new(118,40):new(36,40); m.plate.color=no?No:look==0?Wave:Tap; m.text.color=no?Color.white:new(.20f,.10f,.11f);
    }

    void OnDestroy() { foreach(var s in new[]{hoop,band,rim,disc}) if(s) Destroy(s); if(paints!=null) foreach(var t in paints) Destroy(t); }

    // ---------------------------------------------------------------- 測試用：畫面上現在看得到的東西
    /// 每個圈在哪一邊、有多大（1 就是收到底）。
    internal IEnumerable<(bool right,float size)> Rings { get { if(gameObject.activeInHierarchy) for(int i=0;i<2;i++) for(int k=0;k<sides[i].used;k++) yield return (i==1,sides[i].rings[k].rectTransform.localScale.x); } }
    internal Vector2 Pad(bool right) => RectTransformUtility.WorldToScreenPoint(null,sides[right?1:0].root.position);
    internal bool Reeling => strip.gameObject.activeInHierarchy;
}
}
