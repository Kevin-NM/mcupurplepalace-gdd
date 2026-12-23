using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.CampusCore
{
    /// 校園同學的對話泡泡。同時只有一個，永遠面向玩家，字會自己換行並留在框內。
    internal sealed class CampusTalk : MonoBehaviour
    {
        RectTransform card,tail;
        TextMeshProUGUI words;
        Transform who;
        float height,until,pop;
        Sprite plate;

        internal bool Busy => who && Time.time<until;
        internal Transform Speaker => Busy?who:null;

        void Build()
        {
            var t=Resources.Load<Texture2D>("LibCard");
            plate=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(27,27,27,27));
            card=new GameObject("Campus talk",typeof(RectTransform)).GetComponent<RectTransform>();
            card.SetParent(transform,false);
            card.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            Image Plate(Color c,float grow)
            {
                var i=new GameObject("Plate",typeof(RectTransform)).AddComponent<Image>();
                i.transform.SetParent(card,false); i.sprite=plate; i.type=Image.Type.Sliced; i.color=c; i.raycastTarget=false;
                i.rectTransform.anchorMin=Vector2.zero; i.rectTransform.anchorMax=Vector2.one; i.rectTransform.sizeDelta=Vector2.one*grow;
                return i;
            }
            Plate(new Color32(72,52,104,255),10); 
            tail=Plate(new Color32(255,248,226,255),0).rectTransform; tail.anchorMin=tail.anchorMax=new(.5f,0); tail.sizeDelta=new(30,30); tail.localRotation=Quaternion.Euler(0,0,45);
            Plate(new Color32(255,248,226,255),0);
            words=new GameObject("Words",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            words.transform.SetParent(card,false);
            words.rectTransform.anchorMin=Vector2.zero; words.rectTransform.anchorMax=Vector2.one; words.rectTransform.sizeDelta=new(-44,-26);
            words.color=new Color32(58,42,84,255); words.fontSize=33; words.fontStyle=FontStyles.Bold; words.alignment=TextAlignmentOptions.Center; words.raycastTarget=false;
        }

        internal void Say(Transform speaker,float up,string text,float seconds=3.2f)
        {
            if(!card) Build();
            var font=CampusZoneRegistry.Instance?CampusZoneRegistry.Instance.Font:null;
            if(!font) return;
            words.font=font;
            words.text=text;
            var size=words.GetPreferredValues(text,430,400);
            card.sizeDelta=new(Mathf.Min(430,size.x)+52,size.y+34);
            who=speaker; height=up; until=Time.time+seconds; pop=0;
            card.gameObject.SetActive(true);
            CampusStage.Instance?.sound.Play("chat");
        }

        internal void Hush() { until=0; if(card) card.gameObject.SetActive(false); }

        void LateUpdate()
        {
            if(!card || !card.gameObject.activeSelf) return;
            var cam=Camera.main;
            if(!who || !cam || Time.time>until+.15f || PlayerContext.PanelOpen || PurificationDirector.Playing) { card.gameObject.SetActive(false); return; }
            pop=Mathf.MoveTowards(pop,1,Time.deltaTime*6);
            float shut=Mathf.Clamp01((until+.15f-Time.time)*8);
            card.position=who.position+Vector3.up*height;
            card.rotation=Quaternion.LookRotation(card.position-cam.transform.position);
            float far=Vector3.Distance(card.position,cam.transform.position);
            card.localScale=Vector3.one*.0030f*Mathf.Clamp(far/3.4f,.75f,2)*Mathf.Min(shut,1+.25f*Mathf.Sin(pop*Mathf.PI)-(1-pop));
        }

        void OnDestroy() { if(plate) Destroy(plate); }
    }
}
