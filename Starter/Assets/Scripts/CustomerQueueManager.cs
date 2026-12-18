using UnityEngine;

public sealed class CustomerQueueManager : MonoBehaviour
{
    [Range(0, 1)] public float waitingPatienceRate = 1;
    public CafeteriaOrderData? Front { get; private set; }
    public event System.Action<bool> CustomerLeft;
    public void ResetRound() { }
    public void Tick(float dt) { }
    public void ServeFront() { }
}
