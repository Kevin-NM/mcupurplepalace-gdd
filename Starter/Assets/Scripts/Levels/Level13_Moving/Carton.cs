using System.Collections.Generic;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
/// 紙箱本體：面向鏡頭的箱壁會自動切低，讓玩家看得到裡面；封箱時全部升回來、合蓋、貼膠帶、貼單、蓋章。
internal sealed class Carton : MonoBehaviour
{
    internal const float K=PackItem.Cell, Rest=20, Wall=.035f;
    internal PackBox box;
    internal readonly Transform[] walls=new Transform[4], flaps=new Transform[4];   // 右、左、後、前
    readonly GameObject[] panes=new GameObject[4];
    readonly float[] cut=new float[4], angle=new float[4];
    static readonly V[] Normals={V.right,V.left,V.forward,V.back};
    internal readonly bool[] seen=new bool[4];
    internal SleepyCat cat;
    internal int quarter;                 // 轉了幾個 90 度
    internal float yaw=Rest, yawGoal=Rest;
    internal bool sealing;                // 封箱中：箱壁全部升起來
    internal float side=1, top=1;         // 左右小蓋、前後大蓋的開合，1 是打開
    float jolt, joltSpeed, tilt, tiltSpeed, pop, hx, hz;
    internal float height;
    internal V spot;                      // 箱底中心在場景裡的位置
    Mesh tape; Transform slip, stamp;
    MovingYard yard;

    /// 格子中心在紙箱座標裡的位置（原點是箱底內側中心）。
    internal static V At(C c,int w,int d) => new((c.x+.5f-w*.5f)*K,(c.y+.5f)*K,(c.z+.5f-d*.5f)*K);
    /// 一塊形狀的底面中心。
    internal static V Seat(C origin,C size,int w,int d) => new((origin.x+size.x*.5f-w*.5f)*K,origin.y*K,(origin.z+size.z*.5f-d*.5f)*K);
    internal Quaternion Snap => Quaternion.Euler(0,90*quarter,0);
    internal bool Turning => Mathf.Abs(Mathf.DeltaAngle(yaw,yawGoal))>1.5f;
    internal float Lid => height+Wall*2;

    internal bool Van => box.frame=="Van";
    internal float slope;                 // 左右不一樣重時整箱斜多少度
    float slopeNow;
    internal void Build(MovingYard stage,PackBox b)
    {
        yard=stage; box=b; hx=b.w*K*.5f+.008f; hz=b.d*K*.5f+.008f; height=b.h*K+.012f;
        string n=$"{b.frame}{b.w}{b.h}{b.d}_"; string sides="EWNS"; if(Van) yaw=yawGoal=0;
        yard.Piece(n+"Floor",transform);
        for(int i=0;i<4;i++)
        {
            walls[i]=yard.Piece(n+sides[i],transform); if(!Van) flaps[i]=yard.Piece(n+"Flap"+sides[i],transform);
            // 切低的箱壁留一片淡淡的框，邊界還是看得出來
            float half=i<2?hz:hx; V at=Normals[i]*(i<2?hx:hz), u=(i<2?V.forward:V.right)*half;
            var m=yard.Guide(0,new Color(1,.97f,.88f,.75f)); m.SetFloat("_Fill",.02f); m.SetFloat("_Line",.10f);
            if(b.balance>=0 && i<2) { var tab=yard.Card("Side",yard.Sheet(at-u*.97f+V.up*(height+.006f)-Normals[i]*.01f,at-u*.97f+V.up*(height+.006f)+Normals[i]*.075f,at+u*.97f+V.up*(height+.006f)+Normals[i]*.075f,at+u*.97f+V.up*(height+.006f)-Normals[i]*.01f),yard.Guide(2,i==0?PackHud.RedSide:PackHud.BlueSide,Texture2D.whiteTexture),transform); tab.transform.SetParent(walls[i],true); }
            panes[i]=yard.Card("Pane",yard.Sheet(at-u,at+u,at+u+V.up*height,at-u+V.up*height),m,transform);
        }
        if(b.cat.Length>0)
        {
            cat=new GameObject("Dorm cat").AddComponent<SleepyCat>(); cat.transform.SetParent(transform,false);
            cat.Build(yard); cat.transform.localPosition=At(b.cat[0],b.w,b.d);
        }
        tape=yard.Own(new Mesh{name="Tape"}); tape.MarkDynamic();
        yard.Card("Tape strip",tape,yard.Paint("LibMovePrint"),transform);
        slip=yard.Card("Slip",yard.Print(MovingYard.Slip,.70f,.4375f),yard.Paint("LibMovePrint"),transform).transform;
        stamp=yard.Card("Stamp",yard.Print(new Rect(0,0,1,1),.44f,.44f),yard.Guide(2,new Color(.78f,.10f,.08f,.95f),Resources.Load<Texture2D>("LibMoveStamp")),transform).transform;
        float shift=Mathf.Min(.36f,hx*.5f); if(b.frame!="Kraft") { shift=.30f; }
        slip.localPosition=new V(-shift+.02f,Lid+.030f,-hz*.52f); stamp.localPosition=new V(shift+.06f,Lid+.030f,-hz*.52f); stamp.localRotation=Quaternion.Euler(0,-12,0);
        for(int i=0;i<3;i++)
        {
            var t=yard.Text3(slip,new V(0,.006f,.085f-.087f*i),new Vector2(.60f,.075f),.62f,new Color(.12f,.14f,.30f),Quaternion.Euler(90,0,0),TextAlignmentOptions.Left);
            t.text=b.slip[i]; words.Add(t);
        }
        slip.gameObject.SetActive(false); stamp.gameObject.SetActive(false);
        pop=0; transform.localScale=V.one*.01f;
    }
    internal readonly List<TMP_Text> words=new();
    internal V SlipAt => slip.localPosition;
    internal V StampAt => stamp.localPosition;
    internal void ShowSlip() => slip.gameObject.SetActive(true);
    internal void ShowStamp() => stamp.gameObject.SetActive(true);

    /// 膠帶從左邊貼到右邊，k 是貼到哪裡；兩端往下折一小段。
    internal void Tape(float k)
    {
        float left=-hx-Wall-.004f, right=hx+Wall+.004f, x=Mathf.Lerp(left,right,k), w=.085f, y=Lid+.020f, drop=.20f;
        var r=MovingYard.TapeRoll; float U(float d) => r.x+r.width*Mathf.Clamp01(d/(right-left+2*drop));
        var v=new List<V>(); var uv=new List<Vector2>(); var tri=new List<int>(); var nor=new List<V>();
        void Strip(V a,V b,float ua,float ub,V n)
        {
            int s=v.Count; V side=V.forward*w; v.Add(a-side); v.Add(b-side); v.Add(b+side); v.Add(a+side);
            uv.Add(new(ua,r.y)); uv.Add(new(ub,r.y)); uv.Add(new(ub,r.yMax)); uv.Add(new(ua,r.yMax)); for(int i=0;i<4;i++) nor.Add(n);
            tri.AddRange(new[]{s,s+1,s+2,s,s+2,s+3});
        }
        Strip(new V(left,y-drop,0),new V(left,y,0),0+U(0),U(drop),V.left);
        Strip(new V(left,y,0),new V(x,y,0),U(drop),U(drop+x-left),V.up);
        if(k>=1) Strip(new V(right,y,0),new V(right,y-drop,0),U(drop+right-left),U(2*drop+right-left),V.right);
        tape.Clear(); tape.SetVertices(v); tape.SetUVs(0,uv); tape.SetNormals(nor);
        var c=new List<Color>(); for(int i=0;i<v.Count;i++) c.Add(Color.white); tape.SetColors(c); tape.SetTriangles(tri,0); tape.RecalculateBounds();
    }
    internal V TapeEnd(float k) => new(Mathf.Lerp(-hx-Wall,hx+Wall,k),Lid+.03f,0);

    internal void Turn(int step) { if(Van) return; quarter=(quarter+step+4)%4; yawGoal+=90*step; }
    internal void Face() { quarter=0; yawGoal=Mathf.Round(yaw/360)*360; }
    /// 落箱或蓋章時整箱往下一沉再彈回。
    internal void Jolt(float k,float lean=0) { joltSpeed-=k; tiltSpeed+=lean*60; }

    internal void Tick(float dt,V eye)
    {
        yaw=Mathf.Lerp(yaw,yawGoal,1-Mathf.Exp(-9*dt)); if(Mathf.Abs(yaw-yawGoal)<.05f) yaw=yawGoal;
        joltSpeed+=(-520*jolt-20*joltSpeed)*dt; jolt+=joltSpeed*dt;
        tiltSpeed+=(-420*tilt-16*tiltSpeed)*dt; tilt=Mathf.Clamp(tilt+tiltSpeed*dt,-6,6);
        pop=Mathf.Min(1,pop+dt*2.6f);
        float grow=pop<1?1+1.9f*Mathf.Pow(pop-1,3)+.9f*Mathf.Pow(pop-1,2):1;
        transform.localScale=new V(1-jolt*.6f,1+jolt*1.4f,1-jolt*.6f)*Mathf.Max(.01f,grow);
        transform.localPosition=spot;
        slopeNow=Mathf.Lerp(slopeNow,sealing?0:slope,1-Mathf.Exp(-5*dt)); transform.localRotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(0,0,tilt-slopeNow);
        var to=eye-transform.position; to.y=0; to.Normalize();
        for(int i=0;i<4;i++)
        {
            float toward=V.Dot(transform.rotation*Normals[i],to);
            bool lower=!sealing && (toward>.2f || Van && i==3); seen[i]=!lower;
            cut[i]=Mathf.MoveTowards(cut[i],lower?1:0,dt*5);
            float e=Mathf.SmoothStep(0,1,cut[i]);
            walls[i].localScale=new V(1,Mathf.Lerp(sealing && i>1?1+Wall*1.2f/height:1,.09f,e),1);   // 封箱時前後壁頂到大蓋，不露縫
            panes[i].SetActive(e>.5f);
            if(!flaps[i]) continue;
            flaps[i].gameObject.SetActive(e<.6f);
            float wide=Mathf.Lerp(238,116,Mathf.Clamp01(-toward*1.6f-.5f)), want=wide*(i<2?side:top);
            angle[i]=Mathf.Lerp(angle[i],want,1-Mathf.Exp(-(sealing?15:9)*dt));
            float a=angle[i]*Mathf.Clamp01(pop*1.5f-.4f);
            flaps[i].localRotation=i switch{0=>Quaternion.Euler(0,0,-a),1=>Quaternion.Euler(0,0,a),2=>Quaternion.Euler(a,0,0),_=>Quaternion.Euler(-a,0,0)};
        }
        if(cat) cat.Tick(dt);
    }
}
}
