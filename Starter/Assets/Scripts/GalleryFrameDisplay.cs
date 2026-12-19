using UnityEngine;

public sealed class GalleryFrameDisplay : MonoBehaviour
{
    public Renderer photoSurface;
    public Light glow;
    public TextMesh plaque;
    internal GameObject placeholder;
    public bool HasPhoto => image;
    Texture2D image;
    MaterialPropertyBlock panel;

    public void Show(Texture2D photo) => Show(photo, "");

    public void Show(Texture2D photo, string caption)
    {
        if (!photo)
        {
            Clear();
            return;
        }
        if (image && image != photo) Destroy(image);
        image = photo;
        if (placeholder) placeholder.SetActive(false);
        panel ??= new MaterialPropertyBlock();
        panel.SetTexture("_BaseMap", image);
        panel.SetColor("_BaseColor", Color.white);
        photoSurface.SetPropertyBlock(panel);
        if (plaque) plaque.text = caption;
    }

    public void Illuminate()
    {
        if (glow) glow.enabled = true;
    }

    public void Clear()
    {
        if (image) Destroy(image);
        image = null;
        if (placeholder) placeholder.SetActive(true);
        panel?.Clear();
        if (photoSurface) photoSurface.SetPropertyBlock(null);
        if (plaque) plaque.text = "";
        if (glow) glow.enabled = false;
    }

    void OnDestroy()
    {
        if (image) Destroy(image);
    }
}
