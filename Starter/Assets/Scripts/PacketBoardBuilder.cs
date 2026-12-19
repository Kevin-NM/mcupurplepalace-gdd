using System.Collections.Generic;
using UnityEngine;

/// 以基本幾何拼出紙雕沙盤。材質只複製既有 URP Lit 資產並改色，不含碰撞與物理。
public sealed class PacketBoardBuilder : MonoBehaviour
{
    public Material paper;  // 紙纖維材質
    public Material glow;   // 已開啟 Emission 的材質
    [Range(40f, 85f)] public float cameraPitch = 65f;
    public float cameraDistance = 2.45f;

    public const float TableTop = 0.86f;
    private const float MotionTime = 0.26f;

    private static readonly Color Cyan = new Color(0.05f, 0.95f, 0.9f), White = new Color(0.97f, 0.97f, 1f),
        Ink = new Color(0.13f, 0.1f, 0.24f), Indigo = new Color(0.25f, 0.2f, 0.45f), Violet = new Color(0.45f, 0.34f, 0.72f),
        Lilac = new Color(0.72f, 0.68f, 0.86f), Cream = new Color(0.95f, 0.9f, 0.8f), Teal = new Color(0.13f, 0.42f, 0.5f),
        Amber = new Color(1f, 0.74f, 0.2f), Coral = new Color(1f, 0.36f, 0.4f), Magenta = new Color(1f, 0.2f, 0.75f);

    public float CellSize { get; private set; } = 0.3f;
    public Transform Anchor { get; private set; }

    private sealed class Prop { public Transform Root; public PacketTool Tool; public float Yaw, Age; }
    private struct Mover { public Transform Part; public Vector3 ShutPos, OpenPos, ShutScale, OpenScale; }
    private struct Scrap { public Transform Part; public Vector3 Velocity; }

    private readonly Dictionary<Vector2Int, Prop> props = new Dictionary<Vector2Int, Prop>();
    private readonly Dictionary<(Color, bool), Material> inks = new Dictionary<(Color, bool), Material>();
    private readonly List<Mover> movers = new List<Mover>();
    private readonly List<Scrap> scraps = new List<Scrap>();
    private readonly List<Transform> cars = new List<Transform>();
    private Mesh cube, disc;
    private Transform board, hover, trace;
    private readonly HashSet<(int, Vector2Int, Vector2Int)> paths = new();
    private readonly HashSet<(int, Vector2Int)> marks = new();
    private PacketLevel level;
    private float openness, scrapAge;
    private bool open;
    private readonly Transform[] runningLights = new Transform[2];

    private float Floor => CellSize * 0.2f;

    private void Awake()
    {
        cube = Primitive(PrimitiveType.Cube);
        disc = Primitive(PrimitiveType.Cylinder);
        BuildTable();
    }

    private void OnDestroy()
    {
        foreach (var ink in inks.Values) Destroy(ink);
    }

    private static Mesh Primitive(PrimitiveType type)
    {
        var sample = GameObject.CreatePrimitive(type);
        var mesh = sample.GetComponent<MeshFilter>().sharedMesh;
        sample.SetActive(false);
        Destroy(sample);
        return mesh;
    }

    private Material InkOf(Color color, bool lit)
    {
        if (inks.TryGetValue((color, lit), out var ink)) return ink;
        ink = new Material(lit ? glow : paper) { color = color };
        if (lit) ink.SetColor("_EmissionColor", color * 0.9f);
        else
        {
            // 圖集中的白紙格，讓各色紙片都保留紙纖維。
            ink.SetTextureScale("_BaseMap", new Vector2(0.1f, 0.2f));
            ink.SetTextureOffset("_BaseMap", new Vector2(0.7625f, 0.525f));
        }
        inks[(color, lit)] = ink;
        return ink;
    }

    private Transform Node(string name, Transform parent, Vector3 position, float yaw = 0f)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.localPosition = position;
        node.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return node;
    }

    private Transform Shape(Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Color color, bool lit = false, float yaw = 0f)
    {
        var part = Node(mesh == cube ? "Card" : "Disc", parent, position, yaw);
        // Unity 圓柱高 2，換算後 scale.y 一律代表實際高度。
        part.localScale = mesh == disc ? new Vector3(scale.x, scale.y * 0.5f, scale.z) : scale;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = InkOf(color, lit);
        return part;
    }

    private void BuildTable()
    {
        var table = Node("Table", transform, Vector3.zero);
        Shape(cube, table, new Vector3(0f, 0.05f, 0f), new Vector3(1.7f, 0.1f, 1.2f), Ink);
        Shape(cube, table, new Vector3(0f, 0.36f, 0f), new Vector3(1.5f, 0.54f, 1f), Indigo);
        for (int i = -2; i <= 2; i++)
            Shape(cube, table, new Vector3(i * 0.28f, 0.4f, -0.505f), new Vector3(0.2f, 0.3f, 0.02f), i % 2 == 0 ? Teal : Violet);
        Shape(cube, table, new Vector3(0f, 0.22f, -0.505f), new Vector3(1.3f, 0.02f, 0.03f), Cyan, true);
        Shape(cube, table, new Vector3(0f, 0.73f, 0f), new Vector3(2.4f, 0.2f, 1.9f), Violet);
        Shape(cube, table, new Vector3(0f, 0.835f, 0f), new Vector3(2.46f, 0.02f, 1.96f), Cream);
        Shape(cube, table, new Vector3(0f, 0.85f, 0f), new Vector3(2.34f, 0.02f, 1.84f), Ink);

        // Keep the running lights outside the largest playable sheet.
        for (int i = 0; i < runningLights.Length; i++)
        {
            float x = i == 0 ? -1.147f : 1.147f;
            Shape(cube, table, new Vector3(x,.864f,0), new Vector3(.014f,.008f,1.66f), Teal);
            for (int j = -3; j <= 3; j++)
                Shape(disc, table, new Vector3(x,.87f,j*.264f), new Vector3(.037f,.004f,.037f), Lilac);
            runningLights[i] = Shape(disc, table, new Vector3(x,.88f,0), new Vector3(.048f,.005f,.048f),
                i == 0 ? Cyan : Amber, true);
        }

        Anchor = Node("CameraAnchor", transform, Vector3.zero);
        Anchor.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        Anchor.localPosition = new Vector3(0f, TableTop, -0.06f) - Anchor.localRotation * Vector3.forward * cameraDistance;

        var lamp = Node("BoardLamp", transform, new Vector3(-0.7f, 2.7f, -0.5f)).gameObject.AddComponent<Light>();
        lamp.transform.localRotation = Quaternion.LookRotation(new Vector3(0.7f, TableTop - 2.7f, 0.5f));
        lamp.type = LightType.Spot;
        lamp.spotAngle = 88f;
        lamp.innerSpotAngle = 55f;
        lamp.range = 6f;
        lamp.intensity = 4f;
        lamp.color = new Color(1f, 0.96f, 0.9f);
        lamp.shadows = LightShadows.Soft;
        lamp.shadowStrength = 0.6f;
    }

    // ---------------------------------------------------------------- 盤面

    public void Build(PacketLevel next)
    {
        if (board) { board.gameObject.SetActive(false); Destroy(board.gameObject); }
        props.Clear(); movers.Clear(); scraps.Clear(); cars.Clear();
        ClearTrace();
        level = next;
        CellSize = Mathf.Min(0.4f, 2.05f / level.Width, 1.55f / level.Height);
        openness = 0f;
        open = false;
        board = Node("Board", transform, new Vector3(0f, TableTop, 0f));

        // 一層層縮小的底紙，做出等高線般的紙雕邊緣。
        float w = level.Width * CellSize, h = level.Height * CellSize;
        Color[] sheets = { Teal, Lilac, Cream };
        for (int i = 0; i < sheets.Length; i++)
            Shape(cube, board, new Vector3(0f, 0.008f + i * 0.012f - 0.02f, 0f),
                new Vector3(w + 0.2f - i * 0.05f, 0.012f, h + 0.2f - i * 0.05f), sheets[i]);

        for (int x = 0; x < level.Width; x++)
            for (int y = 0; y < level.Height; y++)
                BuildCell(new Vector2Int(x, y));
        foreach (var spawn in level.Cars) cars.Add(BuildCar(spawn.Id));

        hover = Node("Hover", board, Vector3.zero);
        float c = CellSize;
        for (int i = 0; i < 4; i++)
        {
            var side = Node("Side", hover, Vector3.zero, i * 90f);
            Shape(cube, side, new Vector3(0f, 0.012f, c * 0.46f), new Vector3(c * 0.96f, 0.016f, c * 0.06f), White, true);
        }
        hover.gameObject.SetActive(false);
    }

    public Vector3 CellToLocal(Vector2Int cell) => new Vector3(
        (cell.x - (level.Width - 1) * 0.5f) * CellSize, Floor, (cell.y - (level.Height - 1) * 0.5f) * CellSize);

    public Vector3 CellToWorld(Vector2Int cell) => board.TransformPoint(CellToLocal(cell));

    public bool TryPick(Ray ray, out Vector2Int cell)
    {
        cell = default;
        var plane = new Plane(board.up, board.TransformPoint(new Vector3(0f, Floor, 0f)));
        if (!plane.Raycast(ray, out float distance)) return false;
        Vector3 local = board.InverseTransformPoint(ray.GetPoint(distance));
        cell = new Vector2Int(Mathf.FloorToInt(local.x / CellSize + level.Width * 0.5f),
            Mathf.FloorToInt(local.z / CellSize + level.Height * 0.5f));
        return level.Inside(cell);
    }

    public void ShowHover(Vector2Int? cell)
    {
        if (!hover) return;
        hover.gameObject.SetActive(cell.HasValue);
        if (cell.HasValue) hover.localPosition = CellToLocal(cell.Value);
    }

    private static Color CarColor(int id) => id == 1 ? Cyan : White;

    public void ClearTrace()
    {
        if (trace) { trace.gameObject.SetActive(false); Destroy(trace.gameObject); }
        trace = null;
        paths.Clear();
        marks.Clear();
    }

    public void Trace(PacketCar car)
    {
        if (!trace) trace = Node("Trace", board, Vector3.zero);
        float c = CellSize;
        if (car.Crash != PacketCrash.None)
        {
            var p = car.Next;
            p.x = Mathf.Clamp(p.x, 0, level.Width - 1);
            p.y = Mathf.Clamp(p.y, 0, level.Height - 1);
            var frame = Node("Crash", trace, CellToLocal(p));
            bool edge = car.Crash == PacketCrash.Edge;
            for (int i = 0; i < (edge ? 1 : 4); i++)
            {
                var side = Node("Side", frame, Vector3.zero, edge ? PacketLevelData.Yaw(car.Dir) : i * 90f);
                Shape(cube, side, new Vector3(0, edge ? .09f : .35f, .49f) * c,
                    new Vector3(1f, .045f, edge ? .13f : .065f) * c, Coral, true);
            }
            return;
        }

        // 兩車分列格心兩側，重複路線只建一次。
        if (!paths.Add((car.Id, car.Cell, car.Next))) return;
        Vector3 offset = new Vector3(car.Id == 1 ? -.24f : .24f, .12f, -.23f) * c;
        var color = Color.Lerp(CarColor(car.Id), Lilac, .3f);
        Vector3 start = CellToLocal(car.Cell) + offset, end = CellToLocal(car.Next) + offset;
        int count = car.Step == 2 ? 12 : 1;
        Vector3 prev = start;
        for (int i = 1; i <= count; i++)
        {
            float t = (float)i / count;
            Vector3 next = Vector3.Lerp(start, end, t) + Vector3.up * (3f * t * (1 - t) * c);
            var line = Shape(cube, trace, (prev + next) / 2,
                new Vector3(c * .035f, c * .025f, (next - prev).magnitude), color);
            line.localRotation = Quaternion.LookRotation(next - prev);
            prev = next;
        }
        Mark(car.Cell, start);
        Mark(car.Next, end);

        void Mark(Vector2Int cell, Vector3 at)
        {
            if (!marks.Add((car.Id, cell))) return;
            var mark = Node($"Mark {car.Id} {cell.x},{cell.y}", trace, at);
            for (int i = 0; i < car.Id; i++)
            {
                Vector3 center = Vector3.right * ((i - (car.Id - 1) * .5f) * c * .145f);
                Shape(disc, mark, center, new Vector3(.14f, .02f, .14f) * c, Ink);
                Shape(disc, mark, center + Vector3.up * .021f * c, new Vector3(.1f, .01f, .1f) * c, color, true);
            }
        }
    }

    // 通道左右兩側可走時，閘門與橋沿 X 軸通行。
    private bool AlongX(Vector2Int p)
    {
        bool Free(Vector2Int q) => level.Inside(q) && level[q] != PacketCell.Wall;
        return Free(p + Vector2Int.left) && Free(p + Vector2Int.right);
    }

    private void BuildCell(Vector2Int p)
    {
        var type = level[p];
        float c = CellSize, gap = c * 0.94f, top = Floor;
        Vector3 at = CellToLocal(p);
        var cell = Node(type + " " + p.x + "," + p.y, board, new Vector3(at.x, 0f, at.z));
        bool even = (p.x + p.y) % 2 == 0;

        if (type == PacketCell.Bridge)
        {
            Shape(cube, cell, new Vector3(0f, 0.018f, 0f), new Vector3(gap, 0.006f, gap), new Color(0.03f, 0.02f, 0.08f));
            var deck = Node("Deck", cell, new Vector3(0f, top, 0f), AlongX(p) ? 90f : 0f);
            for (int i = -1; i <= 1; i += 2)
            {
                Shape(cube, deck, new Vector3(0f, -c * 0.03f, i * c * 0.46f), new Vector3(c * 0.9f, c * 0.06f, c * 0.06f), Teal);
                var plank = Shape(cube, deck, Vector3.zero, Vector3.one, Cyan, true);
                movers.Add(new Mover
                {
                    Part = plank,
                    ShutPos = new Vector3(0f, -c * 0.03f, i * c * 0.46f), OpenPos = new Vector3(0f, -c * 0.03f, i * c * 0.24f),
                    ShutScale = new Vector3(c * 0.66f, c * 0.04f, 0.001f), OpenScale = new Vector3(c * 0.66f, c * 0.04f, c * 0.46f)
                });
            }
            return;
        }

        Color tile = type switch
        {
            PacketCell.Wall => Indigo,
            PacketCell.Noise => Ink,
            PacketCell.Gate => Lilac,
            PacketCell.Start => Teal,
            PacketCell.Goal1 or PacketCell.Goal2 => Ink,
            _ => even ? Cream : new Color(0.86f, 0.82f, 0.9f)
        };
        Shape(cube, cell, new Vector3(0f, top * 0.5f, 0f), new Vector3(gap, top, gap), tile);

        switch (type)
        {
            case PacketCell.Wall:
                float tall = c * (even ? 0.36f : 0.28f);
                Shape(cube, cell, new Vector3(0f, top + tall * 0.5f, 0f), new Vector3(c * 0.84f, tall, c * 0.84f), Violet);
                Shape(cube, cell, new Vector3(0f, top + tall, 0f), new Vector3(c * 0.9f, c * 0.05f, c * 0.9f), Lilac);
                Shape(cube, cell, new Vector3(0f, top + tall + c * 0.04f, 0f), new Vector3(c * 0.68f, c * 0.05f, c * 0.68f), Indigo);
                for (int i = 0; i < 3; i++)
                    Shape(cube, cell, new Vector3(0f, top + tall * (0.25f + i * 0.25f), -c * 0.425f),
                        new Vector3(c * 0.6f, c * 0.04f, c * 0.02f), Cyan, true);
                break;

            case PacketCell.Noise:
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 61f * Mathf.Deg2Rad, r = i == 0 ? 0f : c * 0.27f, high = c * (0.2f + 0.07f * (i * 5 % 4));
                    var shard = Shape(cube, cell, new Vector3(Mathf.Cos(a) * r, top + high * 0.45f, Mathf.Sin(a) * r),
                        new Vector3(c * 0.2f, high, c * 0.08f), i % 2 == 0 ? Magenta : Violet, i % 2 == 0);
                    shard.localRotation = Quaternion.Euler(12f * (i % 3 - 1), i * 47f, 14f * (i % 2 * 2 - 1));
                }
                break;

            case PacketCell.Gate:
                var frame = Node("Frame", cell, new Vector3(0f, top, 0f), AlongX(p) ? 90f : 0f);
                for (int i = -1; i <= 1; i += 2)
                    Shape(cube, frame, new Vector3(i * c * 0.42f, c * 0.38f, 0f), new Vector3(c * 0.12f, c * 0.76f, c * 0.2f), Indigo);
                var wall = Node("Firewall", frame, Vector3.zero);
                Shape(cube, wall, new Vector3(0f, c * 0.32f, 0f), new Vector3(c * 0.72f, c * 0.64f, c * 0.07f), Coral, true);
                for (int i = 0; i < 3; i++)
                    Shape(cube, wall, new Vector3(0f, c * (0.14f + i * 0.18f), 0f), new Vector3(c * 0.74f, c * 0.04f, c * 0.1f), Cream);
                movers.Add(new Mover { Part = wall, ShutScale = Vector3.one, OpenScale = Vector3.one, OpenPos = Vector3.down * (c * 0.68f) });
                break;

            case PacketCell.Switch:
                Shape(disc, cell, new Vector3(0f, top + c * 0.02f, 0f), new Vector3(c * 0.72f, c * 0.05f, c * 0.72f), Indigo);
                var key = Shape(disc, cell, Vector3.zero, new Vector3(c * 0.5f, c * 0.12f, c * 0.5f), Amber, true);
                movers.Add(new Mover
                {
                    Part = key, ShutScale = key.localScale, OpenScale = key.localScale,
                    ShutPos = new Vector3(0f, top + c * 0.08f, 0f), OpenPos = new Vector3(0f, top + c * 0.01f, 0f)
                });
                break;

            case PacketCell.Start:
                var start = level.Cars.Find(s => s.Cell == p);
                var mark = Node("Heading", cell, new Vector3(0f, top, 0f), PacketLevelData.Yaw(start.Dir));
                Chevron(mark, c * 0.38f, c, CarColor(start.Id), true);
                break;

            case PacketCell.Goal1:
            case PacketCell.Goal2:
                int id = type == PacketCell.Goal1 ? 1 : 2;
                Shape(cube, cell, new Vector3(0f, top + c * 0.015f, 0f), new Vector3(c * 0.78f, c * 0.03f, c * 0.78f), CarColor(id), true);
                Shape(cube, cell, new Vector3(0f, top + c * 0.025f, 0f), new Vector3(c * 0.58f, c * 0.04f, c * 0.58f), Ink);
                // 端口立柱放在四角，任何方向進入都不會擋車。
                for (int i = 0; i < 4; i++)
                    Shape(cube, cell, new Vector3((i % 2 - 0.5f) * c * 0.8f, top + c * 0.2f, (i / 2 - 0.5f) * c * 0.8f),
                        new Vector3(c * 0.1f, c * 0.4f, c * 0.1f), CarColor(id), true);
                Pips(cell, id, top + c * 0.05f, c * 0.14f, CarColor(id));
                break;
        }
    }

    // 編號點：1 號一點、2 號兩點，不只靠顏色辨認。
    private void Pips(Transform parent, int id, float y, float size, Color color)
    {
        for (int i = 0; i < id; i++)
            Shape(cube, parent, new Vector3((i - (id - 1) * 0.5f) * size * 1.6f, y, 0f), new Vector3(size, size * 0.2f, size), color, true);
    }

    private void Chevron(Transform parent, float tip, float c, Color color, bool lit)
    {
        for (int i = -1; i <= 1; i += 2)
            Shape(cube, parent, new Vector3(i * c * 0.11f, c * 0.015f, tip - c * 0.11f),
                new Vector3(c * 0.34f, c * 0.03f, c * 0.1f), color, lit, i * 45f);
    }

    private Transform BuildCar(int id)
    {
        float c = CellSize;
        Color main = CarColor(id), trim = id == 1 ? Teal : Violet;
        var car = Node("Car" + id, board, Vector3.zero);
        Shape(cube, car, new Vector3(0f, c * 0.15f, 0f), new Vector3(c * 0.44f, c * 0.15f, c * 0.64f), main, id == 1);
        Shape(cube, car, new Vector3(0f, c * 0.28f, -c * 0.06f), new Vector3(c * 0.36f, c * 0.14f, c * 0.34f), trim);
        Shape(cube, car, new Vector3(0f, c * 0.36f, -c * 0.06f), new Vector3(c * 0.4f, c * 0.03f, c * 0.38f), main);
        Shape(cube, car, new Vector3(0f, c * 0.12f, c * 0.33f), new Vector3(c * 0.46f, c * 0.06f, c * 0.04f), trim);
        for (int i = -1; i <= 1; i += 2)
        {
            Shape(cube, car, new Vector3(i * c * 0.14f, c * 0.18f, c * 0.325f), new Vector3(c * 0.08f, c * 0.06f, c * 0.02f), Amber, true);
            for (int j = -1; j <= 1; j += 2)
                Shape(disc, car, new Vector3(i * c * 0.23f, c * 0.08f, j * c * 0.2f), new Vector3(c * 0.17f, c * 0.06f, c * 0.17f), Ink)
                    .localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        var roof = Node("Number", car, new Vector3(0f, 0f, -c * 0.06f));
        Pips(roof, id, c * 0.38f, c * 0.1f, Coral);
        return car;
    }

    // ---------------------------------------------------------------- 演出

    public void PoseCar(int index, Vector3 local, float yaw, float pitch = 0f, float roll = 0f, float size = 1f)
    {
        cars[index].localPosition = local;
        cars[index].localRotation = Quaternion.Euler(pitch, yaw, roll);
        cars[index].localScale = Vector3.one * size;
    }

    public Vector3 CarLocal(int index) => cars[index].localPosition;

    public void SetOpen(bool value) => open = value;

    public void SyncProps(PacketBoard state)
    {
        for (int x = 0; x < level.Width; x++)
            for (int y = 0; y < level.Height; y++)
            {
                var cell = new Vector2Int(x, y);
                var tool = state.ToolAt(cell);
                props.TryGetValue(cell, out var prop);
                if (prop != null && prop.Tool != tool)
                {
                    Destroy(prop.Root.gameObject);
                    props.Remove(cell);
                    prop = null;
                }
                if (tool == PacketTool.None) continue;
                float yaw = tool == PacketTool.Arrow ? PacketLevelData.Yaw(state.DirAt(cell)) : 0f;
                if (prop == null) props[cell] = prop = BuildProp(cell, tool, yaw);
                prop.Yaw = yaw;
            }
    }

    private Prop BuildProp(Vector2Int cell, PacketTool tool, float yaw)
    {
        float c = CellSize;
        var root = Node(tool.ToString(), board, CellToLocal(cell), yaw);
        root.localScale = Vector3.zero;
        if (tool == PacketTool.Arrow)
        {
            Shape(cube, root, new Vector3(0f, c * 0.015f, 0f), new Vector3(c * 0.8f, c * 0.03f, c * 0.8f), Indigo);
            Shape(cube, root, new Vector3(0f, c * 0.035f, 0f), new Vector3(c * 0.72f, c * 0.03f, c * 0.72f), Amber);
            var ink = Node("Arrow", root, new Vector3(0f, c * 0.045f, 0f));
            Shape(cube, ink, new Vector3(0f, c * 0.015f, -c * 0.05f), new Vector3(c * 0.11f, c * 0.03f, c * 0.46f), Ink);
            Chevron(ink, c * 0.3f, c, Ink, false);
        }
        else
        {
            Shape(disc, root, new Vector3(0f, c * 0.02f, 0f), new Vector3(c * 0.8f, c * 0.04f, c * 0.8f), Ink);
            Shape(disc, root, new Vector3(0f, c * 0.06f, 0f), new Vector3(c * 0.66f, c * 0.04f, c * 0.66f), Coral);
            Shape(disc, root, new Vector3(0f, c * 0.09f, 0f), new Vector3(c * 0.46f, c * 0.03f, c * 0.46f), White);
            Shape(disc, root, new Vector3(0f, c * 0.11f, 0f), new Vector3(c * 0.24f, c * 0.03f, c * 0.24f), Magenta, true);
        }
        return new Prop { Root = root, Tool = tool, Yaw = yaw };
    }

    /// 撞擊時彈出的紙屑，軌跡自行計算。
    public void Burst(Vector3 local)
    {
        float c = CellSize;
        Color[] tint = { Coral, Amber, Cream };
        scrapAge = 0f;
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            var part = Shape(cube, board, local + Vector3.up * c * 0.3f, new Vector3(c * 0.12f, c * 0.02f, c * 0.09f), tint[i % 3], i % 3 == 0, i * 50f);
            scraps.Add(new Scrap { Part = part, Velocity = new Vector3(Mathf.Cos(a), 1.6f + 0.5f * (i % 3), Mathf.Sin(a)) * (c * 2.2f) });
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < runningLights.Length; i++)
        {
            var point = runningLights[i].localPosition;
            point.z = .792f * Mathf.Sin(Time.time * 1.8f + i * Mathf.PI);
            runningLights[i].localPosition = point;
        }
        openness = Mathf.MoveTowards(openness, open ? 1f : 0f, dt / MotionTime);
        float s = Mathf.SmoothStep(0f, 1f, openness);
        foreach (var m in movers)
        {
            m.Part.localPosition = Vector3.Lerp(m.ShutPos, m.OpenPos, s);
            m.Part.localScale = Vector3.Lerp(m.ShutScale, m.OpenScale, s);
        }

        foreach (var prop in props.Values)
        {
            prop.Age += dt;
            float pop = Mathf.Clamp01(prop.Age / 0.18f);
            prop.Root.localScale = Vector3.one * (pop + 0.25f * Mathf.Sin(pop * Mathf.PI));
            prop.Root.localRotation = Quaternion.Slerp(prop.Root.localRotation, Quaternion.Euler(0f, prop.Yaw, 0f), 1f - Mathf.Exp(-18f * dt));
        }

        if (scraps.Count == 0) return;
        scrapAge += dt;
        for (int i = scraps.Count - 1; i >= 0; i--)
        {
            var scrap = scraps[i];
            if (scrapAge > 0.75f)
            {
                Destroy(scrap.Part.gameObject);
                scraps.RemoveAt(i);
                continue;
            }
            scrap.Part.localPosition += (scrap.Velocity + Vector3.down * (CellSize * 14f * scrapAge)) * dt;
            scrap.Part.Rotate(420f * dt, 260f * dt, 0f);
        }
    }
}
