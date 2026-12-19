using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(WeatherRuleHub))]
public sealed class DebugWeatherToggle : MonoBehaviour
{
    WeatherRuleHub hub;
    Font font;
    bool visible;
    CursorLockMode previous;
    bool cursorVisible;
    public static bool Visible { get; private set; }

    void OnDisable() => Close();

    void Close()
    {
        if (!visible) return;
        Visible = visible = false;
        Cursor.lockState = previous;
        Cursor.visible = cursorVisible;
    }
    void Awake() => hub = GetComponent<WeatherRuleHub>();

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        if (keys.f1Key.wasPressedThisFrame)
        {
            if (visible) { Close(); return; }
            if (PlayerContext.PanelOpen || PurificationDirector.Playing) return;
            previous = Cursor.lockState;
            cursorVisible = Cursor.visible;
            Visible = visible = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (!visible) return;
        if (keys.f5Key.wasPressedThisFrame) hub.ReloadNow();
        if (keys.f6Key.wasPressedThisFrame) hub.CyclePreview();
    }

    void OnGUI()
    {
        if (!visible) return;
        if (!font) font = Font.CreateDynamicFontFromOSFont("Microsoft JhengHei", 16);
        var previousFont = GUI.skin.font;
        if (font) GUI.skin.font = font;
        var panel = new Rect(Screen.width-350, 12, 338, 164);
        var tint = GUI.color;
        GUI.color = new Color(.08f, .05f, .15f, .96f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = tint;
        GUILayout.BeginArea(panel, GUI.skin.box);
        GUILayout.Label(hub.SourceStatus + "\n" + WeatherRules.Current.summary);
        GUILayout.Label("F1 收起");
        if (GUILayout.Button("F5 重新讀取")) hub.ReloadNow();
        if (GUILayout.Button("F6 切換天氣預覽")) hub.CyclePreview();
        GUILayout.EndArea();
        GUI.skin.font = previousFont;
    }

    void OnDestroy()
    {
        if (font) Destroy(font);
    }
}
