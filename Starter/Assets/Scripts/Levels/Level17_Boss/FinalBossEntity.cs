using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
namespace MingChuan.Level17_FinalBoss
{
internal sealed partial class FinalBossEntity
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
        BuildNight();
        mask = Scholar();
        core = Fold(new(0,4,-1.3f),Vector3.one*1.5f,Gold,body);
        Transform Hand(int side)
        {
            var hand = Orb(new(side*4,4,0),new(2.2f,2,1.75f),Ink,body);
            Orb(new(0,.04f,-.08f),new(.94f,.88f,.94f),Plum,hand);
            for (int i=-1;i<=1;i++)
            {
                Orb(new(i*.28f,-.23f,-.35f),new(.32f,.62f,.45f),Iris,hand);
                Orb(new(i*.28f,-.46f,-.48f),new(.18f,.28f,.2f),Cream,hand);
            }
            Fold(new(0,.13f,-.55f),new(.19f,.23f,.06f),Gold,hand).localRotation=Quaternion.Euler(0,0,45);
            return hand;
        }
        left = Hand(-1);
        right = Hand(1);
        veil = Group("龜山濃霧",new(0,4,14));
        for(int i=0;i<26;i++)
            Orb(new(4.1f*Mathf.Sin(i*2.4f),i*.34f-3.65f,0),new(4.6f,1.6f,.6f),
                i%2==0?Iris:Plum,veil);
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
        body.localRotation=Quaternion.Euler(-recoil*12,Mathf.Sin(time*2)*6,Mathf.Sin(time)*2);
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
