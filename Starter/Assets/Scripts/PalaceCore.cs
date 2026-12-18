using UnityEngine;

public class PalaceCore : MonoBehaviour, IClickable
{
    public PalaceId palace;
    [Min(1)] public int hitsToDestroy = 3;
    public Light coreLight;
    public GameObject breakFx;
    public bool bob = true;
    public float bobHeight = 0.15f;
    public float spinSpeed = 30f;
    public bool fitBoxCollider = true;

    public bool IsDestroyed { get; private set; }
    public int HitsLeft { get; private set; }
    public bool CanClick => isActiveAndEnabled && !IsDestroyed && PlayerContext.Zone == palace;

    private static readonly Color Purple = new(0.7f, 0.3f, 1f);
    private Vector3 origin, initialScale;
    private float intensity, lastHit = float.NegativeInfinity;
    private IInfoDisplay display;
    private Renderer[] visuals;
    private bool finished;

    private CircuitPanel circuit;

    private void Awake()
    {
        hitsToDestroy = Mathf.Max(1, hitsToDestroy);
        HitsLeft = hitsToDestroy;
        origin = transform.localPosition;
        initialScale = transform.localScale;
        visuals = GetComponentsInChildren<Renderer>(true);
        if (fitBoxCollider) FitCollider();

        if (!coreLight)
        {
            coreLight = new GameObject("CoreLight").AddComponent<Light>();
            coreLight.transform.SetParent(transform, false);
            coreLight.type = LightType.Point;
            coreLight.color = Purple;
            coreLight.range = 6f;
            coreLight.intensity = 3f;
        }
        intensity = coreLight.intensity;
        display = GetComponentInChildren<IInfoDisplay>(true);
        RefreshInfo();
    }

    private void FitCollider()
    {
        foreach (var mesh in GetComponentsInChildren<MeshCollider>(true))
            mesh.enabled = false;
        foreach (var existing in GetComponents<Collider>())
            if (existing.enabled) return;

        // 將各模型包圍盒的八個角直接轉到核心座標，保留子物件的旋轉、偏移和縮放。
        Bounds bounds = default;
        bool found = false;
        foreach (var visual in visuals)
        {
            var matrix = transform.worldToLocalMatrix * visual.localToWorldMatrix;
            var local = visual.localBounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y,
                    (i & 4) == 0 ? local.min.z : local.max.z);
                var point = matrix.MultiplyPoint3x4(corner);
                if (!found) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
                found = true;
            }
        }
        if (!found) return;
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = Vector3.Max(bounds.size, Vector3.one * 0.001f);
    }

    private void RefreshInfo() =>
        display?.SetInfo(palace == PalaceId.Info ? "迴路主機" : "感染核心",
            palace == PalaceId.Info ? "左鍵接通電路" : $"點擊破壞 {HitsLeft}/{hitsToDestroy}", Purple);

    private void OnGUI() => circuit?.Draw();
    private void OnDisable() => circuit?.Close();

    private void LateUpdate()
    {
        if (circuit == null || !circuit.IsOpen) return;
        if (PlayerContext.Zone != palace) circuit.Close();
        else if (circuit.Tick()) ApplyHit(true);
    }

    private void Update()
    {
        if (finished) return;
        float elapsed = Time.time - lastHit;
        if (IsDestroyed && elapsed >= 0.5f)
        {
            transform.localScale = Vector3.zero;
            foreach (var visual in visuals) visual.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            coreLight.enabled = false;
            finished = true;
            GameEvents.RaiseCoreDestroyed(palace);
            return;
        }

        if (!IsDestroyed)
        {
            if (bob) transform.localPosition = origin + Vector3.up * (bobHeight * Mathf.Sin(Time.time * 2f));
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f);
        }
        coreLight.intensity = intensity * (elapsed < 0.15f ? 3f : 1f + 0.2f * Mathf.Sin(Time.time * 2f));
        float pulse = Mathf.Lerp(1.15f, 1f, elapsed / 0.2f);
        float shrink = IsDestroyed ? Mathf.Clamp01(1f - elapsed / 0.5f) : 1f;
        transform.localScale = initialScale * (pulse * shrink);
    }

    public void OnClick(Vector3 hitPoint)
    {
        if (!CanClick) return;
        if (palace == PalaceId.Info)
        {
            circuit ??= new CircuitPanel();
            circuit.Open();
            return;
        }
        ApplyHit(false);
    }

    private void ApplyHit(bool complete)
    {
        HitsLeft = complete ? 0 : HitsLeft - 1;
        IsDestroyed = HitsLeft == 0;
        RefreshInfo();
        lastHit = Time.time;
        coreLight.intensity = intensity * 3f;
        if (IsDestroyed && breakFx)
        {
            var bounds = visuals.Length > 0 ? visuals[0].bounds : new Bounds(transform.position, Vector3.zero);
            foreach (var visual in visuals) bounds.Encapsulate(visual.bounds);
            Instantiate(breakFx, bounds.center, Quaternion.identity);
        }
        transform.localScale = initialScale * 1.15f;
    }
}
