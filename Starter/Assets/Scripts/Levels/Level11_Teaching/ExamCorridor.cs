using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level11_Teaching
{
/// 第三節之後的下課十分鐘：四扇門的門牌都寫 EE-008，入口的布告畫著真的那一扇。地墊、窗簾、掛牌三樣都對才是真的，其他三扇各錯一樣；開錯門只會看到笑話。
/// 座標：x -1.7 是窗、+1.7 是門，往 z 正方向走。
internal sealed class ExamCorridor : PaintedStage
{
    internal static readonly V Origin=new(40,0,0), Spawn=new(0,0,1.0f);
    internal static readonly float[] DoorZ={3.6f,7.2f,10.8f,14.4f};
    internal enum Room { Right, Broom, Wall, Papers }
    static readonly string[] jokes={"","裡面是掃具間，掃把們都在午睡","後面是一面牆，牆還跟你打招呼","裡面在改考卷，還剩 9999 份"};
    static readonly string[] feature={"地墊的顏色","窗簾的顏色","掛的牌子"};
    static readonly string[][] looks={new[]{"藍色地墊","紅色地墊","綠色地墊"},new[]{"黃色窗簾","藍色窗簾","紅色窗簾"},new[]{"「考試中」","「午休中」","「自習中」"}};
    readonly GameObject[,,] dress=new GameObject[5,3,3]; // 四扇門加布告上的小門
    Question q;
    internal readonly Room[] order=new Room[4];
    internal readonly bool[] open=new bool[4];
    readonly float[] swing=new float[4];
    readonly Transform[] leaves=new Transform[4], sets=new Transform[4];
    readonly TMPro.TMP_Text[] plates=new TMPro.TMP_Text[4];
    readonly List<Light> tubes=new();
    Light sun, glow;
    Material lampGlow, beyondGlow;
    Transform beyond;
    ExamStandee lurker;
    float age, lurk;
    bool lurking;

    internal void Build(ExamHall hall)
    {
        Load("ExamWalk");
        Shadows(Find("Walk_Sky"),false); Shadows(Find("Walk_Lamps"),false);
        var sky=Skin(Find("Walk_Sky"),"LibDaySky"); sky.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibExamSky3")); sky.SetFloat("_Emit",.75f);
        lampGlow=Skin(Find("Walk_Lamps"),"LibGlow"); lampGlow.SetColor("_Tint",new Color(1,.93f,.82f));
        foreach(float z in new[]{1.8f,5.4f,9.0f,12.6f,16.2f}) tubes.Add(Lamp("Walk tube",LightType.Point,new V(0,2.95f,z),new Color(1,.93f,.82f),1.0f,5));
        sun=Lamp("Walk sun",LightType.Spot,new V(-17,8.6f,9),new Color(1,.62f,.38f),700,46); sun.transform.localRotation=Quaternion.LookRotation(new V(1.2f,.2f,9)-sun.transform.localPosition); sun.spotAngle=56; sun.innerSpotAngle=44; Sharp(sun);
        for(int i=0;i<4;i++)
        {
            leaves[i]=Take("Walk_Door"+i);
            plates[i]=hall.Text3(transform,new V(1.655f,2.42f,DoorZ[i]),new Vector2(.86f,.24f),1.5f,new Color(.18f,.20f,.26f),Quaternion.Euler(0,90,0)); plates[i].text="EE-008　第 8 號";
            plates[i].enableAutoSizing=true; plates[i].fontSizeMax=1.5f; plates[i].fontSizeMin=.6f;
        }
        // 每扇門的地墊、窗簾、掛牌，和布告上縮小一半的同一扇門
        Take("Hall_Easel").localPosition=Easel;
        var mini=Group("Mini door",Easel+new V(0,.50f,-.022f)); mini.localRotation=Quaternion.Euler(0,-90,0); mini.localScale=V.one*.5f;
        var leaf=Copy("Walk_Door0",mini); leaf.localPosition=new V(0,0,.53f);
        var bright=new Dictionary<Material,Material>(); // 夕陽照不照得到，顏色都要一樣
        for(int d=0;d<5;d++) for(int k=0;k<3;k++)
        {
            var mat=Copy("Hall_Mat"+k,d<4?transform:mini); var cur=Copy("Hall_Curtain"+k,d<4?transform:mini); var sign=Copy("Hall_Sign"+k,d<4?transform:mini);
            var at=d<4?new V(1.7f,0,DoorZ[d]):V.zero; mat.localPosition=at+new V(-.44f,0,0); cur.localPosition=at+new V(d==4 && CampusCore.Thumbs.On?-.045f:-.012f,1.55f,-.14f);      // 布告上的小窗簾縮小後會陷進玻璃，只剩幾條線，手機上看不出顏色
            sign.localPosition=at+new V(-.022f,1.12f,-.02f);
            if(d<4) { cur.SetParent(leaves[d],true); sign.SetParent(leaves[d],true); }
            else { mat.SetParent(transform,false); mat.localScale=V.one*.5f; mat.localPosition=Easel+new V(0,.33f,-.02f); mat.localRotation=Quaternion.LookRotation(V.right,V.back); }
            foreach(var t in new[]{mat,cur,sign}) ExamHall.Lift(this,t,.42f,bright);
            dress[d,0,k]=mat.gameObject; dress[d,1,k]=cur.gameObject; dress[d,2,k]=sign.gameObject;
        }
        for(int k=0;k<3;k++) Hide("Hall_Mat"+k,"Hall_Curtain"+k,"Hall_Sign"+k);
        sets[(int)Room.Broom]=Take("Room_Broom"); sets[(int)Room.Wall]=Take("Room_Wall"); sets[(int)Room.Papers]=Take("Room_Papers");
        beyondGlow=Glow(0,new Color(1.0f,.90f,.66f),soft); beyond=Card("Exam light",Square(3.0f),beyondGlow).transform; beyond.localRotation=Quaternion.Euler(0,90,0);
        glow=Lamp("Exam lamp",LightType.Point,V.zero,new Color(1,.92f,.74f),1.2f,3.5f);
        lurker=hall.guest.Twin(transform); lurker.baseYaw=0; lurker.staring=true; lurker.Face(1);
        gameObject.SetActive(false);
    }

    static readonly V Easel=new(-.78f,0,3.35f);

    /// 照題目擺四扇門。
    internal void Open(Question question,bool guestSeen)
    {
        gameObject.SetActive(true); q=question;
        for(int d=0;d<5;d++) for(int f=0;f<3;f++) for(int k=0;k<3;k++) dress[d,f,k].SetActive((d<4?q.door[d,f]:q.look[f])==k);
        for(int i=0;i<4;i++)
        {
            order[i]=(Room)(q.wrong[i]+1); open[i]=false; swing[i]=0;
            var at=new V(1.7f,0,DoorZ[i]);
            if(order[i]==Room.Right) { beyond.localPosition=at+new V(.9f,1.3f,0); glow.transform.localPosition=at+new V(.7f,1.7f,0); }
            else sets[(int)order[i]].localPosition=at;
        }
        lurking=guestSeen; lurk=0; lurker.gameObject.SetActive(guestSeen);
        Tick(0,V.zero);
    }
    internal void Close() => gameObject.SetActive(false);
    internal string Line(int i) => $"{feature[q.wrong[i]]}和布告不一樣！{jokes[(int)order[i]]}";
    /// 卡太久時直接說出真的那扇長什麼樣子。
    internal string Clue => $"真的 EE-008 是{looks[0][q.look[0]]}、{looks[1][q.look[1]]}、掛著{looks[2][q.look[2]]}";

    /// 站在哪扇門前面、而且正看著它；沒有就回傳 -1。
    internal int Facing(V pos,V forward)
    {
        for(int i=0;i<4;i++) if(Mathf.Abs(pos.z-DoorZ[i])<1.15f && pos.x>-.6f && V.Dot(forward,new V(1.7f-pos.x,0,DoorZ[i]-pos.z).normalized)>.62f) return i;
        return -1;
    }

    static readonly Rect[] solids={new(-1.55f,2.95f,1.5f,1.05f),new(-1.8f,4.65f,.75f,1.9f),new(-1.8f,8.65f,.75f,1.2f),new(-1.8f,16.9f,1.6f,1.2f)};
    static bool Free(V p)
    {
        if(p.x<-1.4f || p.x>1.38f || p.z<.4f || p.z>17.4f) return false;
        foreach(var s in solids) if(s.Contains(new Vector2(p.x,p.z))) return false;
        return true;
    }
    internal static V Collide(V from,V to)
    {
        if(Free(to)) return to;
        var a=new V(to.x,to.y,from.z); if(Free(a)) return a;
        var b=new V(from.x,to.y,to.z); return Free(b)?b:from;
    }

    internal void Tick(float dt,V eye)
    {
        age+=dt;
        for(int i=0;i<4;i++) { swing[i]=Mathf.MoveTowards(swing[i],open[i]?1:0,dt*2.6f); leaves[i].localRotation=Quaternion.Euler(0,-104*Mathf.SmoothStep(0,1,swing[i]),0); }
        beyondGlow.SetColor("_Color",new Color(1.0f,.90f,.66f)*(.45f+.08f*Mathf.Sin(age*2)));
        // 走廊的日光燈有一支老了，偶爾閃一下（這裡不用判斷）
        for(int i=0;i<tubes.Count;i++) tubes[i].intensity=1.0f*(i==3 && Mathf.PerlinNoise(age*7,0)>.62f?.35f:1);
        // 紫色同學躲在販賣機後面偷看，靠近就縮回去
        if(!lurking || dt<=0) { lurker.transform.localPosition=new V(-.16f,.25f,17.35f); return; }
        float near=transform.InverseTransformPoint(eye).z; lurk=Mathf.MoveTowards(lurk,near>9.5f?1:0,dt*1.6f);
        lurker.transform.localPosition=new V(Mathf.Lerp(-.16f,-.95f,Mathf.SmoothStep(0,1,lurk)),.25f,17.42f); lurker.Tick(dt,eye);
    }
}
}
