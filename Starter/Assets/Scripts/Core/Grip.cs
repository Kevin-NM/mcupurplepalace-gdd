#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MingChuan.CampusCore
{
    /// 別的程式會把滑鼠的鎖解開，Unity 卻仍以為鎖著：游標跑出視窗，要按暫停再回來才會好。
    /// 遊戲在最前面而且應該鎖著時，看 Windows 真正的狀態，連續 0.06 秒都沒鎖著就重新鎖上（剛上鎖時會慢一格，不算）。
    [DefaultExecutionOrder(30000)]
    sealed class Grip : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential)] struct Area { public int left, top, right, bottom; }
        [DllImport("user32.dll")] static extern bool GetClipCursor(out Area a);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Area a);
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();

        const int Slack = 8;
        internal static int Regained { get; private set; }
        float lost = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            Regained = 0;
            if (Application.isBatchMode) return;
            var g = new GameObject("Mouse grip") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(g);
            g.AddComponent<Grip>();
        }

        void LateUpdate()
        {
            var want = Cursor.lockState;
            var window = want == CursorLockMode.None || !Application.isFocused ? IntPtr.Zero : GetActiveWindow();
            if (window == IntPtr.Zero || !GetClipCursor(out var clip)) { lost = -1; return; }
            bool held;
            if (want == CursorLockMode.Locked) held = clip.right - clip.left <= Slack && clip.bottom - clip.top <= Slack;
            else held = !GetWindowRect(window, out var w) || clip.left >= w.left - Slack && clip.right <= w.right + Slack && clip.top >= w.top - Slack && clip.bottom <= w.bottom + Slack;
            if (held) { lost = -1; return; }
            if (lost < 0) lost = Time.unscaledTime;
            if (Time.unscaledTime - lost < .06f) return;
            lost = -1;
            bool seen = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.lockState = want;
            Cursor.visible = seen;
            if (++Regained <= 5 || Regained % 100 == 0) Debug.Log($"[Grip] mouse was let go by something else, held again ({Regained})");
        }
    }
}
#endif
