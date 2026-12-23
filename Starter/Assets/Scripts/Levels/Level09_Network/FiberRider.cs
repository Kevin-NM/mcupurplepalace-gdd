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
    FiberWorld stage;
    Light under;
    Color color=FiberWorld.Cyan, shown=FiberWorld.Cyan;
    float roll, flash, flicker, phaseFlash;
    internal float barrel=1;

    internal void Build(FiberWorld world)
    {
        stage=world;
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
        trails=new TrailRenderer[3];
        for(int i=0;i<3;i++)
        {
            var g=new GameObject("Trail");
            g.transform.SetParent(board,false);
            g.transform.localPosition=i<2?new((i*2-1)*.30f,.08f,-.8f):new(0,.05f,-.95f);       // 兩側細、中間寬
            var t=trails[i]=g.AddComponent<TrailRenderer>();
            t.time=i<2?.42f:.26f; t.minVertexDistance=.3f; t.widthMultiplier=i<2?.13f:.52f;
            t.alignment=LineAlignment.View;
            t.sharedMaterial=trailMat; t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows=false;
            t.textureMode=LineTextureMode.Stretch;
        }
        under=world.Lamp("Board light",LightType.Point,new(0,.35f,.1f),color,6,5,tilt);
    }

    internal void Clear() { foreach(var t in trails) t.Clear(); }

    internal void Phase(int c) { color=FiberWorld.Phase(c); phaseFlash=1; barrel=0; }
    internal void Hurt() { bear.Hurt(); flash=1; }
    internal void Bounce(float k) => bear.Bounce(k);

    float spin, spray, race;
    /// 飛越時翻一圈。
    internal void Trick() => spin=.001f;

    /// p、q 是所在位置與軌道方位，side 是左右切道的速度，invuln 大於 0 時閃爍，turn 是彎道的方向。
    internal void Pose(Vector3 p,Quaternion q,float side,float vy,bool grounded,bool flying,float speed,float invuln,float turn,bool cheer,float dt)
    {
        root.localPosition=p; root.localRotation=q;
        shown=Color.Lerp(shown,color,1-Mathf.Exp(-14*dt));
        phaseFlash=Mathf.MoveTowards(phaseFlash,0,dt*2.5f);
        flash=Mathf.MoveTowards(flash,0,dt*2);
        barrel=Mathf.MoveTowards(barrel,1,dt*2.6f);
        if(spin>0) { spin+=dt/1.5f; if(spin>=1) spin=0; }
        float fast=Mathf.Clamp01((speed-13)/16), tm=Time.time;
        race=Mathf.Lerp(race,grounded&&!cheer?fast:0,1-Mathf.Exp(-5*dt));
        roll=Mathf.Lerp(roll,-side*6.2f-turn*9,1-Mathf.Exp(-11*dt));
        float twirl=barrel<1?360*Mathf.SmoothStep(0,1,barrel):0, flip=spin>0?-360*Mathf.SmoothStep(0,1,spin):0;
        // 板頭隨速度微微翹起、左右細抖；切道時板尾先甩出去
        float pitch=(grounded?Mathf.Sin(tm*7)*.8f-3.5f*fast:-Mathf.Clamp(vy*2.4f,-16,16))+flip;
        tilt.localRotation=Quaternion.Euler(pitch,-side*2.2f+1.1f*fast*Mathf.Sin(tm*23),roll+twirl);
        // 翻滾時繞著身體中心轉，還要稍微騰空，才不會整隻轉到光纖底下
        var middle=Vector3.up*.85f; float air=barrel<1||spin>0?1:0;
        tilt.localPosition=new Vector3(0,(grounded?.03f*Mathf.Sin(tm*9)+.012f*fast*Mathf.Sin(tm*47):0)+(barrel<1?.45f*Mathf.Sin(barrel*Mathf.PI):0),0)+air*(middle-Quaternion.Euler(flip,0,twirl)*middle);
        bear.bank=-roll*.9f;
        bear.cheering=cheer;
        bear.surf=cheer?0:1;
        bear.race=race;
        bear.tuck=spin>0?Mathf.Sin(spin*Mathf.PI)*.75f:0;
        bear.Pose(0,grounded||cheer,flying?2:vy,dt);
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
        ramp.SetKeys(new[]{new GradientColorKey(c,0),new GradientColorKey(c*.7f,1)},new[]{new GradientAlphaKey(.75f*k+.15f,0),new GradientAlphaKey(0,1)});
        thin.SetKeys(new[]{new GradientColorKey(c,0),new GradientColorKey(c*.7f,1)},new[]{new GradientAlphaKey(.26f*k,0),new GradientAlphaKey(0,1)});
        for(int i=0;i<3;i++) { trails[i].colorGradient=i<2?ramp:thin; trails[i].emitting=true; }
        // 光纖上濺起的光沫，壓得越用力濺得越多
        spray-=dt*(grounded?6+30*fast+Mathf.Abs(side)*4+Mathf.Abs(turn)*20:0);
        if(spray<0 && grounded && speed>8) { spray=1; stage.spray.transform.rotation=root.rotation; PaintedStage.Burst(stage.spray,board.TransformPoint(new Vector3(side+turn*3>.6f?-.36f:side+turn*3<-.6f?.36f:Random.Range(-.3f,.3f),.05f,-.7f)),Mathf.Abs(side)>5?4:2); }
    }
    readonly Gradient ramp=new(), thin=new();
}
}
