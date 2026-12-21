using UnityEngine;

namespace MingChuan.Level09_Network
{
/// 04、05 的小熊戴上護目鏡，踩著光纖衝浪板。衝浪板與護目鏡的光跟著相位變色。
internal sealed class FiberRider : MonoBehaviour
{
    internal BearRig bear;
    internal Transform root, board;
    Transform tilt;
    Material glow, lens, trailMat;
    TrailRenderer[] trails;
    Light under;
    Color color=FiberWorld.Cyan, shown=FiberWorld.Cyan;
    float roll, flash, flicker, phaseFlash;
    internal float barrel=1;

    internal void Build(FiberWorld world)
    {
        root=world.Group("Rider",Vector3.zero);
        transform.SetParent(root,false);
        tilt=world.Group("Tilt",Vector3.zero,root);
        bear=new GameObject("Surf bear").AddComponent<BearRig>();
        bear.transform.SetParent(world.transform,false);
        bear.Build(world);
        var goggles=world.Take("Surf_Goggles",bear.Head);
        var glass=world.Take("Surf_Lens",bear.Head);
        bear.transform.SetParent(tilt,false);
        bear.transform.localPosition=new(0,.155f,0);
        bear.size=.8f; bear.surf=1;
        board=world.Take("Surf_Board",tilt);
        var edge=world.Take("Surf_Glow",board);
        board.localPosition=Vector3.zero;
        glow=world.Skin(edge,"LibGlow");
        lens=world.Skin(glass,"LibShiny");
        PaintedStage.Shadows(edge,false);
        trailMat=world.Glow(9,Color.white);
        trails=new TrailRenderer[2];
        for(int i=0;i<2;i++)
        {
            var g=new GameObject("Trail");
            g.transform.SetParent(board,false);
            g.transform.localPosition=new((i*2-1)*.24f,.08f,-.8f);
            var t=trails[i]=g.AddComponent<TrailRenderer>();
            t.time=.22f; t.minVertexDistance=.3f; t.widthMultiplier=.16f;
            t.sharedMaterial=trailMat; t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows=false;
            t.textureMode=LineTextureMode.Stretch;
        }
        under=world.Lamp("Board light",LightType.Point,new(0,.35f,.1f),color,6,5,tilt);
    }

    internal void Clear() { foreach(var t in trails) t.Clear(); }

    internal void Phase(int c) { color=FiberWorld.Phase(c); phaseFlash=1; barrel=0; }
    internal void Hurt() { bear.Hurt(); flash=1; }
    internal void Bounce(float k) => bear.Bounce(k);

    /// x、y、z 是位置，side 是左右切道的速度，invuln 大於 0 時閃爍。
    internal void Pose(Vector3 p,float side,float vy,bool grounded,float speed,float invuln,bool cheer,float dt)
    {
        root.localPosition=p;
        shown=Color.Lerp(shown,color,1-Mathf.Exp(-14*dt));
        phaseFlash=Mathf.MoveTowards(phaseFlash,0,dt*2.5f);
        flash=Mathf.MoveTowards(flash,0,dt*2);
        barrel=Mathf.MoveTowards(barrel,1,dt*2.6f);
        roll=Mathf.Lerp(roll,-side*5.5f,1-Mathf.Exp(-10*dt));
        float spin=barrel<1?360*Mathf.SmoothStep(0,1,barrel):0;
        float pitch=grounded?Mathf.Sin(Time.time*7)*.8f:-Mathf.Clamp(vy*2.2f,-14,14);
        tilt.localRotation=Quaternion.Euler(pitch,0,roll+spin);
        tilt.localPosition=new(0,grounded?.035f*Mathf.Sin(Time.time*9):0,0);
        bear.bank=-roll*.9f;
        bear.cheering=cheer;
        bear.surf=cheer?0:1;
        bear.Pose(0,grounded||cheer,vy,dt);
        flicker=invuln>0?flicker+dt:0;
        bool show=invuln<=0 || Mathf.Repeat(flicker,.14f)<.09f;
        if(bear.gameObject.activeSelf!=show) bear.gameObject.SetActive(show);
        var c=shown*(1+1.5f*phaseFlash);
        glow.SetColor("_Tint",c);
        glow.SetFloat("_Emit",2.2f+2*phaseFlash);
        lens.SetColor("_Tint",Color.Lerp(shown*.5f,Color.white,.25f));
        lens.SetFloat("_Emit",.6f+phaseFlash);
        under.color=Color.Lerp(shown,new Color(1,.3f,.3f),flash);
        under.intensity=5+4*phaseFlash+6*flash;
        float k=Mathf.Clamp01((speed-8)/20);
        var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(c,0),new GradientColorKey(c,1)},new[]{new GradientAlphaKey(.8f*k+.15f,0),new GradientAlphaKey(0,1)});
        foreach(var t in trails) { t.colorGradient=g; t.emitting=grounded||p.y>-.5f; }
    }
}
}
