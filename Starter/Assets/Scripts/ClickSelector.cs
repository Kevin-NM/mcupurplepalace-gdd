using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Camera))]
public class ClickSelector : MonoBehaviour
{
    public float maxDistance = 5f;
    public LayerMask hitMask = ~0;
    public Image crosshair;
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(1f, 0.85f, 0.2f);
    public IClickable Hovered { get; private set; }

    private readonly List<IClickable> targets = new List<IClickable>();
    private Camera view;
    private bool wasLocked;

    private void Awake()
    {
        view = GetComponent<Camera>();
        if (!GetComponent<MingChuan.CampusCore.CampusZoneRegistry>())
            gameObject.AddComponent<MingChuan.CampusCore.CampusZoneRegistry>();
        if (!GetComponent<CampusPassport>()) gameObject.AddComponent<CampusPassport>();
    }

    private void OnDisable()
    {
        wasLocked = false;
        SetHovered(null);
    }

    // 等移動腳本處理完 Esc、重新鎖定及視角旋轉，再以本幀鏡頭投射。
    private void LateUpdate()
    {
        bool locked = !PlayerContext.PanelOpen && Cursor.lockState == CursorLockMode.Locked &&
            !PurificationDirector.Playing && !DebugWeatherToggle.Visible;
        bool ready = locked && wasLocked;
        wasLocked = locked;
        if (!ready || !view || !view.isActiveAndEnabled ||
            !Physics.Raycast(view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)),
                out RaycastHit hit, maxDistance, hitMask, QueryTriggerInteraction.Ignore))
        {
            SetHovered(null);
            return;
        }

        var mouse = Mouse.current;
        SelectTarget(hit.collider.transform, hit.point,
            (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame));
    }

    private void SelectTarget(Transform node, Vector3 point, bool clicked)
    {
        for (; node; node = node.parent)
        {
            node.GetComponents(targets);
            if (targets.Count == 0) continue;

            // 最近的互動物件即使暫不可用，也會擋住外層物件。
            IClickable first = null;
            foreach (var target in targets)
            {
                if (!(target is Component component) || !component || !target.CanClick) continue;
                first = target;
                break;
            }
            SetHovered(first);
            if (clicked && first != null)
                foreach (var action in targets)
                    if (action is Component component && component && action.CanClick)
                        action.OnClick(point);
            return;
        }
        SetHovered(null);
    }

    private void SetHovered(IClickable target)
    {
        Hovered = target;
        if (crosshair) crosshair.color = target == null ? normalColor : hoverColor;
    }
}
