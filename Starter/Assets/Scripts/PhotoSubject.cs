using UnityEngine;

public sealed class PhotoSubject : MonoBehaviour
{
    public string displayName;
    public Renderer[] boundsRenderers;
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
