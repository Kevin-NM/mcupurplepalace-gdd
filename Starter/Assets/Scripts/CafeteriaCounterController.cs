using UnityEngine;

public sealed class CafeteriaCounterController : MonoBehaviour, IClickable
{
    public bool CanClick => false;
    public void OnClick(Vector3 hitPoint) { }
    public void Lock() { }
    public void Close() { }
}
