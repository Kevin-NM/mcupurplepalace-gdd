using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BuildingInfection))]
public sealed class PurificationDirector : MonoBehaviour
{
    public GameObject infectedStudents, restoredStudents;
    public ParticleSystem mist;
    public Transform focus;
    static PurificationDirector active;
    public static bool Playing => active != null;
    Transform view;
    Quaternion original;
    Vector3 originalPosition;
    WeatherDemo demo;
    Vector3 rest;
    BuildingInfection building;

    void Start()
    {
        building = GetComponent<BuildingInfection>();
        demo = FindFirstObjectByType<WeatherDemo>();
        if (!infectedStudents && !restoredStudents)
        {
            infectedStudents = Students(false);
            restoredStudents = Students(true);
        }
        if (infectedStudents) rest = infectedStudents.transform.localPosition;
        SetStudents(building.IsPurified);
    }

    GameObject Students(bool clean)
    {
        var group = new GameObject(clean ? "Campus Friends" : "Lost Students");
        group.transform.SetParent(transform, false);
        for (int i = -1; i <= 1; i += 2)
        {
            var feet = building.palace == PalaceId.Design
                ? new Vector3(i*1.65f, 3.3f, -6.75f)
                : new Vector3(i*1.22f, 0, -3.1f);
            var tint = clean ? (i < 0 ? new Color(.2f,.85f,.74f) : new Color(1,.55f,.2f))
                             : new Color(.43f,.37f,.52f);
            Part(PrimitiveType.Capsule, feet + Vector3.up*.43f, new Vector3(.38f,.43f,.38f), tint);
            Part(PrimitiveType.Sphere, feet + Vector3.up*.98f, Vector3.one*.43f,
                clean ? new Color(1,.81f,.65f) : tint);
            for (int eye = -1; eye <= 1; eye += 2)
                Part(PrimitiveType.Sphere, feet + new Vector3(.08f*eye,.98f,-.2f), Vector3.one*.05f, Color.black);
        }
        return group;

        void Part(PrimitiveType type, Vector3 pos, Vector3 size, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.GetComponent<Collider>().enabled = false;
            part.transform.SetParent(group.transform, false);
            part.transform.localPosition = pos;
            part.transform.localScale = size;
            if (demo) demo.Tint(part.GetComponent<Renderer>(), color);
        }
    }

    public void SetStudents(bool clean)
    {
        if (infectedStudents) infectedStudents.SetActive(!clean);
        if (restoredStudents) restoredStudents.SetActive(clean);
    }

    void Update()
    {
        if (infectedStudents && infectedStudents.activeSelf)
            infectedStudents.transform.localPosition = rest + Vector3.right * (.024f*Mathf.Sin(Time.time*46));
    }

    void Burst(Vector3 center)
    {
        if (mist) { mist.Play(); return; }
        var fx = new GameObject("Violet Mist");
        fx.transform.position = center;
        var ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.startSize = new ParticleSystem.MinMaxCurve(.09f, .32f);
        main.startSpeed = 2;
        main.startLifetime = .85f;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,1,1,0));
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (demo) demo.Tint(renderer, new Color(.76f,.38f,1));
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        ps.Play();
        ps.Emit(70);
        Destroy(fx, 1.2f);
    }

    public static bool Begin(PalaceId id)
    {
        if (Playing || !Camera.main) return false;
        foreach (var d in FindObjectsByType<PurificationDirector>(FindObjectsSortMode.None))
            if (d.isActiveAndEnabled && d.building && d.building.palace == id)
            {
                d.StartCoroutine(d.Sequence());
                return true;
            }
        return false;
    }

    IEnumerator Sequence()
    {
        active = this;
        view = Camera.main.transform;
        original = view.localRotation;
        originalPosition = view.localPosition;
        var origin = view.position;
        var wide = origin - transform.forward * 3.4f;
        var start = view.rotation;
        var center = focus ? focus.position : transform.TransformPoint(new Vector3(0,
            building.palace == PalaceId.Design ? 3.5f : 1.9f, -2.95f));
        var aim = Quaternion.LookRotation(center - wide);
        float begin = Time.time;
        bool burst = false;
        var music = FindFirstObjectByType<PalaceMusic>();
        try
        {
            while (view)
            {
                float t = Time.time - begin;
                float weight = Mathf.SmoothStep(0,1,Mathf.Min(t/.34f,(1.8f-t)/.32f));
                view.rotation = Quaternion.Slerp(start, aim, weight);
                if (!burst || t > 1.45f) view.position = Vector3.Lerp(origin, wide, weight);
                if (!burst && t >= .34f)
                {
                    burst = true;
                    Burst(center);
                    JuiceFeedbackHelper.MicroShake();
                }
                if (t >= 1.28f)
                {
                    if (!building.IsPurified) building.Purify(true);
                    if (music) music.OpenLobby((t-1.28f)/.52f);
                }
                if (t >= 1.8f) break;
                yield return null;
            }
        }
        finally { Release(); }
    }

    void Release()
    {
        if (active != this) return;
        if (view) view.SetLocalPositionAndRotation(originalPosition, original);
        active = null;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        Release();
    }
}
