using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MingChuan.CampusCore
{
    public sealed class CampusMapUI : MonoBehaviour
    {
        CampusZoneRegistry registry;
        RectTransform root,panel,arrow,bar;
        Image fade,toast;
        TextMeshProUGUI progress,message,detail;
        readonly Image[] rows=new Image[17],pins=new Image[17];
        readonly Color ink=new Color32(34,26,61,255),paper=new Color32(255,246,220,255);
        readonly Color[] groups={new Color32(86,200,206,255),new Color32(251,179,92,255),
            new Color32(250,135,167,255),new Color32(225,206,119,255)};
        float until;
        bool travel,open;
        int filter=-1;
        readonly Image[] tabs=new Image[5];
        static Vector2 Map(Vector2 p)=>new(-260+(p.x+7)*11,(p.y-29)*8.2f);

        Image Box(Transform parent,Vector2 position,Vector2 size,Color color)
        {
            var image=new GameObject("Paper",typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent,false);
            image.rectTransform.anchoredPosition=position;
            image.rectTransform.sizeDelta=size;
            image.color=color;
            image.raycastTarget=false;
            return image;
        }

        TextMeshProUGUI Label(Transform parent,string value,int size,Color color)
        {
            var t=new GameObject("Label",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent,false);
            t.rectTransform.anchorMin=Vector2.zero;
            t.rectTransform.anchorMax=Vector2.one;
            t.rectTransform.sizeDelta=Vector2.zero;
            t.font=registry.Font;
            t.fontSize=size;
            t.color=color;
            t.text=value;
            t.alignment=TextAlignmentOptions.Center;
            t.raycastTarget=false;
            return t;
        }

        void Awake()
        {
            registry=GetComponent<CampusZoneRegistry>();
            root=new GameObject("Campus Atlas",typeof(RectTransform)).GetComponent<RectTransform>();
            var canvas=root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=900;
            var scaler=root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new(1280,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            panel=Box(root,Vector2.zero,new(1240,690),ink).rectTransform;
            Box(panel,new(-279,0),new(615,584),new Color32(61,64,89,255));
            var road=CampusArchitecture.Road;
            for(int i=1;i<road.Length;i++)
            {
                Vector2 a=Map(road[i-1]),b=Map(road[i]);
                var line=Box(panel,(a+b)/2,new((b-a).magnitude+4,9),new Color32(167,157,155,255));
                line.transform.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,b-a));
            }
            Label(Box(panel,new(-280,317),new(610,42),ink).transform,"銘傳大學   /   桃園校區                     北 ↑",24,paper);
            progress=Label(Box(panel,new(320,316),new(555,44),ink).transform,"",23,paper);
            var track=Box(panel,new(320,286),new(540,5),Color.gray);
            bar=Box(track.transform,new(-270,0),new(540,5),groups[0]).rectTransform;
            bar.pivot=new(0,.5f);
            string[] names={"全部","教學核心","運動休閒","宿舍生活","傳奇大門"};
            for(int i=0;i<5;i++)
            {
                tabs[i]=Box(panel,new(104+i*108,251),new(102,37),i==0?paper:groups[i-1]);
                Label(tabs[i].transform,names[i],18,ink);
            }
            foreach(var z in registry.zones)
            {
                int i=(int)z.id-1;
                rows[i]=Box(panel,new(183+273*(i/9),199-48*(i%9)),new(263,41),ink);
                Label(rows[i].transform,$"{i+1:00}   {z.name}",18,Color.white);
                Box(rows[i].transform,new(-126,0),new(5,31),groups[z.group]);
                var pos=Map(z.location);
                if (z.id==ZoneId.Stop) pos+=new Vector2(9,28);
                pins[i]=Box(panel,pos,new(35,30),ink);
                Label(pins[i].transform,$"{i+1:00}",17,Color.white);
            }
            arrow=Box(panel,Vector2.zero,new(18,18),new Color32(42,168,255,255)).rectTransform;
            Box(arrow,new(0,10),new(10,10),Color.cyan).transform.localRotation=Quaternion.Euler(0,0,45);
            detail=Label(Box(panel,new(320,-235),new(555,50),ink).transform,"",19,paper);
            Label(Box(panel,new(320,-302),new(565,68),ink).transform,
                "<color=#BD94FF>紫色 感染</color>     <color=#57E4AD>綠色 已淨化</color>     灰色 封鎖\n選取區域傳送至入口     M / Esc 返回",18,paper);
            Label(Box(panel,new(-280,-316),new(610,38),ink).transform,"藍色標記為目前位置與朝向",17,paper);
            panel.gameObject.SetActive(false);
            toast=Box(root,new(0,145),new(620,72),ink);
            message=Label(toast.transform,"",25,paper);
            toast.gameObject.SetActive(false);
            fade=Box(root,Vector2.zero,new(10000,10000),Color.clear);
        }

        public void Notify(string text,bool gate=false)
        {
            until=Time.unscaledTime+(gate?4:2);
            message.text=text;
            toast.rectTransform.sizeDelta=gate?new(10000,10000):new(620,72);
            toast.color=gate?new Color(.12f,.07f,.23f,.68f):ink;
        }

        void Show(bool visible)
        {
            open=PlayerContext.PanelOpen=visible;
            Cursor.lockState=visible?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=visible;
            panel.gameObject.SetActive(visible);
            if (!visible) return;
            filter=-1;
            int count=registry.GetPurifiedCount();
            progress.text=$"校園淨化   {count} / 17     ｜     "+(registry.Remaining>0 ? $"正門還需 {registry.Remaining} 區" : "正門已開放");
            bar.localScale=new(count/17f,1,1);
        }

        void Update()
        {
            toast.gameObject.SetActive(Time.unscaledTime<until && !PlayerContext.PanelOpen && PlayerContext.Zone==PalaceId.None);
            if (travel || !PlayerContext.Root || PlayerContext.Zone!=PalaceId.None || PurificationDirector.Playing ||
                DebugWeatherToggle.Visible || (!open && PlayerContext.PanelOpen)) return;
            var k=Keyboard.current;
            if (k!=null && (k.mKey.wasPressedThisFrame || open && k.escapeKey.wasPressedThisFrame))
            {
                if (open) StartCoroutine(Close());
                else Show(true);
                return;
            }
            if (!open) return;
            var p=PlayerContext.Root;
            arrow.anchoredPosition=Map(new(p.position.x,p.position.z));
            arrow.localRotation=Quaternion.Euler(0,0,-p.eulerAngles.y);
            var mouse=Mouse.current;
            bool Hit(Image target)=>mouse!=null && RectTransformUtility.RectangleContainsScreenPoint(target.rectTransform,mouse.position.ReadValue());
            bool click=mouse!=null && mouse.leftButton.wasPressedThisFrame;
            for(int i=0;i<tabs.Length;i++)
            {
                if (click && Hit(tabs[i])) filter=i-1;
                tabs[i].transform.localScale=Vector3.one*(filter==i-1?1.03f:.92f);
            }
            detail.text="選擇地圖編號或右側地名";
            foreach(var z in registry.zones)
            {
                int i=(int)z.id-1;
                bool active=filter<0 || z.group==filter;
                bool hover=active && (Hit(rows[i]) || Hit(pins[i]));
                Color color=z.state==ZoneState.Locked ? new Color32(98,103,121,255) :
                    z.state==ZoneState.Infected ? new Color32(133,66,210,255) : new Color32(22,133,100,255);
                pins[i].color=rows[i].color=hover?Color.Lerp(color,Color.white,.22f):active?color:color*.48f;
                if (!hover) continue;
                detail.text=z.state==ZoneState.Locked ? registry.Reason(z) : "傳送至 "+z.name+" 入口";
                if (click && z.state!=ZoneState.Locked) { StartCoroutine(Travel(z)); return; }
            }
        }

        IEnumerator Close()
        {
            travel=true;
            yield return null;
            Show(false);
            travel=false;
        }

        IEnumerator Travel(ZoneRuntimeData z)
        {
            travel=true;
            yield return Fade(true);
            panel.gameObject.SetActive(false);
            PlayerContext.Teleport(z.spawn,z.yaw);
            PlayerContext.Root.GetComponent<PlayerMotor>()?.ResetPitch();
            yield return Fade(false);
            Show(false);
            travel=false;
        }

        IEnumerator Fade(bool dark)
        {
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*4)
            {
                fade.color=new Color(0,0,0,dark?t:1-t);
                yield return null;
            }
            fade.color=dark?Color.black:Color.clear;
        }

        void OnDestroy() { if (root) Destroy(root.gameObject); }
    }
}
