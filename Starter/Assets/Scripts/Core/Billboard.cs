// Billboard.cs — 紙片立牌與 World Space Canvas 共用。固定寫法：transform.forward = 相機 forward（禁止 LookAt）。
using UnityEngine;

public class Billboard : MonoBehaviour
{
    [Tooltip("勾選＝只水平轉向（紙片角色保持直立）；不勾＝完全面向鏡頭（資訊牌）")]
    public bool lockY = false;

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;

        if (!lockY)
        {
            transform.forward = cam.transform.forward;
            return;
        }

        Vector3 f = cam.transform.forward;
        f.y = 0f;
        if (f.sqrMagnitude > 0.0001f) transform.forward = f;
    }
}
