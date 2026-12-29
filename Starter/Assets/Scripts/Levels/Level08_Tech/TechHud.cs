using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level08_Tech
{
/// 介面：左上五台機器人、準星與拔出環、建議出力方向的箭頭、現在是哪一極。共用 StageHud 的提示條、大字與淡出。
internal sealed class TechHud : MonoBehaviour
{
    internal StageHud hud;
    // 照遇到的順序排：阿推、衝衝、吊吊、轉轉、翻翻
    internal static readonly Kind[] Order={Kind.Push,Kind.Ram,Kind.Crane,Kind.Spin,Kind.Flip};
    readonly Image[] bots=new Image[5], ticks=new Image[30], plates=new Image[5];
    Image dot, arrow, cell, cellPlate, poleCard, wayCard, way;
    TMP_Text order, badge, pole, wayText;
    float arrowAlpha, polePop; int poleWas;
    static readonly Color ink=new(.06f,.07f,.14f,.82f), cream=new(1,.95f,.84f);

    internal void Build()
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(ink,cream,"");
        Keys(false);
        hud.shoutHeight=150;
        string[] who={"阿推","衝衝","吊吊","轉轉","翻翻"}; string[] icon={"LibBot0","LibBot2","LibBot3","LibBot1","LibBot4"};
        for(int i=0;i<5;i++)
        {
            plates[i]=hud.Picture("LibCard",null,new(0,1),new(58+i*76,-50),new(68,80),ink);
            plates[i].gameObject.SetActive(!Drill.On); bots[i]=hud.Picture(icon[i],plates[i].transform,Vector2.one*.5f,new(0,9),new(46,46),Color.white);
            hud.Text(who[i],plates[i].transform,Vector2.one*.5f,new(0,-26),new(68,20),14,cream);
        }
        badge=hud.Text("",null,new(0,1),new(150,-104),new(260,22),14,cream,TextAlignmentOptions.Left);
        StageHud.Drop(badge,2);
        for(int i=0;i<ticks.Length;i++)
        {
            float a=(90-360f*i/ticks.Length)*Mathf.Deg2Rad;
            ticks[i]=hud.Picture("LibCard",null,Vector2.one*.5f,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*30,new(4,9),Color.white,a*Mathf.Rad2Deg-90);
        }
        dot=hud.Picture("LibCard",null,Vector2.one*.5f,Vector2.zero,new(7,7),Color.white);
        arrow=hud.Picture("LibPull",null,Vector2.one*.5f,Vector2.zero,new(46,46),Color.clear);
        order=hud.Text("",null,Vector2.one*.5f,new(0,-96),new(300,30),20,Color.white);
        StageHud.Drop(order,2);
        cellPlate=hud.Picture("LibCard",null,Vector2.one*.5f,new(46,-40),new(30,38),new(0,0,0,0));
        cell=hud.Picture("LibCell",cellPlate.transform,Vector2.one*.5f,Vector2.zero,new(30,30),Color.clear);
        // 左下角的極性牌：和手上磁鐵同色，換極時彈一下
        poleCard=hud.Picture("LibCard",null,new(0,0),new(76,92),new(84,84),Color.clear);
        pole=hud.Text("",poleCard.transform,Vector2.one*.5f,new(0,6),new(84,60),46,cream); pole.fontStyle=FontStyles.Bold;
        poleHint=hud.Text("",poleCard.transform,Vector2.one*.5f,new(0,-29),new(84,20),13,cream);
        // 準星下面先預告：按下去會吸還是會推
        wayCard=hud.Picture("LibCard",null,Vector2.one*.5f,new(0,-52),new(66,30),Color.clear);
        way=hud.Picture("LibPull",wayCard.transform,Vector2.one*.5f,new(-15,0),new(22,22),Color.clear);
        wayText=hud.Text("",wayCard.transform,Vector2.one*.5f,new(13,0),new(34,26),18,cream);
        if(Thumbs.On) Roomy();
    }
    /// 觸控：左上讓給暫停鍵，提示排到機器人牌子下面；極性牌就是「換極」鍵的樣子，放在右手拇指旁邊。
    void Roomy()
    {
        var e=Thumbs.Edge; hud.tipTop=true; hud.tipDrop=122; for(int i=0;i<5;i++) { plates[i].rectTransform.anchoredPosition=new(e.x+142+i*76,-50); foreach(var t in plates[i].GetComponentsInChildren<TMP_Text>()) t.fontSize=18; }
        var p=poleCard.rectTransform; p.anchorMin=p.anchorMax=new(1,0); p.anchoredPosition=new(-e.z-Flip.x,e.y+Flip.y); p.sizeDelta=new(112,112); pole.rectTransform.anchoredPosition=new(0,14); poleHint.rectTransform.anchoredPosition=new(0,-32); poleHint.fontSize=22; poleHint.rectTransform.sizeDelta=new(110,28); badge.fontSize=20; badge.rectTransform.anchoredPosition=new(e.x+240,-112);
        wayCard.rectTransform.localScale=Vector3.one*1.3f; wayCard.rectTransform.anchoredPosition=new(0,-60);
    }
    internal static readonly Vector2 Flip=new(296,104);
    TMP_Text poleHint, keys;
    internal void Keys(bool flip)
    {
        if(!keys) foreach(var t in GetComponentsInChildren<TMP_Text>()) if(t.rectTransform.anchoredPosition==new Vector2(0,20)) keys=t;
        if(keys) keys.text=Thumbs.On?"":"WASD 移動　滑鼠瞄準　按住左鍵 磁束　"+(flip?"右鍵 換極　":"")+"空白鍵 閃身／猛拽　R 重來這段　Esc 暫停";
    }

    /// state: 0 紫霧, 1 已停機, 2 修好。active 是目前要處理的那台。
    internal void Bots(System.Func<Kind,int> state,Kind? active,float dt)
    {
        for(int i=0;i<5;i++)
        {
            int s=state(Order[i]); bots[i].color=s==2?new Color(.45f,1,.92f):s==1?new Color(.62f,.62f,.70f):new Color(.85f,.45f,1);
            float k=active==Order[i]&&s<2?1.06f+.05f*Mathf.Sin(Time.time*6):1;
            plates[i].rectTransform.localScale=Vector3.Lerp(plates[i].rectTransform.localScale,Vector3.one*k,1-Mathf.Exp(-10*dt));
            plates[i].color=s==2?new Color(.05f,.20f,.22f,.85f):ink;
        }
    }

    internal void Pole(bool known,int p,float dt)
    {
        if(p!=poleWas) { poleWas=p; polePop=1; } polePop=Mathf.MoveTowards(polePop,0,dt*4);
        poleCard.color=known?(p==0?new Color(.80f,.16f,.12f,.95f):new Color(.12f,.28f,.80f,.95f)):Color.clear; pole.text=known?p==0?"N":"S":""; poleHint.text=known?Thumbs.Say("右鍵換極","換極"):""; poleCard.rectTransform.localScale=Vector3.one*(1+.35f*polePop);
    }

    /// way: 0 沒有、1 吸、-1 推。
    internal void Aim(int w,bool hot,Color tint)
    {
        wayCard.color=w==0?Color.clear:ink; Color c=w>0?new Color(.45f,1,.62f):new Color(1,.70f,.34f); way.color=w==0?Color.clear:c; way.rectTransform.localRotation=Quaternion.Euler(0,0,w>0?180:0); wayText.text=w==0?"":w>0?"吸":"推"; wayText.color=c;
        dot.color=hot?new Color(1,.84f,.40f):tint; dot.rectTransform.sizeDelta=Vector2.one*(hot?10:7);
    }

    internal void Tug(bool hooked,float progress,int notch,float pullAngle,float pullGood,string verb,int carry,float dt)
    {
        for(int i=0;i<ticks.Length;i++)
        {
            ticks[i].enabled=hooked; bool mark=i%10==0; float f=(float)i/ticks.Length;
            ticks[i].color=f<progress?(f<notch/3f?new Color(.55f,1,.85f):new Color(1,.85f,.40f)):mark?new Color(1,1,1,.55f):new Color(1,1,1,.22f);
            ticks[i].rectTransform.sizeDelta=mark?new(5,13):new(4,9);
        }
        arrowAlpha=Mathf.MoveTowards(arrowAlpha,hooked&&verb!=""?1:0,dt*6); bool flip=verb.StartsWith("換極");
        var r=arrow.rectTransform; var to=new Vector2(Mathf.Sin(pullAngle*Mathf.Deg2Rad),Mathf.Cos(pullAngle*Mathf.Deg2Rad));
        r.anchoredPosition=to*70; r.localRotation=Quaternion.Euler(0,0,-pullAngle);
        Color ac=flip?new Color(1,.35f,.9f):verb=="放鬆"?new Color(1,.62f,.25f):verb=="猛拽！"?new Color(1,.92f,.4f):Color.Lerp(Color.white,new Color(.45f,1,.6f),pullGood);
        ac.a=arrowAlpha*(.65f+.35f*Mathf.Sin(Time.time*10)); arrow.color=flip?Color.clear:ac; r.localScale=Vector3.one*(1+.15f*pullGood);
        order.text=verb; order.color=new Color(ac.r,ac.g,ac.b,arrowAlpha); order.fontSize=flip?Thumbs.Pick(30,34):Thumbs.Pick(20,28); order.rectTransform.anchoredPosition=flip?new(0,-84):to*112;
        cell.color=carry==0?Color.clear:carry==1?new Color(.8f,.45f,1):new Color(1,.82f,.32f); cellPlate.color=carry==0?Color.clear:ink;
        hud.Tick(dt);
    }

    internal void Badge(string text) => badge.text=text;
}
}
