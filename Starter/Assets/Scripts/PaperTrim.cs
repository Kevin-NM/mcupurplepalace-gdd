using UnityEngine;

internal static class PaperTrim
{
    // 九宮格伸縮的圓角貼紙，保留紙白邊與印刷陰影。
    internal static Sprite Create()
    {
        var tex = new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++)
            for(int x=0;x<64;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
                tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-d)));
            }
        tex.Apply();
        return Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f,100,0,
            SpriteMeshType.FullRect,new Vector4(31,31,31,31));
    }
}
