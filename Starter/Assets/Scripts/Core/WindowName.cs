#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MingChuan.CampusCore
{
    /// 視窗與工作列上顯示中文名稱。Player Settings 的產品名決定存檔放在哪裡，不能改，所以開起來之後才換標題。
    sealed class WindowName : MonoBehaviour
    {
        internal const string Title = "紫霧宮殿";
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SetWindowTextW")] static extern bool SetWindowText(IntPtr window, string text);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Application.isBatchMode) return;
            var g = new GameObject("Window name") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(g);
            g.AddComponent<WindowName>();
        }

        /// 視窗不在最前面時拿不到，等它到前面再換。
        void Update()
        {
            var window = GetActiveWindow();
            if (window != IntPtr.Zero && SetWindowText(window, Title)) Destroy(gameObject);
        }
    }
}
#endif
