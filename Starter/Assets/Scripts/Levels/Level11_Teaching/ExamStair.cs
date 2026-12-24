using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level11_Teaching
{
/// 第五節之後的樓梯間：牆上一面大儀容鏡。鏡子後面真的蓋了一間左右相反的樓梯間，所以角度永遠對；裡面有兩樣東西和外面不一樣。
/// 你站的地方，鏡子裡站著的是紫色同學。座標：z 0 是進來的門，z 4.6 是鏡面，右牆 z 2.9 是往 EE-008 的門。
internal sealed class ExamStair : MonoBehaviour
{
    sealed class Side : PaintedStage
    {
        internal readonly Transform[] a=new Transform[7], b=new Transform[7]; internal Transform door; internal Material lamp;
        internal void Build()
        {
            Load("ExamStair");
            foreach(var n in new[]{"Stair_Sky","Stair_Lamp"}) Shadows(Find(n),false);
            var sky=Skin(Find("Stair_Sky"),"LibDaySky"); sky.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibExamSky4")); sky.SetFloat("_Emit",.85f);
            lamp=Skin(Find("Stair_Lamp"),"LibGlow"); lamp.SetColor("_Tint",new Color(1,.95f,.86f));
            for(int i=0;i<7;i++) { a[i]=Take($"Thing{i}a"); if(i!=2) b[i]=Take($"Thing{i}b"); }
            door=Take("Stair_Door");
            Lamp("Landing light",LightType.Point,new V(0,2.7f,2),new Color(1,.95f,.86f),1.7f,6);
            Lamp("Landing fill",LightType.Point,new V(0,1.8f,.8f),new Color(.80f,.84f,1),.6f,5);
        }
        internal void Put(int i,bool odd) { a[i].gameObject.SetActive(!odd); if(b[i]) b[i].gameObject.SetActive(odd); }
        internal Material Shine(Color c) => Glow(0,c);
        internal GameObject Beyond(Color c) { var g=Card("Way out",Square(3),Glow(0,c,soft)); return g; }
        internal GameObject Pane(Material m,float w,float h) => Card("Glass",Sheet(new V(-w/2,0,0),new V(w/2,0,0),new V(w/2,h,0),new V(-w/2,h,0)),m);
    }

    internal static readonly V Origin=new(60,0,0), Spawn=new(0,0,1.15f), Exit=new(2.2f,1.25f,2.9f);
    internal const float Glass=4.6f;
    internal static readonly string[] names={"盆栽","海報","滅火器","椅子","水桶","樓層牌","時鐘"};
    internal static readonly string[] wrong={"盆栽變成了仙人掌","海報變成「留下來考試」","滅火器不見了","椅子倒過來了","水桶變成紅色","樓層牌變成 8F","時鐘在對你笑"};
    static readonly V[] focus={new(-1.80f,.80f,3.72f),new(2.17f,1.60f,1.45f),new(1.92f,.42f,3.95f),new(-1.72f,.50f,2.55f),new(1.72f,.35f,.62f),new(1.15f,1.78f,.03f),new(0,2.58f,.06f)};
    static readonly Rect[] solids={new(-2.2f,3.35f,.75f,.8f),new(1.62f,3.65f,.6f,.6f),new(-2.2f,2.2f,.78f,.7f),new(1.40f,.2f,.7f,.72f)};
    Side real, glass; ExamStandee other; GameObject beyond; Question q;
    float age, swing, rise; internal bool solved;

    internal void Build(ExamHall hall)
    {
        real=new GameObject("Real").AddComponent<Side>(); real.transform.SetParent(transform,false); real.Build();
        glass=new GameObject("Mirror").AddComponent<Side>(); glass.transform.SetParent(transform,false); glass.Build(); glass.Hide("Stair_Front");
        glass.transform.localPosition=new V(0,0,2*Glass); glass.transform.localScale=new V(1,1,-1);
        foreach(var side in new[]{real,glass}) { var t=hall.Text3(side.transform,new V(2.155f,2.42f,2.9f),new Vector2(.86f,.24f),1.5f,new Color(.18f,.20f,.26f),Quaternion.Euler(0,90,0)); t.enableAutoSizing=true; t.fontSizeMax=1.5f; t.fontSizeMin=.6f; t.text="EE-008　第 8 號"; }
        var pane=real.Pane(real.Shine(new Color(.030f,.045f,.060f)),3.1f,2.3f).transform; pane.localPosition=new V(0,.25f,Glass-.005f);
        beyond=real.Beyond(new Color(.55f,.48f,.34f)); beyond.transform.localPosition=new V(3.0f,1.3f,2.9f); beyond.transform.localRotation=Quaternion.Euler(0,90,0);
        other=hall.guest.Twin(transform); other.baseYaw=0; other.staring=true; other.Face(1); other.transform.localScale=V.one*1.25f;
        gameObject.SetActive(false);
    }

    internal void Open(Question question)
    {
        gameObject.SetActive(true); q=question; solved=false; swing=0; rise=0; age=0; other.Normal(); other.staring=true; other.Face(1);
        for(int i=0;i<7;i++) { real.Put(i,false); glass.Put(i,System.Array.IndexOf(q.diffs,i)>=0); }
    }
    internal void Close() => gameObject.SetActive(false);
    internal void Fix(int i) => glass.Put(i,false);
    internal void Solve() { solved=true; other.waving=true; other.Face(2); }
    internal static V Focus(int i,bool mirrored) { var p=focus[i]; if(mirrored) p.z=2*Glass-p.z; return p; }

    /// 準星指著哪一樣，鏡子裡外都算；沒有就是 -1。
    internal int Facing(V eye,V forward,out bool mirrored)
    {
        int best=-1; float near=CampusCore.Thumbs.Pick(9.5f,12); mirrored=false;
        for(int i=0;i<7;i++) for(int m=0;m<2;m++)
        {
            var d=Focus(i,m==1)-eye; float a=V.Angle(forward,d);
            if(m==1) { float t=(Glass-eye.z)/Mathf.Max(.01f,d.z); var at=eye+d*t; if(Mathf.Abs(at.x)>1.5f || at.y<.25f || at.y>2.55f) continue; }
            if(a<near) { near=a; best=i; mirrored=m==1; }
        }
        return best;
    }
    internal bool AtDoor(V pos,V forward) => pos.x>.7f && Mathf.Abs(pos.z-2.9f)<1.1f && V.Dot(forward,(Exit-pos-V.up*1.5f).normalized)>.6f;

    static bool Free(V p)
    {
        if(Mathf.Abs(p.x)>1.92f || p.z<.32f || p.z>4.25f) return false;
        foreach(var s in solids) if(s.Contains(new Vector2(p.x,p.z))) return false;
        return true;
    }
    internal static V Collide(V from,V to)
    {
        if(Free(to)) return to;
        var a=new V(to.x,to.y,from.z); if(Free(a)) return a;
        var b=new V(from.x,to.y,to.z); return Free(b)?b:from;
    }

    internal void Tick(float dt,V pos,V eye)
    {
        age+=dt; swing=Mathf.MoveTowards(swing,solved?1:0,dt*1.3f); var turn=Quaternion.Euler(0,-104*Mathf.SmoothStep(0,1,swing),0); real.door.localRotation=turn; glass.door.localRotation=turn;
        beyond.SetActive(swing>.02f);
        // 你的倒影是他：照著你站的位置，慢慢從鏡框底下探出來
        rise=Mathf.MoveTowards(rise,age>1.2f?1:0,dt*.9f); var at=new V(pos.x,-1.7f*(1-Mathf.SmoothStep(0,1,rise)),2*Glass-pos.z); other.transform.localPosition=at; other.Tick(dt,eye);
    }
}
}
