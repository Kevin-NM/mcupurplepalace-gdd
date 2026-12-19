using System;
using UnityEngine;

public enum GalleryPropKind { Fan, Spotlight, YarnLauncher, MasterConsole }

public sealed class GalleryPropInteractable : MonoBehaviour, IClickable
{
    public GalleryPropKind kind;
    public string prompt;
    public PhotoSubject subject;
    public Transform mover, yarn;
    public Transform[] path;
    public Renderer indicator;
    public Light beam;
    internal GameObject pool;
    public float windup, duration = 6f, arcHeight = 1.1f;
    public GalleryPropInteractable requires;
    public bool Unlocked { get; set; }
    public bool IsActive { get; private set; }
    public bool IsReady { get; private set; }
    public float Remaining => IsActive ? Mathf.Max(0, length + (finale ? 0 : windup) - (Time.time - started)) : 0;
    public bool CanClick => isActiveAndEnabled && Unlocked && !IsActive && !IsReady &&
                            PlayerContext.Zone == PalaceId.Design;
    public event Action<GalleryPropInteractable> Activated;

    Vector3 home;
    Quaternion rest, aligned;
    float started, length;
    bool initialized, finale, onRight;
    float landUntil;
    static readonly Color Off = new(.23f, .17f, .26f);
    Color lastColor;
    MaterialPropertyBlock tint;

    public void OnClick(Vector3 hitPoint)
    {
        if (CanClick) Activated?.Invoke(this);
    }

    public void ResetProp()
    {
        if (!initialized)
        {
            if (subject)
            {
                home = subject.transform.localPosition;
                rest = subject.transform.localRotation;
            }
            if (mover) aligned = mover.localRotation;
            initialized = true;
        }
        IsActive = IsReady = onRight = false;
        if (mover) mover.localRotation = aligned;
        if (beam) beam.enabled = false;
        if (yarn) yarn.gameObject.SetActive(false);
        if (kind == GalleryPropKind.Spotlight)
        {
            Aim(0);
            return;
        }
        subject.transform.SetLocalPositionAndRotation(home, rest);
        subject.Pose(0);
        subject.ShowFrame(0);
        landUntil = 0;
        subject.SetPerforming(false, kind == GalleryPropKind.YarnLauncher ? CatHint : null);
    }

    string CatHint => requires && requires.IsReady
        ? "按下毛球彈射器，等牠跳起來再拍"
        : "舞台太暗了！先把聚光燈轉向中央";

    public void Play(float seconds, bool loop)
    {
        if (!initialized) ResetProp();
        started = Time.time;
        length = seconds;
        finale = loop;
        IsActive = true;
        if (kind == GalleryPropKind.Spotlight)
        {
            if (beam) beam.enabled = true;
            if (finale) Aim(1);
        }
    }

    void Aim(float amount)
    {
        if (mover)
            mover.localRotation = Quaternion.AngleAxis(-60 * (1 - amount), Vector3.up) * aligned;
        IsReady = amount >= 1;
        if (pool) pool.SetActive(IsReady);
    }

    void Update()
    {
        if (indicator)
        {
            tint ??= new MaterialPropertyBlock();
            Color color = IsReady ? Color.cyan : IsActive ? Color.white :
                Unlocked ? Color.Lerp(new Color(1,.27f,.6f), Color.yellow, .5f + .5f * Mathf.Sin(Time.time * 5)) : Off;
            if (color != lastColor)
            {
                lastColor = color;
                tint.SetColor("_BaseColor", color);
                tint.SetColor("_EmissionColor", color == Off ? Color.black : color);
                indicator.SetPropertyBlock(tint);
            }
        }
        if (!IsActive)
        {
            if (kind == GalleryPropKind.MasterConsole && PlayerContext.Zone == PalaceId.Design)
                subject.FaceViewer(0);
            if (landUntil > 0 && Time.time >= landUntil)
            {
                landUntil = 0;
                subject.ShowFrame(0);
            }
            return;
        }
        float t = Time.time - started - (finale ? 0 : windup);
        if (t < 0)
        {
            if (kind == GalleryPropKind.YarnLauncher)
            {
                float crouch = Mathf.SmoothStep(0, 1, 1 + t / windup);
                subject.ShowFrame(1);
                subject.transform.localPosition = CatPosition(onRight ? 1 : 0) - Vector3.up * (.018f * crouch);
                if (yarn) {
                    yarn.gameObject.SetActive(true);
                    yarn.localPosition = Vector3.up * (.58f + .035f * Mathf.Sin(t * 35));
                }
            }
            return;
        }
        if (t >= length)
        {
            IsActive = false;
            if (kind == GalleryPropKind.Spotlight)
            {
                Aim(1);
                if (subject && !subject.IsPerforming)
                    subject.SetPerforming(false, "按下毛球彈射器，等牠跳起來再拍");
            }
            else if (kind == GalleryPropKind.YarnLauncher)
            {
                if (!finale) onRight = !onRight;
                subject.ShowFrame(4);
                landUntil = Time.time + .32f;
                subject.transform.SetLocalPositionAndRotation(CatPosition(onRight ? 1 : 0), rest);
                subject.SetPerforming(false, CatHint);
                if (yarn) yarn.gameObject.SetActive(false);
            }
            else ResetProp();
            return;
        }

        switch (kind)
        {
            case GalleryPropKind.Fan:
                subject.Pose(t);
                if (mover) mover.localRotation = aligned * Quaternion.AngleAxis(720 * t, Vector3.forward);
                float lift = Mathf.SmoothStep(0, 1, Mathf.Min(t, length - t) * 2);
                Vector3 orbit = new(.46f * Mathf.Sin(t * 3), .95f + .14f * Mathf.Sin(t * 5), .25f * Mathf.Cos(t * 3));
                subject.transform.SetLocalPositionAndRotation(home + orbit * lift,
                    rest * Quaternion.Euler(0, 120 * t, 14 * Mathf.Sin(t * 6)));
                subject.SetPerforming(true);
                break;
            case GalleryPropKind.Spotlight:
                Aim(finale ? 1 : Mathf.SmoothStep(0, 1, t / length));
                if (subject && !subject.IsPerforming && IsReady)
                    subject.SetPerforming(false, "按下毛球彈射器，等牠跳起來再拍");
                break;
            case GalleryPropKind.YarnLauncher:
                float phase = finale ? Mathf.PingPong(t / duration, 1) : t / length;
                float x = onRight ? 1 - phase : phase;
                float progress = finale ? Mathf.Repeat(t / duration,1) : phase;
                subject.ShowFrame(progress < .28f ? 2 : progress < .9f ? 3 : 4);
                subject.transform.localPosition = CatPosition(x) + Vector3.up * (4 * arcHeight * x * (1 - x));
                subject.transform.localRotation = rest * Quaternion.AngleAxis((.5f - x) * 30, Vector3.forward);
                if (yarn)
                {
                    yarn.gameObject.SetActive(true);
                    yarn.position = subject.transform.position - subject.transform.parent.forward * .4f
                        + Vector3.up * .57f + Vector3.right * (.27f * (onRight ? -1 : 1));
                    yarn.Rotate(0, 0, 360 * Time.deltaTime);
                }
                subject.SetPerforming(finale || (requires && requires.IsReady), CatHint);
                break;
            case GalleryPropKind.MasterConsole:
                subject.transform.localPosition = home + Vector3.up * (.22f * Mathf.Sin(t * Mathf.PI / 2) * Mathf.Sin(t * Mathf.PI / 2));
                subject.transform.localRotation = rest * Quaternion.AngleAxis(t * 90, Vector3.up);
                subject.SetPerforming(true);
                subject.FaceViewer(t);
                break;
        }
    }

    Vector3 CatPosition(float x)
    {
        if (path != null && path.Length >= 2 && path[0] && path[1])
            return subject.transform.parent.InverseTransformPoint(
                Vector3.Lerp(path[0].position, path[1].position, x));
        return home + Vector3.right * (1.04f * x);
    }
}
