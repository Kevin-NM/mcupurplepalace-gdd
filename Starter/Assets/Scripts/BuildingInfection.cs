using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BuildingInfection : MonoBehaviour
{
    public PalaceId palace;
    public string displayName = "資訊大樓";
    public Material infectedMaterial;
    public Material cleanMaterial;
    public Renderer[] targets;
    public Light infectionLight;
    public GameObject infectionFx;
    public float purifyDuration = 2f;
    public GameObject winBanner;
    public Color infectedColor = new Color(0.75f, 0.35f, 1f);
    public Color cleanColor = new Color(0.3f, 1f, 0.45f);
    public bool IsPurified { get; private set; }

    static readonly List<BuildingInfection> buildings = new();
    static bool announced;
    public static int TotalCount => buildings.Count;
    public static int PurifiedCount => buildings.Count(b => b.IsPurified);

    readonly Dictionary<Renderer, Material[]> originals = new();
    IInfoDisplay sign;
    float intensity;
    Coroutine transition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry()
    {
        buildings.Clear();
        announced = false;
    }

    void Awake()
    {
        if (!GetComponent<PurificationDirector>()) gameObject.AddComponent<PurificationDirector>();
        if (targets == null || targets.Length == 0)
            targets = GetComponentsInChildren<MeshRenderer>(true);

        foreach (var target in targets)
            if (target) originals[target] = target.sharedMaterials;

        sign = GetComponentInChildren<IInfoDisplay>(true);
        if (infectionLight) intensity = infectionLight.intensity;
        if (winBanner) winBanner.SetActive(false);
    }

    void OnEnable()
    {
        buildings.Add(this);
        GameEvents.PalacePurified += OnPalacePurified;
        GameEvents.AllPurified += ShowBanner;
    }

    void OnDisable()
    {
        buildings.Remove(this);
        GameEvents.PalacePurified -= OnPalacePurified;
        GameEvents.AllPurified -= ShowBanner;
        if (transition != null) SetInfected();
        if (buildings.Count == 0) announced = false;
    }

    void Start() => SetInfected();

    void Update()
    {
        if (infectionLight && !IsPurified)
            infectionLight.intensity = intensity * Mathf.Lerp(0.5f, 1f, Mathf.PingPong(Time.time * 0.6f, 1f));
    }

    void OnPalacePurified(PalaceId id)
    {
        if (id == palace) Purify();
    }

    void ShowBanner()
    {
        if (!winBanner) return;
        // The passport supplies the localized celebration while the banner remains the scene's completion flag.
        var legacy = winBanner.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (legacy && FindFirstObjectByType<CampusPassport>()) legacy.enabled = false;
        winBanner.SetActive(true);
    }

    void Apply(Renderer target, Material material)
    {
        if (!target) return;
        var slots = originals[target];
        target.sharedMaterials = material ? Enumerable.Repeat(material, slots.Length).ToArray() : slots;
    }

    void StopTransition()
    {
        if (transition != null) StopCoroutine(transition);
        transition = null;
    }

    public void SetInfected()
    {
        StopTransition();
        IsPurified = false;
        GetComponent<PurificationDirector>()?.SetStudents(false);
        announced = false;
        foreach (var building in buildings)
            if (building.winBanner) building.winBanner.SetActive(false);
        foreach (var target in originals.Keys) Apply(target, infectedMaterial);
        if (infectionLight) infectionLight.enabled = true;
        if (infectionFx) infectionFx.SetActive(true);
        sign?.SetInfo(displayName, "感染中", infectedColor);
    }

    [ContextMenu("Test Purify")]
    void TestPurify() => Purify();

    public void Purify(bool instant = false)
    {
        if (!isActiveAndEnabled || IsPurified || (transition != null && !instant)) return;
        StopTransition();
        if (!instant && purifyDuration > 0 && originals.Count > 0)
            transition = StartCoroutine(FadeUp());
        else
        {
            foreach (var target in originals.Keys) Apply(target, cleanMaterial);
            Finish();
        }
    }

    IEnumerator FadeUp()
    {
        var ordered = originals.Keys.Where(r => r).OrderBy(r => r.bounds.min.y).ToArray();
        float start = Time.time;
        for (int i = 0; i < ordered.Length; i++)
        {
            float duration = PurificationDirector.Playing ? .72f : purifyDuration;
            float due = start + duration * (i + 1) / ordered.Length;
            while (Time.time < due) yield return null;
            Apply(ordered[i], cleanMaterial);
        }
        transition = null;
        Finish();
    }

    void Finish()
    {
        IsPurified = true;
        GetComponent<PurificationDirector>().SetStudents(true);
        if (infectionLight) infectionLight.enabled = false;
        if (infectionFx) infectionFx.SetActive(false);
        sign?.SetInfo(displayName, "已淨化", cleanColor);
        if (MingChuan.CampusCore.CampusZoneRegistry.Instance || announced || PurifiedCount != TotalCount) return;
        announced = true;
        GameEvents.RaiseAllPurified();
    }
}
