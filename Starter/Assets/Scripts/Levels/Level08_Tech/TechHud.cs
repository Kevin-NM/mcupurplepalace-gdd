using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level08_Tech
{
/// 介面：左上三台機器人、準星與拔出環、建議出力方向的箭頭。共用 StageHud 的提示條、大字與淡出。
internal sealed class TechHud : MonoBehaviour
{
    internal StageHud hud;
    readonly Image[] bots=new Image[3], ticks=new Image[30], plates=new Image[3];
    readonly TMP_Text[] names=new TMP_Text[3];
    Image dot, arrow, cell, cellPlate;
    TMP_Text order, badge;
    float arrowAlpha;
    static readonly Color ink=new(.06f,.07f,.14f,.82f), cream=new(1,.95f,.84f);

    internal void Build()
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(ink,cream,"WASD 移動　滑鼠瞄準　按住左鍵 磁束　拉扯時往箭頭方向走　空白鍵 閃身／猛拽　R 重來　Esc 返校");
        hud.shoutHeight=150;
        string[] who={"阿推","轉轉","衝衝"};
        for(int i=0;i<3;i++)
        {
            plates[i]=hud.Picture("LibCard",null,new(0,1),new(58+i*78,-50),new(68,80),ink);
            bots[i]=hud.Picture("LibBot"+i,plates[i].transform,Vector2.one*.5f,new(0,9),new(46,46),Color.white);
            names[i]=hud.Text(who[i],plates[i].transform,Vector2.one*.5f,new(0,-26),new(68,20),14,cream);
        }
        badge=hud.Text("",null,new(0,1),new(136,-104),new(240,22),14,cream);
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
        cellPlate=hud.Picture("LibCard",null,Vector2.one*.5f,new(40,-34),new(30,38),new(0,0,0,0));
        cell=hud.Picture("LibCell",cellPlate.transform,Vector2.one*.5f,Vector2.zero,new(30,30),Color.clear);
    }

    /// state: 0 紫霧, 1 已停機, 2 修好。active 是目前要處理的那台。
    internal void Show(int[] state,int active,bool hooked,float progress,int notch,float pullAngle,float pullGood,string verb,int carry,bool aim,float dt)
    {
        float t=Time.time;
        for(int i=0;i<3;i++)
        {
            var c=state[i]==2?new Color(.45f,1,.92f):state[i]==1?new Color(.62f,.62f,.70f):new Color(.85f,.45f,1);
            bots[i].color=c;
            float k=i==active&&state[i]<2?1.06f+.05f*Mathf.Sin(t*6):1;
            plates[i].rectTransform.localScale=Vector3.Lerp(plates[i].rectTransform.localScale,Vector3.one*k,1-Mathf.Exp(-10*dt));
            plates[i].color=state[i]==2?new Color(.05f,.20f,.22f,.85f):ink;
        }
        for(int i=0;i<ticks.Length;i++)
        {
            ticks[i].enabled=hooked;
            bool mark=i%10==0;
            float f=(float)i/ticks.Length;
            ticks[i].color=f<progress?(f<notch/3f?new Color(.55f,1,.85f):new Color(1,.85f,.40f)):mark?new Color(1,1,1,.55f):new Color(1,1,1,.22f);
            ticks[i].rectTransform.sizeDelta=mark?new(5,13):new(4,9);
        }
        dot.color=aim?new Color(1,.84f,.40f):new Color(1,1,1,.6f);
        dot.rectTransform.sizeDelta=Vector2.one*(aim?10:7);
        arrowAlpha=Mathf.MoveTowards(arrowAlpha,hooked&&verb!=""?1:0,dt*6);
        var r=arrow.rectTransform;
        r.anchoredPosition=new Vector2(Mathf.Sin(pullAngle*Mathf.Deg2Rad),Mathf.Cos(pullAngle*Mathf.Deg2Rad))*70;
        r.localRotation=Quaternion.Euler(0,0,-pullAngle);
        Color ac=verb=="放鬆"?new Color(1,.62f,.25f):verb=="猛拽！"?new Color(1,.92f,.4f):Color.Lerp(Color.white,new Color(.45f,1,.6f),pullGood);
        ac.a=arrowAlpha*(.65f+.35f*Mathf.Sin(t*10));
        arrow.color=ac;
        r.localScale=Vector3.one*(1+.15f*pullGood);
        order.text=verb; order.color=new Color(ac.r,ac.g,ac.b,arrowAlpha);
        order.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(pullAngle*Mathf.Deg2Rad),Mathf.Cos(pullAngle*Mathf.Deg2Rad))*112;
        cell.color=carry==0?Color.clear:carry==1?new Color(.8f,.45f,1):new Color(1,.82f,.32f);
        cellPlate.color=carry==0?Color.clear:ink;
        hud.Tick(dt);
    }

    internal void Badge(string text) => badge.text=text;
}
}
