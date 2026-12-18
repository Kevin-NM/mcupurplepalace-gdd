using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// 玩家的盤面編輯狀態。模擬只讀取，不會更動已擺放的道具。
public sealed class PacketBoard
{
    public readonly PacketLevel Level;
    private readonly PacketTool[,] tools;
    private readonly PacketDir[,] dirs;
    private int arrows, pads;

    public PacketBoard(PacketLevel level)
    {
        Level = level;
        tools = new PacketTool[level.Width, level.Height];
        dirs = new PacketDir[level.Width, level.Height];
        arrows = level.Arrows;
        pads = level.Pads;
    }

    public PacketTool ToolAt(Vector2Int p) => Level.Inside(p) ? tools[p.x, p.y] : PacketTool.None;
    public PacketDir DirAt(Vector2Int p) => dirs[p.x, p.y];
    public int Left(PacketTool tool) => tool == PacketTool.Arrow ? arrows : tool == PacketTool.Pad ? pads : 0;

    public bool Place(Vector2Int p, PacketTool tool)
    {
        if (Left(tool) <= 0 || !Level.Inside(p) || Level[p] != PacketCell.Empty || ToolAt(p) != PacketTool.None)
            return false;
        tools[p.x, p.y] = tool;
        dirs[p.x, p.y] = PacketDir.Right;
        Count(tool, -1);
        return true;
    }

    public bool Rotate(Vector2Int p)
    {
        if (ToolAt(p) != PacketTool.Arrow) return false;
        dirs[p.x, p.y] = (PacketDir)(((int)dirs[p.x, p.y] + 1) % 4);
        return true;
    }

    public bool Remove(Vector2Int p)
    {
        var tool = ToolAt(p);
        if (tool == PacketTool.None) return false;
        tools[p.x, p.y] = PacketTool.None;
        Count(tool, 1);
        return true;
    }

    private void Count(PacketTool tool, int change)
    {
        if (tool == PacketTool.Arrow) arrows += change;
        else pads += change;
    }
}

public enum PacketCrash { None, Edge, Wall, Noise, Gate, Bridge, WrongGoal, SameCell, Swap }

public sealed class PacketCar
{
    public int Id;
    public Vector2Int Cell, Next;
    public PacketDir Dir;
    public int Step = 1;
    public bool Arrived;
    public PacketCrash Crash;
    public string Name => Id == 1 ? "青車" : "白車";
}

/// 純離散規則。每拍先 Plan（Step A、B），演出後再 Commit（Step D）。
public sealed class PacketSim
{
    public readonly PacketCar[] Cars;
    public bool Open { get; private set; }
    public string CrashText { get; private set; } = "";
    public int BeatNumber { get; private set; }
    public bool Repeating { get; private set; }
    private readonly HashSet<string> starts = new HashSet<string>();
    private readonly PacketBoard board;

    public PacketSim(PacketBoard board)
    {
        this.board = board;
        var spawns = board.Level.Cars;
        Cars = new PacketCar[spawns.Count];
        for (int i = 0; i < Cars.Length; i++)
            Cars[i] = new PacketCar { Id = spawns[i].Id, Cell = spawns[i].Cell, Next = spawns[i].Cell, Dir = spawns[i].Dir };
    }

    /// 回傳 false 代表本拍有車失敗。
    public bool Plan()
    {
        BeatNumber++;
        if (!Repeating)
        {
            var key = new StringBuilder(Open ? "1" : "0");
            foreach (var car in Cars)
                key.Append('|').Append(car.Cell.x).Append(',').Append(car.Cell.y)
                    .Append(',').Append((int)car.Dir).Append(car.Arrived ? 'A' : 'M');
            Repeating = !starts.Add(key.ToString());
        }
        // Step A：轉向與步長
        foreach (var car in Cars)
        {
            if (car.Arrived) continue;
            var tool = board.ToolAt(car.Cell);
            if (tool == PacketTool.Arrow) car.Dir = board.DirAt(car.Cell);
            car.Step = tool == PacketTool.Pad ? 2 : 1;
            car.Next = car.Cell + PacketLevelData.Delta(car.Dir) * car.Step;
        }

        // Step B：全部車輛以拍初的開關狀態同步檢查
        foreach (var car in Cars)
            if (!car.Arrived) car.Crash = Check(car);
        for (int i = 0; i < Cars.Length; i++)
            for (int j = i + 1; j < Cars.Length; j++)
            {
                PacketCar a = Cars[i], b = Cars[j];
                if (a.Arrived || b.Arrived) continue;
                var hit = a.Next == b.Next ? PacketCrash.SameCell :
                    a.Next == b.Cell && b.Next == a.Cell ? PacketCrash.Swap : PacketCrash.None;
                if (hit == PacketCrash.None) continue;
                if (a.Crash == PacketCrash.None) a.Crash = hit;
                if (b.Crash == PacketCrash.None) b.Crash = hit;
            }

        foreach (var car in Cars)
        {
            if (car.Crash == PacketCrash.None) continue;
            CrashText = $"第 {BeatNumber} 拍，" + Explain(car);
            return false;
        }
        return true;
    }

    /// Step D：抵達後觸發開關與端口。回傳 true 代表全部抵達。
    public bool Commit()
    {
        bool all = true;
        foreach (var car in Cars)
        {
            if (car.Arrived) continue;
            car.Cell = car.Next;
            var cell = board.Level[car.Cell];
            if (cell == PacketCell.Switch) Open = true;
            car.Arrived = cell == Goal(car);
            all &= car.Arrived;
        }
        return all;
    }

    private static PacketCell Goal(PacketCar car) => car.Id == 1 ? PacketCell.Goal1 : PacketCell.Goal2;

    private PacketCrash Check(PacketCar car)
    {
        if (!board.Level.Inside(car.Next)) return PacketCrash.Edge;
        var cell = board.Level[car.Next];
        switch (cell)
        {
            case PacketCell.Wall: return PacketCrash.Wall;
            case PacketCell.Noise: return PacketCrash.Noise;
            case PacketCell.Gate: return Open ? PacketCrash.None : PacketCrash.Gate;
            case PacketCell.Bridge: return Open ? PacketCrash.None : PacketCrash.Bridge;
            case PacketCell.Goal1:
            case PacketCell.Goal2: return cell == Goal(car) ? PacketCrash.None : PacketCrash.WrongGoal;
            default: return PacketCrash.None;
        }
    }

    private string Explain(PacketCar car) => car.Crash switch
    {
        PacketCrash.Edge => car.Name + "衝出沙盤邊緣了",
        PacketCrash.Wall => car.Name + "撞上機櫃牆了",
        PacketCrash.Noise => car.Name + "撞進雜訊塊了，跳板可以越過它",
        PacketCrash.Gate => car.Name + "撞上防火牆了，要先有車壓下開關",
        PacketCrash.Bridge when Array.Exists(Cars, other => !other.Arrived &&
            other.Crash == PacketCrash.None && board.Level[other.Next] == PacketCell.Switch)
            => car.Name + "到達光橋。開關剛啟動，下一拍才能通行。",
        PacketCrash.Bridge => car.Name + "掉進缺口了，光橋還沒展開",
        PacketCrash.WrongGoal => "端口顏色不符，" + car.Name + "開錯端口了",
        PacketCrash.SameCell => "兩車相撞，同一拍搶進同一格",
        _ => "兩車迎面對撞了"
    };
}

public enum PacketRunState { Editing, Running, Crashed, Cleared }

/// 以固定節拍推進 PacketSim，並把每一拍演成移動、跳躍與撞擊。
public sealed class PacketSimEngine : MonoBehaviour
{
    public const float Beat = 0.42f;
    public const float CrashHold = 0.8f;

    public PacketBoardBuilder builder;
    public PacketRunState State { get; private set; }
    public PacketBoard Board { get; private set; }
    public PacketSim Sim { get; private set; }
    public int Failures { get; private set; }
    public string LastError { get; private set; } = "";
    public event Action Started, Cleared;
    public event Action<string> Crashed;

    private Coroutine running;

    public void Load(PacketBoard board)
    {
        Board = board;
        Failures = 0;
        LastError = "";
        builder.Build(board.Level);
        builder.SyncProps(board);
        ResetRun();
    }

    public void Run()
    {
        if (State != PacketRunState.Editing || Board == null || !isActiveAndEnabled) return;
        ResetRun();
        LastError = "";
        builder.ClearTrace();
        State = PacketRunState.Running;
        Started?.Invoke();
        running = StartCoroutine(Play());
    }

    /// 中止並歸位。已擺放的道具不受影響。
    public bool Stop()
    {
        if (State != PacketRunState.Running && State != PacketRunState.Crashed) return false;
        if (State == PacketRunState.Running) builder.ClearTrace();
        ResetRun();
        return true;
    }

    private void OnDisable()
    {
        if (Board != null) Stop();
    }

    private void ResetRun()
    {
        if (running != null) StopCoroutine(running);
        running = null;
        State = PacketRunState.Editing;
        Sim = new PacketSim(Board);
        builder.SetOpen(false);
        for (int i = 0; i < Sim.Cars.Length; i++)
        {
            var car = Sim.Cars[i];
            builder.PoseCar(i, builder.CellToLocal(car.Cell), PacketLevelData.Yaw(car.Dir));
        }
    }

    private IEnumerator Play()
    {
        var cars = Sim.Cars;
        var yaw = new float[cars.Length];
        for (int i = 0; i < cars.Length; i++) yaw[i] = PacketLevelData.Yaw(cars[i].Dir);
        float clock = 0f;
        while (true)
        {
            bool safe = Sim.Plan();
            // Step C：clock 保留超出的時間，長時間執行也不會偏離 0.42 秒節拍。
            for (; clock < Beat; clock += Time.deltaTime)
            {
                for (int i = 0; i < cars.Length; i++)
                    if (!cars[i].Arrived) Travel(i, cars[i], yaw[i], clock / Beat);
                yield return null;
            }
            clock -= Beat;
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i].Arrived) continue;
                Travel(i, cars[i], yaw[i], 1f);
                builder.Trace(cars[i]);
                yaw[i] = PacketLevelData.Yaw(cars[i].Dir);
            }

            if (!safe)
            {
                State = PacketRunState.Crashed;
                Failures++;
                LastError = Sim.CrashText;
                Crashed?.Invoke(LastError);
                yield return Wreck();
                ResetRun();
                yield break;
            }

            bool wasOpen = Sim.Open;
            bool done = Sim.Commit();
            if (Sim.Open && !wasOpen) builder.SetOpen(true);
            if (!done) continue;
            running = null;
            State = PacketRunState.Cleared;
            Cleared?.Invoke();
            yield break;
        }
    }

    // 撞上實體的車停在接觸點，其餘的車走滿整拍。
    private static float Reach(PacketCar car) => car.Crash switch
    {
        PacketCrash.Wall or PacketCrash.Noise or PacketCrash.Gate => 1f - 0.62f / car.Step,
        PacketCrash.SameCell => 1f - 0.34f / car.Step,
        PacketCrash.Swap => 0.5f - 0.2f / car.Step,
        _ => 1f
    };

    private void Travel(int index, PacketCar car, float fromYaw, float t)
    {
        float p = Mathf.Min(t, Reach(car));
        Vector3 local = Vector3.Lerp(builder.CellToLocal(car.Cell), builder.CellToLocal(car.Next), p);
        float pitch = 0f;
        if (car.Step == 2)
        {
            local.y += 4f * p * (1f - p) * builder.CellSize * 1.15f;
            pitch = Mathf.Lerp(-28f, 28f, p);
            if (p >= 1f) pitch = 0f;
        }
        float yaw = Mathf.LerpAngle(fromYaw, PacketLevelData.Yaw(car.Dir), Mathf.SmoothStep(0f, 1f, t * 4f));
        builder.PoseCar(index, local, yaw, pitch);
    }

    private IEnumerator Wreck()
    {
        var cars = Sim.Cars;
        var start = new Vector3[cars.Length];
        for (int i = 0; i < cars.Length; i++)
        {
            start[i] = builder.CarLocal(i);
            if (cars[i].Crash != PacketCrash.None) builder.Burst(start[i]);
        }
        for (float t = 0f; t < CrashHold; t += Time.deltaTime)
        {
            for (int i = 0; i < cars.Length; i++)
            {
                var car = cars[i];
                if (car.Crash == PacketCrash.None) continue;
                float yaw = PacketLevelData.Yaw(car.Dir);
                if (car.Crash == PacketCrash.Bridge || car.Crash == PacketCrash.Edge)
                {
                    float fall = Mathf.Clamp01(t / 0.45f);
                    builder.PoseCar(i, start[i] + Vector3.down * (fall * fall * builder.CellSize * 0.9f), yaw, 55f * fall, 0f, 1f - 0.6f * fall);
                    continue;
                }
                float fade = 1f - t / CrashHold;
                builder.PoseCar(i, start[i] + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 14f)) * fade * builder.CellSize * 0.16f),
                    yaw, 0f, Mathf.Sin(t * 38f) * 22f * fade);
            }
            yield return null;
        }
    }
}
