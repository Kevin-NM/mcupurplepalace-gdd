using UnityEngine;

public sealed class PhotoSubject : MonoBehaviour
{
    public string displayName;
    public Renderer[] boundsRenderers;
    internal Transform head, tail, leftPaw, rightPaw, leftWing, rightWing;

    internal void Pose(float seconds, float leap = 0, float crouch = 0)
    {
        if (leftWing)
        {
            float fold = 18 + 29 * Mathf.Sin(seconds * 16);
            leftWing.localRotation = Quaternion.Euler(0, fold, 0);
            rightWing.localRotation = Quaternion.Euler(0, -fold, 0);
        }
        if (head) head.localRotation = Quaternion.Euler(0,0,9 + 13 * Mathf.Sin(seconds * 5));
        if (!tail) return;
        tail.localRotation = Quaternion.Euler(0,0,17 * Mathf.Sin(seconds * 9));
        transform.localScale = new Vector3(1 + .15f*crouch, 1 - .24f*crouch, 1);
        leftPaw.localPosition = new Vector3(-.19f - .11f*leap,-.36f + .19f*leap,-.12f);
        rightPaw.localPosition = new Vector3(.19f + .15f*leap,-.36f + .54f*leap,-.18f);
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
