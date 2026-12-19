using UnityEngine;

// 裝飾跟隨大樓實際淨化狀態，支援重新感染與立即淨化。
public sealed class PaperBloom : MonoBehaviour
{
    public BuildingInfection building;
    public Transform flecks, left, right;

    Vector3 origin;
    float progress;

    void Awake()
    {
        origin = flecks.position;
        left.gameObject.SetActive(false);
        right.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        bool clean = building.IsPurified;
        if (flecks.gameObject.activeSelf == clean)
            flecks.gameObject.SetActive(!clean);

        if (!clean)
        {
            float phase = Time.time * 1.6f + (int)building.palace;
            flecks.position = origin + building.transform.rotation * new Vector3(.08f * Mathf.Cos(phase), .18f * Mathf.Sin(phase), 0);
            if (progress == 0) return;
            left.gameObject.SetActive(false);
            right.gameObject.SetActive(false);
            progress = 0;
            return;
        }

        if (progress >= 1) return;
        if (progress == 0)
        {
            left.gameObject.SetActive(true);
            right.gameObject.SetActive(true);
        }
        progress = Mathf.Min(1, progress + Time.deltaTime * 1.5f);
        float scale = Mathf.SmoothStep(0, 1, progress);
        left.localScale = right.localScale = Vector3.one * scale;
        var tilt = Quaternion.Euler(0, 0, (1 - scale) * 45);
        left.rotation = building.transform.rotation * tilt;
        right.rotation = building.transform.rotation * Quaternion.Inverse(tilt);
    }
}
