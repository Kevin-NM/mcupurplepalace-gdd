using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level12_Dorm
{
/// 紙片鬼的立牌：黑墨外框、牛皮紙背，表情 0 壞笑、1 被照到僵住、2 哭著逃走、3 撲上來。
/// 位置由守夜流程決定；這裡管轉向鏡頭、飄動、被照時的抖動，以及每隻鬼自己的動作：
/// 舍監點名招手、長髮鬼像蘆葦一樣搖、衣架鬼吊著晃、上舖室友倒掛著彈。手臂與配件（鬍子、吊牌、睡帽）是獨立的紙片。
internal sealed class PaperGhost : MonoBehaviour
{
    internal enum Style { Plain, Warden, Tall, Hanger, Roomie }
    internal Style style;
    internal float reach, flail;   // 0 到 1：往前撲的程度、逃走時亂揮的程度
    internal Transform sheet, armL, armR, extra;
    Transform halo;
    Material haloMat;
    readonly List<GameObject> faces=new();
    internal readonly List<Transform> hands=new();
    int face=-1;
    float age, seed;
    internal float shiver, lean, bob=1, height=1.2f;
    internal bool flip, billboard=true;
    internal V head;          // local point the flashlight has to hit
    internal float radius=.3f;

    /// 立牌零件要在父物件仍在原點時取出，之後才移動。
    internal void Build(DormRoom room,string prefix,int count,int handCount,V headAt)
    {
        seed=Random.value*9; head=headAt;
        sheet=new GameObject("Sheet").transform; sheet.SetParent(transform,false);
        Transform Part(string n,Transform parent) { var t=room.Take(n,parent); t.gameObject.SetActive(true); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet);
        if(prefix!="Cat")
        {
            armL=Part(prefix+"_ArmL",sheet); armR=Part(prefix+"_ArmR",sheet); if(prefix!="Tall") extra=Part(prefix+"_Extra",sheet);
            style=prefix switch{"Warden"=>Style.Warden,"Tall"=>Style.Tall,"Hanger"=>Style.Hanger,_=>Style.Roomie};
            // 身後一圈淡淡的紫光，暗處也看得出是誰的輪廓
            haloMat=room.Glow(7,Color.black,Resources.Load<Texture2D>("LibSoft")); halo=room.Card("Ghost glow",room.Square(1),haloMat,sheet).transform;
            var size=style switch{Style.Tall=>new Vector2(1.5f,2.9f),Style.Warden=>new Vector2(1.9f,2.3f),Style.Hanger=>new Vector2(2.1f,1.8f),_=>new Vector2(1.9f,2.1f)};
            halo.localPosition=new V(0,size.y*.42f,.10f); halo.localScale=new V(size.x,size.y,1);
        }
        for(int i=0;i<count;i++) faces.Add(Part(prefix+"_Face"+i,sheet).gameObject);
        for(int i=0;i<handCount;i++)
        {
            var h=room.Copy(prefix+"_Hand",room.transform); h.gameObject.SetActive(false);
            foreach(Transform c in h) c.gameObject.SetActive(true);
            hands.Add(h);
        }
        if(handCount>0) room.Hide(prefix+"_Hand");
        Face(0);
    }

    internal void Face(int i)
    {
        i=Mathf.Clamp(i,0,faces.Count-1);
        if(i==face) return;
        face=i;
        for(int k=0;k<faces.Count;k++) faces[k].SetActive(k==i);
    }
    internal int CurrentFace => face;

    /// 只露出一隻手或帽子時，手電筒要照的是看得到的那個地方。
    internal V? aim;
    internal V Focus => aim ?? transform.TransformPoint(head);

    internal void Show(bool on) { if(gameObject.activeSelf!=on) gameObject.SetActive(on); }

    /// 面向 eye（只轉水平方向），倒掛時繞前後軸翻過來。
    internal void Tick(float dt,V eye)
    {
        age+=dt;
        if(billboard)
        {
            var to=eye-transform.position; to.y=0;
            if(to.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(-to)*(flip?Quaternion.Euler(0,0,180):Quaternion.identity);
        }
        // 被照到時：小幅高頻抖動，紙片左右扭；平常慢慢飄。
        float s=shiver;
        var jitter=new V(Mathf.Sin(age*61+seed)*.018f,Mathf.Sin(age*47+seed*2)*.012f,0)*s;
        float drift=Mathf.Sin(age*1.7f+seed)*.03f*bob*(1-s);
        float sway=0;
        if(style!=Style.Plain)
        {
            float still=1-s, beat=age*(1+.6f*reach), left=0, right=0, tip=0;
            switch(style)
            {
                case Style.Warden:   // 一手招你過來，一手拿著點名板敲
                    left=still*(14*Mathf.Sin(beat*5.2f)-10); right=still*(9*Mathf.Max(0,Mathf.Sin(beat*3.1f))); tip=still*3*Mathf.Sin(beat*4.3f); sway=still*2.5f*Mathf.Sin(beat*1.6f); break;
                case Style.Tall:     // 整個人慢慢搖，兩隻長手一前一後
                    left=still*(16*Mathf.Sin(beat*1.4f)+22*reach); right=still*(16*Mathf.Sin(beat*1.4f+2.4f)-22*reach); sway=still*5.5f*Mathf.Sin(beat*1.1f); break;
                case Style.Hanger:   // 吊在衣架上晃，袖子和吊牌慢半拍
                    sway=still*9*Mathf.Sin(beat*2.3f); left=still*13*Mathf.Sin(beat*2.3f-1.0f); right=still*13*Mathf.Sin(beat*2.3f-1.3f); tip=still*24*Mathf.Sin(beat*2.3f-1.9f); break;
                default:             // 倒掛著一彈一彈，睡帽甩來甩去
                    drift=.055f*Mathf.Abs(Mathf.Sin(beat*3.0f))*still; left=still*(18*Mathf.Sin(beat*3.0f+.5f)); right=-still*(18*Mathf.Sin(beat*3.0f+1.1f)); tip=still*12*Mathf.Sin(beat*3.0f-.8f); sway=still*3*Mathf.Sin(beat*1.5f); break;
            }
            // 被照到：兩手一舉，整張紙發抖；逃走：亂揮；撲上來：張開手
            float up=Mathf.Max(s*(style==Style.Roomie?-26:46),flail*30*Mathf.Sin(age*26)); float open=reach*(style==Style.Roomie?-10:26);
            armL.localRotation=Quaternion.Euler(0,0,left-up-open+s*7*Mathf.Sin(age*57)); armR.localRotation=Quaternion.Euler(0,0,right+up+open+s*7*Mathf.Sin(age*49+1));
            if(extra) extra.localRotation=Quaternion.Euler(0,0,tip+s*5*Mathf.Sin(age*61));
            haloMat.SetColor("_Color",Color.Lerp(new Color(.20f,.07f,.30f),new Color(.34f,.24f,.12f),s)*(.75f+.25f*Mathf.Sin(age*2.1f+seed)));
        }
        sheet.localPosition=jitter+V.up*drift;
        sheet.localRotation=Quaternion.Euler(lean+Mathf.Sin(age*33+seed)*4*s,Mathf.Sin(age*29+seed)*9*s,(style==Style.Plain?Mathf.Sin(age*1.3f+seed)*3*(1-s):sway)+Mathf.Sin(age*53)*5*s);
        if(style==Style.Hanger) { var top=V.up*1.25f; sheet.localPosition+=top-sheet.localRotation*top; }   // 從掛鉤的地方晃，不是從腳
        sheet.localScale=new V(1+.04f*s*Mathf.Sin(age*70),1-.03f*s*Mathf.Sin(age*70+1),1);
    }
}
}
