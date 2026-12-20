using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame
{
    static Color Tint(string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex, out var c);
        return c;
    }

    Transform Group(string title, Vector3 position)
    {
        var t = new GameObject(title).transform;
        t.SetParent(transform,false);
        t.localPosition = position;
        return t;
    }

    Transform Paper(Vector3 at, Vector3 size, string hex, Transform parent = null,
        PrimitiveType shape = PrimitiveType.Cube)
    {
        var item = GameObject.CreatePrimitive(shape);
        item.GetComponent<Collider>().enabled = false;
        item.transform.SetParent(parent ? parent : transform,false);
        item.transform.localPosition = at;
        item.transform.localScale = size;
        if (!paints.TryGetValue(hex,out var paint))
        {
            paint = new Material(Resources.Load<Material>("GardenPaper"));
            paint.SetColor("_BaseColor",Tint(hex));
            paint.SetFloat("_Smoothness",0);
            paints.Add(hex,paint);
        }
        item.GetComponent<Renderer>().sharedMaterial = paint;
        return item.transform;
    }

    void BuildHud()
    {
        var canvas = Group("Garden HUD",Vector3.zero).gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        var band = new GameObject("Ribbon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        band.transform.SetParent(canvas.transform,false);
        band.color = new Color32(22,52,62,236);
        band.rectTransform.anchorMin = band.rectTransform.anchorMax = new Vector2(.5f,1);
        band.rectTransform.sizeDelta = new Vector2(720,74);
        band.rectTransform.anchoredPosition = new Vector2(0,-50);
        for(int i=0;i<4;i++)
        {
            var ribbon=new GameObject("Season",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            ribbon.rectTransform.SetParent(band.transform,false);
            ribbon.rectTransform.sizeDelta=new Vector2(180,4);
            ribbon.rectTransform.anchoredPosition=new Vector2(-270+180*i,-37);
            ribbon.color=Tint(colors[i]);
        }
        hud = new GameObject("Guide",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        hud.transform.SetParent(band.transform,false);
        hud.rectTransform.sizeDelta = band.rectTransform.sizeDelta;
        if (!font) { font = TMP_FontAsset.CreateFontAsset("Microsoft JhengHei","Regular",60); ownsFont = true; }
        if (font) hud.font = font;
        hud.fontSize = 21;
        hud.alignment = TextAlignmentOptions.Center;
    }

    void BuildGarden()
    {
        Paper(new(0,-.5f,3),new(20,1,6),"A9C579");
        foreach(int side in new[]{-1,1})
        {
            Paper(new(8*side,-.5f,12),new(4,1,12),"A9C579");
            for(int n=0;n<6;n++)
            {
                float x = side*10.6f, z = 1+n*3;
                BlossomTree(x,z,n);
            }
        }
        canopy = paints["FEB3CD"];
        water = Paper(new(0,-.35f,12),new(12,.25f,12),"349DAC");
        ice = Paper(new(0,-.05f,12),new(12,.1f,12),"C4F7FF");
        Paper(new(7,1.5f,5),new(3,3,2),"827688");
        Paper(new(7,2.96f,5),new(3.15f,.15f,2.12f),"77AB60");
        for(int j=0;j<5;j++)
        {
            Rock(new(5.62f,0,4.18f+.43f*j),new(.53f,1.6f+.22f*j,.49f),"859AA1");
            Rock(new(5.51f,1.47f+.22f*j,4.18f+.43f*j),new(.5f,.24f,.48f),"679E55");
        }
        for(int j=0;j<11;j++)
        {
            float x=-5.1f+j*.94f;
            Rock(new(x,.02f,5.96f),new(.54f,.1f,.21f),"92A97A");
            if(j%3!=0) Rock(new(x,.16f,5.92f),new(.08f,.11f,.08f),"FFCE74");
        }
        for(int j=0;j<12;j++)
            Paper(new(.5f*j,-.035f,1+.12f*Mathf.Sin(j)),new(.59f,.05f,.67f),"EACCA4",null,PrimitiveType.Cylinder);
        stairs = Group("Vines",new(7,0,1));
        for(int i=0;i<10;i++)
        {
            float h = .3f*(i+1);
            Paper(new(0,h,.15f+i*.3f),new(2.14f,.055f,.33f),"FFDBAB",stairs);
            Paper(new(0,h/2,.15f+i*.3f),new(2,h,.3f),i%2==0?"EE789D":"FFBDD0",stairs);
        }
        Paper(new(0,-.3f,8),new(2.4f,1,2),"C4AC96");
        Paper(new(0,-.2f,11.5f),new(2.4f,1,2.4f),"747888");
        lift = Group("Lotus",new(0,.3f,11.5f));
        Paper(new(0,-.08f,0),new(2.4f,.08f,2.4f),"78DA74",lift,PrimitiveType.Cylinder);
        Paper(new(0,3.6f,15),new(4,.4f,3),"BB544E");
        Landscape();
        foreach(int s in new[]{-1,1})
        {
            Paper(new(s*1.7f,3,14),new(.25f,7,.25f),"A73546");
            Paper(new(8+s*1.3f,1.4f,12),new(.25f,3,.25f),"B53946");
        }
        Paper(new(8,3,12),new(3.7f,.35f,.7f),"524260");
        gate = Paper(new(8,1.4f,12),new(2.5f,2.8f,.3f),"773A86");
        Paper(new(-8,.04f,12),new(2,.08f,2),"FFCB4A");
        leaves = Group("Leaves",new(-8,0,12));
        for(int i=0;i<30;i++)
            Paper(new(Mathf.Sin(i)*.64f,i*.041f,Mathf.Cos(i)*.55f),new(.72f,.035f,.53f),
                i%2==0?"E47839":"FFAA35",leaves).localRotation = Quaternion.Euler(i,42*i,10);
        BlossomTree(-6,4,4);
        Paper(new(-5,.08f,4),new(2,.08f,2),"FFD480",null,PrimitiveType.Cylinder);
        for(int i=0;i<4;i++)
        {
            flowers[i] = Group("Bloom",targets[i]);
            for(int j=0;j<5;j++)
            {
                var q = Quaternion.Euler(0,0,72*j);
                Paper(q*Vector3.up*.32f,new(.35f,.55f,.18f),colors[i],flowers[i],PrimitiveType.Sphere).localRotation=q;
            }
            Paper(Vector3.zero,Vector3.one*.37f,"FFD480",flowers[i],PrimitiveType.Sphere);
        }
    }

}
}
