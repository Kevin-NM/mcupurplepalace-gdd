using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CampusBubbleInteractable : MonoBehaviour, IClickable
{
    [TextArea] public string message = "今天也辛苦了！";
    public float height = 1.5f;
    public TMP_FontAsset font;
    RectTransform bubble;
    TMP_Text caption;
    public bool CanClick => isActiveAndEnabled && PlayerContext.Zone == PalaceId.None;

    public void OnClick(Vector3 point)
    {
        if (!CanClick) return;
        if (!bubble)
        {
            bubble = new GameObject("Campus Bubble", typeof(RectTransform)).GetComponent<RectTransform>();
            bubble.sizeDelta = new Vector2(560, 104);
            bubble.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            bubble.gameObject.AddComponent<Billboard>();
            bubble.gameObject.AddComponent<Image>().color = new Color(.14f,.09f,.24f,.96f);
            caption = new GameObject("Caption", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            caption.rectTransform.SetParent(bubble, false);
            caption.rectTransform.sizeDelta = new Vector2(520, 94);
            if (!font)
            {
                var board = FindFirstObjectByType<CampusWeatherBoard>();
                if (board && board.label) font = board.label.font;
            }
            if (font) caption.font = font;
            caption.richText = false;
            caption.alignment = TextAlignmentOptions.Center;
            caption.enableAutoSizing = true;
            caption.fontSizeMax = 38;
        }
        StopAllCoroutines();
        caption.text = message;
        bubble.gameObject.SetActive(true);
        bubble.position = transform.position + Vector3.up * height;
        bubble.localScale = Vector3.one * .003f;
        JuiceFeedbackHelper.PunchScale(bubble, .36f);
        StartCoroutine(Hide());
    }

    IEnumerator Hide()
    {
        yield return new WaitForSeconds(3);
        for (float t = 0; t < .18f; t += Time.deltaTime)
        {
            bubble.localScale = Vector3.one * Mathf.SmoothStep(.003f, 0, t/.18f);
            yield return null;
        }
        bubble.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (bubble && bubble.gameObject.activeSelf)
            bubble.position = transform.position + Vector3.up * height;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (bubble) Destroy(bubble.gameObject);
    }
}
