using UnityEngine;

public sealed class PhotoSubject : MonoBehaviour
{
    public string displayName;
    public Renderer[] boundsRenderers;
    internal Transform leftWing, rightWing;
    Transform[] frames;
    Renderer[][] renderers;
    int current = -1;

    internal void SetFrames(params Transform[] cards)
    {
        frames = cards;
        renderers = new Renderer[cards.Length][];
        for (int i=0; i<cards.Length; i++)
        {
            renderers[i] = cards[i].GetComponentsInChildren<Renderer>();
            cards[i].gameObject.SetActive(false);
        }
        ShowFrame(0);
    }

    internal void ShowFrame(int index)
    {
        if (frames == null || current == index) return;
        if (current >= 0) frames[current].gameObject.SetActive(false);
        current = index;
        frames[index].gameObject.SetActive(true);
        boundsRenderers = renderers[index];
    }

    // Choose the visible side before the shutter evaluates the current bounds.
    internal void FaceViewer(float seconds)
    {
        var eye = transform.InverseTransformPoint(PlayerContext.HeadPosition);
        bool profile = IsPerforming && Mathf.Abs(eye.z) < .65f*Mathf.Abs(eye.x);
        ShowFrame(profile ? 4 : (IsPerforming ? 2 : 0) + (eye.z > 0 ? 1 : 0));
        float yaw = profile ? (eye.x > 0 ? -90 : 90) : eye.z > 0 ? 180 : 0;
        frames[current].localRotation = Quaternion.Euler(0,yaw,8*Mathf.Sin(seconds*5));
        frames[current].localScale = profile && eye.x < 0 ? new Vector3(-1,1,1) : Vector3.one;
    }

    internal void Pose(float seconds)
    {
        if (leftWing)
        {
            float fold = 18 + 29 * Mathf.Sin(seconds * 16);
            leftWing.localRotation = Quaternion.Euler(0, fold, 0);
            rightWing.localRotation = Quaternion.Euler(0, -fold, 0);
        }
    }
    [TextArea] public string idleHint;
    public bool IsPerforming { get; private set; }
    public string Hint { get; private set; }
    public Bounds WorldBounds
    {
        get
        {
            if (boundsRenderers == null || boundsRenderers.Length == 0)
                boundsRenderers = GetComponentsInChildren<Renderer>();
            var bounds = boundsRenderers[0].bounds;
            for (int i = 1; i < boundsRenderers.Length; i++)
                bounds.Encapsulate(boundsRenderers[i].bounds);
            return bounds;
        }
    }
    public bool Owns(Collider other) => other && other.transform.IsChildOf(transform);
    public void SetPerforming(bool performing, string hint = null)
    {
        IsPerforming = performing;
        Hint = hint ?? idleHint;
    }
}
