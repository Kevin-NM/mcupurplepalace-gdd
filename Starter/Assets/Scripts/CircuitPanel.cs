using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class CircuitBoard
{
    // Clockwise ports: up 1, right 2, down 4, left 8. Endpoints are fixed.
    private static readonly int[][] Layouts =
    {
        new[] { 6, 6, 0, 9 },
        new[] { 6, 5, 12, 0, 0, 10, 0, 0, 9 },
        new[] { 6, 5, 7, 9, 0, 0, 9, 6, 0, 0, 0, 10, 0, 0, 0, 9 }
    };

    internal int Stage { get; private set; }
    internal int Size => Stage + 2;
    internal int Moves { get; private set; }
    internal int[] Cells { get; private set; }
    internal readonly bool[] Lit = new bool[16];
    private readonly Queue<int> pending = new Queue<int>();

    internal CircuitBoard() => Reset();

    internal void Reset()
    {
        Moves = 0;
        Cells = (int[])Layouts[Stage].Clone();
        Trace();
    }

    internal bool Rotate(int index)
    {
        if (index <= 0 || index >= Cells.Length - 1 || Cells[index] == 0) return false;
        int ports = Cells[index];
        Cells[index] = ((ports << 1) & 15) | (ports >> 3);
        Moves++;
        Trace();
        if (!Lit[Cells.Length - 1]) return false;
        if (Stage == Layouts.Length - 1) return true;
        Stage++;
        Reset();
        return false;
    }

    private void Trace()
    {
        System.Array.Clear(Lit, 0, Lit.Length);
        Lit[0] = true;
        pending.Enqueue(0);
        while (pending.Count > 0)
        {
            int i = pending.Dequeue();
            void Visit(int j, int from, int to)
            {
                if (!Lit[j] && (Cells[i] & from) != 0 && (Cells[j] & to) != 0)
                {
                    Lit[j] = true;
                    pending.Enqueue(j);
                }
            }
            if (i >= Size) Visit(i - Size, 1, 4);
            if (i % Size < Size - 1) Visit(i + 1, 2, 8);
            if (i + Size < Cells.Length) Visit(i + Size, 4, 1);
            if (i % Size > 0) Visit(i - 1, 8, 2);
        }
    }
}

internal sealed class CircuitPanel
{
    private readonly CircuitBoard board = new CircuitBoard();
    private int openedFrame;
    internal bool IsOpen { get; private set; }
    private float Step => Mathf.Min(Screen.width * .85f, Screen.height * .62f) / board.Size;

    internal void Open()
    {
        if (PlayerContext.PanelOpen) return;
        openedFrame = Time.frameCount;
        IsOpen = PlayerContext.PanelOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    internal void Close()
    {
        if (!IsOpen) return;
        IsOpen = PlayerContext.PanelOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private Rect Tile(int i)
    {
        float s = Step;
        return new Rect(Screen.width * .5f + (i % board.Size - board.Size * .5f) * s,
            Screen.height * .5f + (i / board.Size - board.Size * .5f) * s, s, s);
    }

    internal bool Tick()
    {
        if (openedFrame == Time.frameCount) return false;
        var keys = Keyboard.current;
        if (keys?.escapeKey.wasPressedThisFrame == true) Close();
        else if (keys?.rKey.wasPressedThisFrame == true) board.Reset();
        else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            Vector2 p = Mouse.current.position.ReadValue();
            p.y = Screen.height - p.y;
            for (int i = 0; i < board.Cells.Length; i++)
            {
                if (!Tile(i).Contains(p)) continue;
                if (!board.Rotate(i)) return false;
                Close();
                return true;
            }
        }
        return false;
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    internal void Draw()
    {
        if (!IsOpen || Event.current.type != EventType.Repaint) return;
        Color saved = GUI.color;
        GUI.depth = -100;
        int w = Screen.width, h = Screen.height;
        Fill(new Rect(0, 0, w, h), new Color(.025f, .045f, .1f, .97f));
        for (int i = 0; i < board.Cells.Length; i++)
        {
            Rect r = Tile(i);
            int ports = board.Cells[i];
            float t = Step * .15f;
            bool terminal = i == 0 || i == board.Cells.Length - 1;
            Fill(new Rect(r.x+2, r.y+2, Step-4, Step-4),
                terminal ? new Color(.27f,.19f,.4f) : new Color(.09f,.15f,.23f));
            if (ports == 0) continue;
            Color ink = board.Lit[i] ? new Color(.1f,1f,.91f) : new Color(.57f,.67f,.8f);
            float x = r.center.x - t/2, y = r.center.y - t/2;
            if ((ports & 1) != 0) Fill(new Rect(x,r.y,t,Step/2), ink);
            if ((ports & 2) != 0) Fill(new Rect(r.center.x,y,Step/2,t), ink);
            if ((ports & 4) != 0) Fill(new Rect(x,r.center.y,t,Step/2), ink);
            if ((ports & 8) != 0) Fill(new Rect(r.x,y,Step/2,t), ink);
            Fill(new Rect(x,y,t,t), ink);
            if (terminal) Fill(new Rect(x-t/2,y-t/2,t*2,t*2), ink);
        }
        GUI.color = Color.white;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(10, Mathf.Min(h/30, w/26)) };
        GUI.Label(new Rect(0,0,w,h*.17f), $"迴路主機   {board.Stage+1} / 3     ·     {board.Moves} 步", style);
        GUI.Label(new Rect(0,h*.82f,w,h*.17f),
            "左鍵旋轉，讓左上電源接通右下角\nR 重置本題     Esc 收起", style);
        GUI.color = saved;
    }
}
