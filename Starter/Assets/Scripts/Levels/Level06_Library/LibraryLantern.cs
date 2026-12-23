using UnityEngine;

/// 手上的金燈。平常只有微光，按住後聚成光束，光束會決定哪些東西被照到。
internal sealed class LibraryLantern : MonoBehaviour
{
    internal bool Focused { get; private set; }
    internal float Beam { get; private set; }
    Light spot, glow;
    Transform hand, cone;
    Material coneLight;
    Vector3 sway, kick;
    float blackout, stride;

    internal void Build(LibraryHall hall,Transform eye)
    {
        transform.SetParent(eye,false);
        hand=new GameObject("Hand").transform;
        hand.SetParent(transform,false);
        hand.localScale=Vector3.one*.35f;
        foreach(var name in new[]{"Lantern","Glove"})
        {
            var part=hall.Take(name);
            part.SetParent(hand,false);
            part.localPosition=Vector3.zero;
            LibraryHall.Shadows(part,false);
            foreach(var r in part.GetComponentsInChildren<Renderer>())
            {
                // 手邊的光很近，另外壓低亮度並加強金屬高光。
                var m=r.sharedMaterials;
                for(int i=0;i<m.Length;i++)
                {
                    bool brass=m[i]==hall.Paint("LibBrass");
                    m[i]=hall.Own(m[i]);
                    m[i].SetColor("_Tint",brass?new Color(.80f,.82f,.95f):new Color(.80f,.80f,.86f));
                    if(m[i].GetFloat("_Emit")>1) panes.Add(m[i]);
                    if(brass) { m[i].SetFloat("_Spec",3.4f); m[i].SetFloat("_Gloss",70); }
                }
                r.sharedMaterials=m;
            }
        }
        spot=hall.Lamp("Beam",LightType.Spot,new(.16f,-.12f,.20f),new Color(1,.80f,.46f),0,15,transform);
        spot.transform.localRotation=Quaternion.LookRotation(new Vector3(-.16f,.10f,7));
        spot.shadowNearPlane=.25f;
        spot.shadowStrength=.95f;
        LibraryHall.Sharp(spot);
        glow=hall.Lamp("Glow",LightType.Point,new(-.05f,.10f,.10f),new Color(1,.70f,.38f),.5f,3.2f,transform);

        // 光錐從燈口往外擴，邊緣由著色器柔化。
        const int n=28;
        var v=new Vector3[(n+1)*2]; var u=new Vector2[v.Length]; var c=new Color[v.Length]; var t=new int[n*6];
        for(int i=0;i<=n;i++)
        {
            float a=i*Mathf.PI*2/n;
            var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            v[i]=d*.042f; v[i+n+1]=d*1.75f+Vector3.forward*5;
            u[i]=new(i/(float)n,0); u[i+n+1]=new(i/(float)n,1);
            c[i]=c[i+n+1]=Color.white;
            if(i<n) { int k=i*6; t[k]=i; t[k+1]=t[k+3]=i+n+1; t[k+2]=t[k+5]=i+1; t[k+4]=i+n+2; }
        }
        var mesh=new Mesh{name="Cone",vertices=v,uv=u,colors=c,triangles=t};
        mesh.RecalculateNormals();
        mesh.bounds=new Bounds(Vector3.forward*2.5f,Vector3.one*8);
        coneMesh=mesh;
        coneLight=hall.Glow(2,Color.black);
        cone=hall.Card("Cone",mesh,coneLight,transform).transform;
        cone.localPosition=new(.128f,-.074f,.40f);
        cone.localRotation=spot.transform.localRotation;
    }
    Mesh coneMesh;
    readonly System.Collections.Generic.List<Material> panes=new();

    internal void Snuff(float seconds) => blackout=Mathf.Max(blackout,seconds);

    internal void Tick(bool hold,Vector2 look,bool walking,bool quiet,float dt)
    {
        blackout-=dt;
        Focused=hold && blackout<=0;
        Beam=Mathf.MoveTowards(Beam,Focused?1:0,dt*(Focused?7:5));
        float flicker=blackout>0?(Mathf.PerlinNoise(Time.time*22,0)>.62f?.35f:.04f):.96f+.06f*Mathf.PerlinNoise(Time.time*7,1);
        spot.spotAngle=Mathf.Lerp(78,44,Beam);
        spot.innerSpotAngle=Mathf.Lerp(16,22,Beam);
        spot.intensity=Mathf.Lerp(7,120,Beam*Beam)*flicker;
        glow.intensity=Mathf.Lerp(.11f,.16f,Beam)*flicker;
        foreach(var p in panes) p.SetFloat("_Emit",Mathf.Lerp(1.0f,3.2f,Beam)*flicker);
        coneLight.SetColor("_Color",new Color(.62f,.40f,.16f)*(Beam*flicker));
        Shader.SetGlobalVector("_LibLampPos",new Vector4(spot.transform.position.x,spot.transform.position.y,spot.transform.position.z,10));
        Vector3 f=spot.transform.forward;
        Shader.SetGlobalVector("_LibLampDir",new Vector4(f.x,f.y,f.z,Mathf.Cos(22*Mathf.Deg2Rad)));
        Shader.SetGlobalVector("_LibLampOn",new Vector4(Beam*flicker,1,0,0));

        if(walking) stride+=dt*(quiet?5:9.5f);
        float bob=walking?(quiet?.004f:.009f):.0015f;
        sway=Vector3.Lerp(sway,new Vector3(-look.x,-look.y,0)*.00035f,1-Mathf.Exp(-12*dt));
        sway=Vector3.ClampMagnitude(sway,.025f);
        kick=Vector3.Lerp(kick,Focused?new Vector3(-.012f,.012f,.02f):Vector3.zero,1-Mathf.Exp(-9*dt));
        hand.localPosition=new Vector3(.142f,-.076f,.285f)+sway+kick+new Vector3(Mathf.Sin(stride*.5f)*bob,-Mathf.Abs(Mathf.Cos(stride*.5f))*bob+Mathf.Sin(Time.time*1.6f)*.0018f,0);
        hand.localRotation=Quaternion.Euler(-2-sway.y*220,-9+sway.x*260,-10-sway.x*300);
    }

    /// 收場時把提燈放下去，不擋鏡頭。
    internal void Lower(float t) => hand.localPosition+=Vector3.down*.5f*Mathf.SmoothStep(0,1,t);

    /// 目標是否落在聚焦光束中心。
    internal bool Hits(Vector3 world,float angle,float range)
    {
        Vector3 d=world-transform.position;
        return Beam>.6f && d.magnitude<range && Vector3.Angle(transform.forward,d)<angle;
    }

    void OnDestroy() { Destroy(coneMesh); }
}
