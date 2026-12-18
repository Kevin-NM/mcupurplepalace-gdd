using UnityEngine;

public enum GuardState { Patrol, Investigate, Alert }

public class SimpleGuard : MonoBehaviour
{
    public PalaceId palace;
    public Transform[] waypoints;
    public bool pingPong;
    [Min(0)] public float patrolSpeed = 2f;
    [Min(0)] public float turnSpeed = 240f;
    [Min(0)] public float waitAtPoint = 0.5f;
    [Min(0)] public float viewDistance = 8f;
    [Range(0, 360)] public float viewAngle = 90f;
    public float eyeHeight = 1.6f;
    [Min(0)] public float hearingRadius = 7f;
    [Min(0)] public float investigateTime = 2f;
    [Min(0.01f)] public float timeToSpot = 0.6f;
    [Min(0)] public float catchRadius = 1f;
    public LayerMask obstacleMask;
    public SpriteRenderer body;
    public Sprite frontSprite, backSprite;
    public GameObject suspiciousIcon, alertIcon;
    public GuardState State { get; private set; }
    public float Awareness { get; private set; }

    private int next, direction = 1;
    private float wait, investigateLeft;
    private Vector3 soundPosition;
    private bool heardRunning;

    private void OnEnable() => GameEvents.PlayerCaught += OnCaught;

    private void OnDisable()
    {
        GameEvents.PlayerCaught -= OnCaught;
        ResetAlert();
    }

    private void OnCaught(PalaceId id)
    {
        if (id == palace) ResetAlert();
    }

    private void ResetAlert()
    {
        State = GuardState.Patrol;
        Awareness = investigateLeft = 0f;
        heardRunning = false;
        RefreshIcons();
    }

    private void Update()
    {
        if (!PlayerContext.Root || palace == PalaceId.None || PlayerContext.Zone != palace)
        {
            ResetAlert();
            return;
        }

        Vector3 player = PlayerContext.Root.position;
        Vector3 offset = player - transform.position;
        offset.y = 0;
        if (offset.magnitude <= catchRadius)
        {
            GameEvents.RaisePlayerCaught(palace);
            return;
        }

        var rules = WeatherRules.Current;
        float step = Time.deltaTime / Mathf.Max(0.01f, timeToSpot);
        bool visible = CanSee(rules);
        bool audible = !visible && PlayerContext.IsRunning &&
            offset.magnitude <= hearingRadius * rules.noiseMul;
        Awareness = Mathf.Clamp01(Awareness + (visible ? step : -step * 0.5f));
        if (Awareness >= 1f)
        {
            GameEvents.RaisePlayerCaught(palace);
            return;
        }

        if (visible)
        {
            State = GuardState.Alert;
            investigateLeft = 0f;
            TurnTo(player);
        }
        else
        {
            // Snapshot one sound per continuous run, without tracking through walls.
            if (audible && !heardRunning && investigateLeft <= 0f)
            {
                soundPosition = player;
                investigateLeft = investigateTime;
            }
            if (investigateLeft > 0f)
            {
                State = GuardState.Investigate;
                TurnTo(soundPosition);
                investigateLeft -= Time.deltaTime;
            }
            else if (Awareness > 0f) State = GuardState.Alert;
            else
            {
                State = GuardState.Patrol;
                Patrol(rules.guardSpeedMul);
            }
        }
        heardRunning = audible;
        RefreshIcons();
    }

    private bool CanSee(PalaceRules rules)
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 head = PlayerContext.HeadPosition;
        Vector3 delta = head - eye;
        float range = viewDistance * rules.guardViewMul * PlayerContext.Visibility;
        if (delta.magnitude > range) return false;
        delta.y = 0;
        return Vector3.Angle(transform.forward, delta) <= viewAngle * 0.5f &&
            !Physics.Linecast(eye, head, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private bool TurnTo(Vector3 point)
    {
        Vector3 delta = point - transform.position;
        delta.y = 0;
        if (delta.sqrMagnitude < 0.000001f) return true;
        Quaternion target = Quaternion.LookRotation(delta);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        return transform.rotation == target;
    }

    private void Patrol(float speedMultiplier)
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (wait > 0f)
        {
            wait -= Time.deltaTime;
            return;
        }

        int last = waypoints.Length - 1;
        if (next > last) next = 0;
        if (waypoints[next])
        {
            Vector3 goal = waypoints[next].position;
            goal.y = transform.position.y;
            if (!TurnTo(goal)) return;
            Vector3 before = transform.position;
            transform.position = Vector3.MoveTowards(transform.position, goal,
                patrolSpeed * speedMultiplier * Time.deltaTime);
            stride += Vector3.Distance(before, transform.position) * 6f;
            lift = 0.045f * Mathf.Abs(Mathf.Sin(stride));
            if (transform.position != goal) return;
            wait = waitAtPoint;
        }
        if (!pingPong || last == 0) next = (next + 1) % waypoints.Length;
        else
        {
            if (next == last) direction = -1;
            if (next == 0) direction = 1;
            next += direction;
        }
    }

    private void RefreshIcons()
    {
        bool alert = State == GuardState.Alert && Awareness >= 0.5f;
        if (alertIcon) alertIcon.SetActive(alert);
        if (suspiciousIcon) suspiciousIcon.SetActive(State != GuardState.Patrol && !alert);
    }

    private Vector3 bodyOrigin;
    private float stride;
    private float lift;

    private void Awake()
    {
        if (palace == PalaceId.Info)
        {
            gameObject.SetActive(false);
            return;
        }
        if (body) bodyOrigin = body.transform.localPosition;
    }

    private void LateUpdate()
    {
        if (!body || PlayerContext.Zone != palace) return;
        var cam = Camera.main;
        if (!cam) return;
        Vector3 toCamera = cam.transform.position - transform.position;
        toCamera.y = 0;
        body.transform.localPosition = bodyOrigin + Vector3.up * lift;
        lift = Mathf.MoveTowards(lift, 0f, Time.deltaTime * 0.4f);
        body.sprite = Vector3.Dot(transform.forward, toCamera) >= 0 ? frontSprite : backSprite;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Gizmos.color = Color.yellow;
        foreach (int side in new[] { -1, 1 })
            Gizmos.DrawRay(eye, Quaternion.AngleAxis(side * viewAngle / 2, Vector3.up) *
                transform.forward * viewDistance);
        Gizmos.color = Color.cyan;
        Vector3 previous = transform.position + Vector3.forward * hearingRadius;
        for (int i = 1; i <= 48; i++)
        {
            Vector3 point = transform.position + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.forward * hearingRadius;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
        if (waypoints == null) return;
        Gizmos.color = Color.green;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (pingPong && i == waypoints.Length - 1) break;
            Transform a = waypoints[i], b = waypoints[(i + 1) % waypoints.Length];
            if (a && b) Gizmos.DrawLine(a.position, b.position);
        }
    }
}
