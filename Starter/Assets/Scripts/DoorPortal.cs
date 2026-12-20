using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

public enum PortalMode { Entrance, Exit }

[RequireComponent(typeof(Collider))]
public class DoorPortal : MonoBehaviour, IClickable
{
    public PalaceId palace;
    public PortalMode mode = PortalMode.Entrance;
    public Transform palaceSpawn;
    public Transform outdoorReturn;
    public float returnDelay = 1f;
    public float purifyDelay = 0.6f;
    public GameObject caughtFlash;

    public bool IsCompleted { get; private set; }
    public bool CanClick => isActiveAndEnabled && (mode == PortalMode.Exit || !pendingPurification && !PurificationDirector.Playing);

    private static readonly Dictionary<PalaceId, DoorPortal> entrances = new();
    private static float nextTeleport;
    private bool returning;
    private bool pendingPurification;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        entrances.Clear();
        nextTeleport = 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        debugFrame = -1;
#endif
    }

    public static DoorPortal GetEntrance(PalaceId id) =>
        entrances.TryGetValue(id, out var door) ? door : null;

    private void OnEnable()
    {
        if (mode != PortalMode.Entrance) return;
        entrances[palace] = this;
        GameEvents.PlayerCaught += OnCaught;
        GameEvents.CoreDestroyed += OnDestroyed;
        if (pendingPurification) StartCoroutine(Purify());
        else if (returning) StartCoroutine(ReturnAfterDelay());
    }

    private void OnDisable()
    {
        if (GetEntrance(palace) == this) entrances.Remove(palace);
        GameEvents.PlayerCaught -= OnCaught;
        GameEvents.CoreDestroyed -= OnDestroyed;
        StopAllCoroutines();
        if (caughtFlash) caughtFlash.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (PlayerContext.IsPlayer(other)) Use();
    }

    public void OnClick(Vector3 hitPoint) => Use();

    public void Use()
    {
        if (mode == PortalMode.Entrance) EnterPalace();
        else ExitToOutdoor();
    }

    private static bool Travel(Transform target, PalaceId zone)
    {
        if (!target || !PlayerContext.Root || Time.time < nextTeleport) return false;
        nextTeleport = Time.time + 0.75f;
        PlayerContext.Teleport(target);
        PlayerContext.SetZone(zone);
        return true;
    }

    public void EnterPalace()
    {
        if (mode == PortalMode.Entrance && CanClick && !returning)
        {
            if (IsCompleted && Time.time >= nextTeleport)
            {
                if (palace == PalaceId.Info) FindFirstObjectByType<InfoPalaceManager>()?.Replay();
                if (palace == PalaceId.Design) FindFirstObjectByType<DesignGalleryManager>()?.Replay();
                if (palace == PalaceId.Dining) FindFirstObjectByType<CafeteriaCounterController>()?.Replay();
                IsCompleted = false;
            }
            Travel(palaceSpawn, palace);
        }
    }

    public void ExitToOutdoor()
    {
        var entrance = GetEntrance(palace);
        if (isActiveAndEnabled && entrance && !entrance.returning)
            Travel(entrance.outdoorReturn, PalaceId.None);
    }

    private void OnCaught(PalaceId id)
    {
        if (id != palace || returning || IsCompleted) return;
        if (Travel(palaceSpawn, palace) && caughtFlash) StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        caughtFlash.SetActive(true);
        yield return new WaitForSeconds(0.3f);
        if (caughtFlash) caughtFlash.SetActive(false);
    }

    private void OnDestroyed(PalaceId id)
    {
        if (id != palace || returning || IsCompleted || !outdoorReturn) return;
        returning = true;
        StartCoroutine(ReturnAfterDelay());
    }

    private IEnumerator ReturnAfterDelay()
    {
        yield return new WaitForSeconds(returnDelay);
        while (Time.time < nextTeleport) yield return null;
        returning = false;
        if (!Travel(outdoorReturn, PalaceId.None)) yield break;
        IsCompleted = true;
        pendingPurification = true;
        yield return Purify();
    }

    private IEnumerator Purify()
    {
        // Keep completion independent of the camera and optional visual effects.
        yield return new WaitForSeconds(PurificationDirector.Begin(palace) ? .48f : purifyDelay);
        pendingPurification = false;
        GameEvents.RaisePalacePurified(palace);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static int debugFrame = -1;

    private void Update()
    {
        if (mode != PortalMode.Entrance || IsCompleted || returning || debugFrame == Time.frameCount ||
            Keyboard.current == null || !Keyboard.current.f8Key.wasPressedThisFrame) return;
        foreach (var pair in entrances)
            if (pair.Key < palace && !pair.Value.IsCompleted) return;

        debugFrame = Time.frameCount;
        GameEvents.RaiseCoreDestroyed(palace);
    }
#endif

    private void OnDrawGizmos()
    {
        if (mode != PortalMode.Entrance) return;
        if (palaceSpawn) Gizmos.DrawLine(transform.position, palaceSpawn.position);
        if (outdoorReturn) Gizmos.DrawLine(transform.position, outdoorReturn.position);
    }
}
