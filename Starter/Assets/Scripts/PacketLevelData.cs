using System;
using System.Collections.Generic;
using UnityEngine;

public enum PacketCell { Empty, Wall, Noise, Gate, Bridge, Switch, Start, Goal1, Goal2 }
public enum PacketDir { Right, Down, Left, Up }
public enum PacketTool { None, Arrow, Pad }

public readonly struct PacketSpawn
{
    public readonly int Id;
    public readonly Vector2Int Cell;
    public readonly PacketDir Dir;
    public PacketSpawn(int id, Vector2Int cell, PacketDir dir) { Id = id; Cell = cell; Dir = dir; }
}

public sealed class PacketLevel
{
    public readonly string Title, Hint, Solution;
    public readonly int Width, Height, Arrows, Pads;
    public readonly List<PacketSpawn> Cars = new List<PacketSpawn>();
    private readonly PacketCell[,] cells;

    // rows 由上（最大 row）往下寫，與設計稿相同。座標 (col,row) 以左下為 (0,0)。
    public PacketLevel(string title, string hint, int arrows, int pads, string solution, params string[] rows)
    {
        Title = title; Hint = hint; Arrows = arrows; Pads = pads; Solution = solution;
        Height = rows.Length;
        Width = rows[0].Split(',').Length;
        cells = new PacketCell[Width, Height];
        for (int i = 0; i < Height; i++)
        {
            string[] tokens = rows[i].Split(',');
            if (tokens.Length != Width) throw new FormatException($"{title}：第 {i + 1} 列寬度不符");
            for (int x = 0; x < Width; x++)
                cells[x, Height - 1 - i] = Parse(tokens[x].Trim(), new Vector2Int(x, Height - 1 - i));
        }
        Cars.Sort((a, b) => a.Id.CompareTo(b.Id));
    }

    private PacketCell Parse(string token, Vector2Int cell)
    {
        switch (token)
        {
            case ".": return PacketCell.Empty;
            case "W": return PacketCell.Wall;
            case "N": return PacketCell.Noise;
            case "G": return PacketCell.Gate;
            case "B": return PacketCell.Bridge;
            case "SW": return PacketCell.Switch;
            case "E1": return PacketCell.Goal1;
            case "E2": return PacketCell.Goal2;
        }
        // S1(R)：車號與初始朝向
        if (token.Length != 5 || token[0] != 'S') throw new FormatException("無法辨識的格子：" + token);
        Cars.Add(new PacketSpawn(token[1] - '0', cell, PacketLevelData.ParseDir(token[3])));
        return PacketCell.Start;
    }

    public bool Inside(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;
    public PacketCell this[Vector2Int p] => cells[p.x, p.y];
}

/// 四關盤面與參考解。Solution 每項為「col,row 動作」，動作 R/D/L/U 為箭頭，J 為跳板。
public static class PacketLevelData
{
    public static readonly PacketLevel[] Levels =
    {
        new PacketLevel("第一個封包", "在青車撞牆前放一個箭頭，左鍵再點一下可以轉向",
            1, 0, "2,2D",
            "S1(R), ., ., W",
            "., W, ., .",
            "W, W, E1, W"),
        new PacketLevel("解鎖防火牆", "先繞去壓下開關，防火牆才會降下",
            4, 0, "1,2D 1,0R 2,0U 2,2R",
            "S1(R), ., ., G, E1",
            "W, SW, ., W, W",
            "W, ., ., W, W"),
        new PacketLevel("雙執行緒", "兩車同時出發。讓白車繞一段路，等青車展開光橋",
            8, 0, "1,3D 1,2R 3,2U 3,3R 1,1D 1,0R 2,0U 2,1R",
            "S1(R), ., W, ., ., E1",
            "W, ., SW, ., W, W",
            "S2(R), ., ., B, ., E2",
            "W, ., ., W, W, W"),
        new PacketLevel("共享跳板", "只有一塊跳板，兩車都得用它越過雜訊",
            4, 1, "1,2J 1,0R 3,2D 3,1R 4,1U",
            "W, S1(D), W, W, E2, W",
            "W, ., W, W, B, W",
            "S2(R), ., N, ., ., W",
            "W, N, W, ., ., W",
            "W, ., ., SW, E1, W")
    };

    public static PacketDir ParseDir(char c)
    {
        int i = "RDLU".IndexOf(c);
        if (i < 0) throw new FormatException("無法辨識的方向：" + c);
        return (PacketDir)i;
    }

    public static Vector2Int Delta(PacketDir dir) => dir switch
    {
        PacketDir.Right => Vector2Int.right,
        PacketDir.Down => Vector2Int.down,
        PacketDir.Left => Vector2Int.left,
        _ => Vector2Int.up
    };

    /// 以模型正面 +Z 為基準的水平角。
    public static float Yaw(PacketDir dir) => 90f * ((int)dir + 1);

#if UNITY_EDITOR
    [UnityEditor.MenuItem("銘傳紫霧宮殿/驗算封包關卡")]
    public static void VerifySolutions()
    {
        int failed = 0;
        for (int i = 0; i < Levels.Length; i++)
        {
            string error = Verify(Levels[i], out int beats);
            if (error == null) Debug.Log($"[封包驗算] Stage {i}「{Levels[i].Title}」通過，{beats} 拍");
            else { failed++; Debug.LogError($"[封包驗算] Stage {i}「{Levels[i].Title}」失敗：{error}"); }
        }
        if (failed > 0) throw new InvalidOperationException($"[封包驗算] {failed} 關未通過");
        Debug.Log($"[封包驗算] {Levels.Length} 關全部通過");
    }

    // 經由玩家相同的放置、轉向與模擬程式走完參考解。
    private static string Verify(PacketLevel level, out int beats)
    {
        beats = 0;
        var board = new PacketBoard(level);
        foreach (string item in level.Solution.Split(' '))
        {
            string[] xy = item.Substring(0, item.Length - 1).Split(',');
            var cell = new Vector2Int(int.Parse(xy[0]), int.Parse(xy[1]));
            char action = item[item.Length - 1];
            if (!board.Place(cell, action == 'J' ? PacketTool.Pad : PacketTool.Arrow)) return $"無法在 {cell} 放置道具";
            if (action == 'J') continue;
            while (board.DirAt(cell) != ParseDir(action)) board.Rotate(cell);
        }
        var sim = new PacketSim(board);
        for (beats = 1; beats <= 100; beats++)
        {
            if (!sim.Plan()) return $"第 {beats} 拍 {sim.CrashText}";
            if (sim.Commit()) return null;
        }
        return "100 拍內未抵達";
    }
#endif
}
