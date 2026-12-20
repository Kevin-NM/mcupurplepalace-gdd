using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
namespace MingChuan.Level17_FinalBoss
{
internal sealed class FinalBossEntity
{
    readonly Transform root, body, mask, left, right, core, veil;
    readonly Dictionary<Color,Material> paper = new();
    readonly AudioSource source;
    readonly AudioClip[] notes = new AudioClip[5];
    float recoil, slam;
    public static readonly Color Plum = new(.28f,.12f,.45f), Violet = new(.81f,.21f,1f), Gold = new(1,.78f,.12f);
    public Vector3 Target => core.position;
    public Vector3 Face => mask.position;

    public Transform Fold(Vector3 position, Vector3 size, Color color, Transform parent = null,
        PrimitiveType shape = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(shape);
        var collider = go.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        var t = go.transform;
        t.SetParent(parent ? parent : root, false);
        t.localPosition = position;
        t.localScale = size;
        if (!paper.TryGetValue(color, out var mat))
        {
            mat = new Material(Resources.Load<Material>("FogPaper"));
            mat.SetColor("_BaseColor",color);
            paper[color] = mat;
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return t;
    }

    public Transform Group(string name, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root,false);
        t.localPosition = position;
        return t;
    }

    public FinalBossEntity(Transform arena)
    {
        root = arena;
        source = arena.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        body = Group("期末巨獸",new(0,0,17.5f));
        Fold(new(0,4,0),new(4,4,2),Plum,body).localRotation = Quaternion.Euler(0,0,45);
        Fold(new(0,7,0),new(5,3,2.5f),Plum,body);
        mask = Fold(new(0,7,-1.3f),new(5,2.65f,.2f),new Color(1,.88f,.75f),body);
        core = Fold(new(0,4,-1.3f),Vector3.one*1.5f,Gold,body);
        Transform Hand(int side)
        {
            Fold(new(side*2,8,0),new(1,3,1),Violet,body).localRotation = Quaternion.Euler(0,0,-side*28);
            Fold(new(side*1.1f,7,-1.55f),new(1.5f,.4f,.15f),Color.red,body).localRotation = Quaternion.Euler(0,0,side*22);
            var hand = Fold(new(side*4,4,0),new(2,2,2),Plum,body);
            for (int i=-1;i<=1;i++) Fold(new(i*.33f,-.5f,-.25f),new(.28f,.7f,.6f),Violet,hand);
            return hand;
        }
        left = Hand(-1);
        right = Hand(1);
        veil = Group("龜山濃霧",new(0,4,14));
        for(int i=0;i<12;i++)
            Fold(new(0,i*.8f-4,0),new(12,.58f,.1f),new Color(.57f,.48f,.79f),veil);
    }

    public void Tick(float time,float dt,bool hidden,bool exposed,int phase)
    {
        body.gameObject.SetActive(phase<=3);
        mask.gameObject.SetActive(phase==1);
        core.gameObject.SetActive(exposed || phase==3);
        veil.gameObject.SetActive(hidden);
        veil.localPosition = new(Mathf.Sin(time)*1.8f,4,14);
        recoil = Mathf.Max(0,recoil-dt*3);
        slam = Mathf.Max(0,slam-dt*2);
        body.localPosition = new(0,Mathf.Sin(time*3)*.21f+recoil,17.5f+recoil);
        core.localRotation = Quaternion.Euler(0,time*100,45);
        left.localPosition = new(-4,4+Mathf.Sin(time*4)-slam*2.5f,0);
        right.localPosition = new(4,4-Mathf.Sin(time*4)-slam*2.5f,0);
    }

    public void Sound(int i)
    {
        if (i==0) slam=1;
        if (i==1) recoil=.8f;
        if (!notes[i])
        {
            float hz = i switch {0=>85,1=>630,2=>370,3=>140,_=>65};
            var samples = new float[i==3 ? 55125 : i==4 ? 22050 : 6500];
            for(int n=0;n<samples.Length;n++)
            {
                float u=(float)n/samples.Length;
                float angle=2*Mathf.PI*hz*n/22050f*(1+u*(i==3 ? 1.7f : -.26f));
                samples[n]=.25f*(Mathf.Sin(angle)+.35f*Mathf.Sin(angle*2.01f))*(1-u);
            }
            notes[i]=AudioClip.Create("紙雕迴音",samples.Length,1,22050,false);
            notes[i].SetData(samples,0);
        }
        source.PlayOneShot(notes[i]);
    }
    public void StopCharge() => source.Stop();
    public void Dispose()
    {
        foreach(var m in paper.Values) Object.Destroy(m);
        foreach(var clip in notes) if(clip) Object.Destroy(clip);
    }
}
}
