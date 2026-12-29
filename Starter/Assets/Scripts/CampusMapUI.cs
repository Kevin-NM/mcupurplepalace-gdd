using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MingChuan.CampusCore
{
    /// M 鍵校園地圖。紙本地圖是用真正的校園模型畫的（campus_atlas.py），位置換算也用同一組數字。
    public sealed class CampusMapUI : MonoBehaviour
    {
        [Serializable] struct Cut { public int id; public float u,v,w,h,x,y; }
        [Serializable] sealed class Atlas { public float x0=0,x1=1,v0=0,v1=1,sin=1,cos=1,w=1,h=1; public Cut[] cuts=null; }
        static readonly string[] Short={"S 資訊","M 設計","U 二餐","足球場","R 體育館","Q 圖書館","P 觀光語文","AA 科技","CC 資網","BB 社科","EE 綜合教學","N 一宿","T/O 宿舍","明園","候車亭","側門","正門"};
        // 標籤離建築底邊的微調，讓 17 張互不相碰
        static readonly Vector2[] Nudge={new(6,-4),new(0,-4),new(6,8),new(0,34),new(0,-2),new(0,-2),new(0,-2),new(0,-2),new(-8,-2),new(0,-2),new(6,-2),new(0,2),new(-6,-2),new(0,0),new(-34,0),new(34,8),new(0,-4)};
        readonly Color ink=new Color32(66,46,86,255),cream=new Color32(255,248,228,255),paper=new Color32(248,236,206,255),plum=new Color32(92,54,140,255),mint=new Color32(34,138,92,255);

        CampusZoneRegistry registry;
        Atlas atlas;
        RectTransform root,panel,sheet,you,halo,detail;
        Image fade,toast,bigStamp,stampPlate;
        RawImage portrait;
        TextMeshProUGUI progress,message,big,title,state,stampText;
        readonly RectTransform[] tags=new RectTransform[17],rows=new RectTransform[17];
        readonly RawImage[] bright=new RawImage[17];
        readonly Image[] badges=new Image[17],marks=new Image[17],plates=new Image[17],lines=new Image[17],pips=new Image[17];
        readonly Dictionary<string,Sprite> sprites=new();
        readonly List<TextMeshProUGUI> words=new();
        readonly TextMeshProUGUI[] names=new TextMeshProUGUI[17],labels=new TextMeshProUGUI[17];
        RectTransform flag,chip;
        TextMeshProUGUI goText; Image goPlate;
        static readonly Color32 dull=new(206,200,210,255),faint=new(122,114,134,255);
        float until,pop,lasts;
        bool travel,open,loud,slip;
        int pick;
        RectTransform quit;
        Vector2 lastMouse;
        const float High=694;
        float Scale=>High/atlas.h;

        // ---------------------------------------------------------------- 積木
        Sprite Icon(string name)
        {
            if(sprites.TryGetValue(name,out var s)) return s;
            var t=Resources.Load<Texture2D>(name);
            return sprites[name]=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,name=="LibCard"?new Vector4(27,27,27,27):Vector4.zero);
        }
        Image Box(Transform parent,Vector2 at,Vector2 size,Color color,string icon="LibCard")
        {
            var i=new GameObject(icon,typeof(RectTransform)).AddComponent<Image>();
            i.transform.SetParent(parent,false);
            i.rectTransform.anchoredPosition=at; i.rectTransform.sizeDelta=size;
            i.sprite=Icon(icon); i.color=color; i.raycastTarget=false;
            if(icon=="LibCard") { i.type=Image.Type.Sliced; i.pixelsPerUnitMultiplier=Mathf.Max(1,54/Mathf.Max(8,Mathf.Min(size.x,size.y))); }
            return i;
        }
        RawImage Photo(Transform parent,Vector2 at,Vector2 size,Texture t)
        {
            var i=new GameObject("Drawing",typeof(RectTransform)).AddComponent<RawImage>();
            i.transform.SetParent(parent,false); i.rectTransform.anchoredPosition=at; i.rectTransform.sizeDelta=size; i.texture=t; i.raycastTarget=false;
            return i;
        }
        TextMeshProUGUI Text(Transform parent,string value,Vector2 at,Vector2 size,float points,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
        {
            var t=new GameObject("Text",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent,false); t.rectTransform.anchoredPosition=at; t.rectTransform.sizeDelta=size;
            t.font=registry.Font; t.fontSize=points; t.color=color; t.text=value; t.alignment=align; t.raycastTarget=false; t.textWrappingMode=TextWrappingModes.NoWrap; t.fontStyle=FontStyles.Bold;
            words.Add(t);
            return t;
        }

        /// 校園座標在圖上的位置（以圖紙中心為原點）。
        Vector2 Map(Vector3 p)
        {
            float u=(p.x-atlas.x0)/(atlas.x1-atlas.x0),v=(p.z*atlas.sin+p.y*atlas.cos-atlas.v0)/(atlas.v1-atlas.v0);
            return new((u-.5f)*atlas.w*Scale,(v-.5f)*atlas.h*Scale);
        }

        void Awake()
        {
            registry=GetComponent<CampusZoneRegistry>();
            atlas=JsonUtility.FromJson<Atlas>(Resources.Load<TextAsset>("CampusMap").text);
            root=new GameObject("Campus Atlas",typeof(RectTransform)).GetComponent<RectTransform>();
            var canvas=root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=900;
            var scaler=root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new(1280,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var back=Box(root,Vector2.zero,new(6000,6000),new Color(.12f,.08f,.18f,.80f)); panel=back.rectTransform;

            // 左邊：手繪地圖
            float wide=atlas.w*Scale;
            Box(panel,new(-346,-5),new(wide+22,High+12),new Color(.05f,.02f,.10f,.55f));
            var frame=Box(panel,new(-350,0),new(wide+16,High+14),paper);
            sheet=Photo(frame.transform,Vector2.zero,new(wide,High),Resources.Load<Texture2D>("LibCampMap")).rectTransform;
            var cuts=Resources.Load<Texture2D>("LibCampMapCuts");
            halo=Box(sheet,Vector2.zero,new(60,60),new Color(1,.80f,.24f,.0f),"LibRing").rectTransform;
            for(int i=0;i<17;i++)
            {
                var c=atlas.cuts[i];
                var at=new Vector2((c.x-.5f)*atlas.w,(c.y-.5f)*atlas.h)*Scale;
                bright[i]=Photo(sheet,at,new Vector2(c.w,c.h)*Scale,cuts);
                bright[i].uvRect=new Rect(c.u/2048,c.v/2048,c.w/2048,c.h/2048);
            }
            you=Box(sheet,Vector2.zero,new(34,34),Color.white,"LibCampYou").rectTransform;
            for(int i=0;i<17;i++)
            {
                var c=atlas.cuts[i];
                var at=new Vector2((c.x-.5f)*atlas.w,(c.y-.5f)*atlas.h-c.h*.5f)*Scale+Nudge[i];
                if(i==16) at=Map(new Vector3(0,0,8))+Nudge[i];
                plates[i]=Box(sheet,at,new(100,25),cream); tags[i]=plates[i].rectTransform;
                var t=Text(tags[i],Short[i],new(11,0),new(100,25),15,ink); float w=t.GetPreferredValues(Short[i]).x; t.rectTransform.sizeDelta=new(w+2,24);
                labels[i]=t; tags[i].sizeDelta=new(w+42,25); badges[i]=Box(tags[i],new(-(w+42)/2+13,0),new(23,23),Color.white,"LibCampBadge1");
            }
            // 建議的下一站：樓房外圈的金環，加一面小旗
            flag=Box(sheet,Vector2.zero,new(66,24),plum).rectTransform; Text(flag,"下一站",Vector2.zero,new(70,24),15,cream);
            you.SetAsLastSibling();

            // 右邊：這一區的介紹與清單
            Box(panel,new(279,-5),new(676,High+12),new Color(.05f,.02f,.10f,.55f));
            var page=Box(panel,new(275,0),new(670,High+8),cream).transform;
            chip=Box(page,Vector2.zero,new(56,21),plum).rectTransform; Text(chip,"下一站",Vector2.zero,new(56,21),13,cream);
            Text(page,"銘傳大學　桃園校區",new(-165,312),new(300,40),27,ink,TextAlignmentOptions.Left);
            progress=Text(page,"",new(168,312),new(300,36),19,plum,TextAlignmentOptions.Right);
            for(int i=0;i<17;i++) pips[i]=Box(page,new(-304+38*i,279),new(31,10),Color.gray);

            var card=Box(page,new(0,136),new(626,250),paper).transform; detail=(RectTransform)card;
            Box(card,new(-190,0),new(226,226),new Color32(255,252,240,255));
            portrait=Photo(card,new(-190,0),new(214,214),Resources.Load<Texture2D>("LibCampFaces"));
            bigStamp=Box(card,new(-28,82),new(58,58),Color.white,"LibCampIcon1");
            big=Text(card,"",new(154,82),new(290,48),29,ink,TextAlignmentOptions.Left);
            title=Text(card,"",new(122,34),new(354,32),20,plum,TextAlignmentOptions.Left);
            stampPlate=Box(card,new(4,-16),new(112,36),plum); stampText=Text(stampPlate.transform,"",Vector2.zero,new(104,32),18,cream);
            state=Text(card,"",new(122,-56),new(354,30),17,ink,TextAlignmentOptions.Left);
            goPlate=Box(card,new(122,-97),new(354,38),new Color32(240,176,60,255)); var go=goPlate.transform; if(Thumbs.On) ((RectTransform)go).sizeDelta=new(354,56); goText=Text(go,Go,Vector2.zero,new(340,34),Thumbs.Pick(18,24),ink);

            for(int i=0;i<17;i++)
            {
                int col=i/6,row=i%6;
                lines[i]=Box(page,Thumbs.On?new(-211+211*col,-22-55*row):new(-211+211*col,-14-46*row),new(203,Thumbs.Pick(40,51)),paper); rows[i]=lines[i].rectTransform;
                Box(rows[i],new(-81,0),new(33,33),Color.white,"LibCampIcon"+(i+1));
                names[i]=Text(rows[i],Short[i],new(8,0),new(134,32),Thumbs.Pick(17,20),ink,TextAlignmentOptions.Left);
                if(Trial.On)
                {
                    // 第二行直接寫能不能玩
                    bool can=Trial.Open((ZoneId)(i+1)); names[i].rectTransform.anchoredPosition=new(8,10); names[i].fontSize=18; if(!can) names[i].color=faint;
                    Text(rows[i],can?"可以玩":"還沒開放",new(8,-12),new(134,22),15,can?mint:faint,TextAlignmentOptions.Left);
                }
                marks[i]=Box(rows[i],new(84,0),new(22,22),Color.white,"LibCampBadge1");
            }
            if(Thumbs.On)
            {
                // 清單第三欄的空位剛好放收起
                var shut=Box(page,new(211,-22-55*5),new(203,51),plum); quit=shut.rectTransform; Text(quit,"收起",Vector2.zero,new(180,40),23,cream);
            }
            else Text(page,"滑鼠或方向鍵選擇　　M／Esc 收起　　B 校園紀念冊　　紅色箭頭是你",new(0,-318),new(626,28),16,new Color32(120,98,136,255));
            chip.SetAsLastSibling();
            panel.gameObject.SetActive(false);

            toast=Box(root,new(0,212),new(620,64),cream);
            Box(toast.transform,Vector2.zero,new(632,76),plum).transform.SetAsFirstSibling();
            var face=Box(toast.transform,Vector2.zero,new(620,64),cream); face.name="Face";
            toast.enabled=false;
            message=Text(toast.transform,"",Vector2.zero,new(590,56),24,ink);
            toast.gameObject.SetActive(false);
            fade=Box(root,Vector2.zero,new(10000,10000),Color.clear);
        }

        /// 上方的紙條。gate 是重要消息：遇到淨化演出會等演完才顯示。可以寫兩行。
        public void Notify(string text,bool gate=false,float seconds=0)
        {
            if(seconds<=0) seconds=gate?5:2.4f;
            until=Time.unscaledTime+seconds; lasts=seconds;
            loud=gate; slip=true;
            message.text=text;
            float w=Mathf.Clamp(message.GetPreferredValues(text).x+70,300,1000), high=text.Contains('\n')?104:64;
            toast.rectTransform.anchoredPosition=new(0,212-(high-64)*.5f);
            foreach(Transform c in toast.transform)
            {
                if(c==message.transform) message.rectTransform.sizeDelta=new(w-30,high-8);
                else ((RectTransform)c).sizeDelta=c.name=="Face"?new(w,high):new(w+12,high+12);
            }
        }
        /// 讀檔或開新遊戲：之前的消息不算數了。
        internal void Hush() { until=0; loud=slip=false; }
        /// 測試用：現在看得到的消息。
        internal string Said => toast.gameObject.activeSelf?message.text:"";

        void Show(bool visible)
        {
            open=PlayerContext.PanelOpen=visible;
            Cursor.lockState=visible?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=visible;
            panel.gameObject.SetActive(visible);
            if (!visible) return;
            int count=registry.GetPurifiedCount();
            progress.text=Trial.On?Trial.Progress(count):$"淨化 {count} / 17　"+(count==17?"全校晴朗":registry.Remaining>0 ? $"正門還差 {registry.Remaining} 區" : registry.Get(ZoneId.Gate).state==ZoneState.Purified?"正門已淨化":"正門已開放");
            for(int i=0;i<17;i++) pips[i].enabled=!Trial.On;
            for(int i=0;i<17;i++) pips[i].color=i<count?mint:new Color(.44f,.32f,.62f,.30f);
            var p=PlayerContext.Root?PlayerContext.Root.position:Vector3.zero; float near=float.MaxValue;
            foreach(var z in registry.zones)
            {
                int i=(int)z.id-1; bool clean=z.state==ZoneState.Purified;
                bright[i].enabled=clean;
                badges[i].sprite=marks[i].sprite=Icon(clean?"LibCampBadge2":z.state==ZoneState.Locked?"LibCampBadge0":"LibCampBadge1");
                if((z.spawn-p).sqrMagnitude<near) { near=(z.spawn-p).sqrMagnitude; pick=i; }
            }
            foreach(var z in registry.zones)
            {
                int i=(int)z.id-1; if(Trial.Open(z.id)) continue;
                badges[i].sprite=marks[i].sprite=Icon("LibCampBadge0"); labels[i].color=faint;
            }
            if(Trial.On || (Thumbs.On || registry.GetPurifiedCount()==0) && registry.Next!=null) pick=(int)(registry.Next!=null?registry.Next.id:Trial.First)-1;      // 直接翻到建議的下一站，照提示點「走到門口」才不會走錯
            Point();
            lastMouse=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
            Pick(pick);
        }

        static string Go => Thumbs.Say("Enter 或點一下，走到門口","點這裡，走到門口");

        /// 把建議的下一站標出來；沒有建議時收起來。
        void Point()
        {
            var to=registry.Next; bool on=to!=null;
            flag.gameObject.SetActive(on); halo.gameObject.SetActive(on); chip.gameObject.SetActive(on); if(!on) return;
            int i=(int)to.id-1; var shape=bright[i].rectTransform;
            halo.anchoredPosition=shape.anchoredPosition; halo.sizeDelta=Vector2.one*(Mathf.Max(shape.sizeDelta.x,shape.sizeDelta.y)+26);
            halo.SetSiblingIndex(bright[16].transform.GetSiblingIndex()); flag.anchoredPosition=tags[i].anchoredPosition+new Vector2(0,24);
            flag.SetAsLastSibling(); you.SetAsLastSibling();
            chip.anchoredPosition=rows[i].anchoredPosition+new Vector2(75,rows[i].sizeDelta.y*.5f+1); chip.SetAsLastSibling();
        }

        void Pick(int i)
        {
            pick=i; pop=0;
            var z=registry.zones[i]; bool clean=z.state==ZoneState.Purified,locked=z.state==ZoneState.Locked;
            for(int k=0;k<17;k++)
            {
                bool on=k==i;
                bool can=Trial.Open((ZoneId)(k+1));
                plates[k].color=on?new Color32(255,206,92,255):can?cream:dull; lines[k].color=on?new Color32(255,206,92,255):can?paper:new Color32(232,226,222,255);
                tags[k].localScale=Vector3.one*(on?1.12f:1);
            }
            tags[i].SetAsLastSibling(); flag.SetAsLastSibling(); you.SetAsLastSibling();
            portrait.uvRect=new Rect((i%5*408+4)/2048f,1-(i/5*408+404)/2048f,400/2048f,400/2048f);
            portrait.color=clean?Color.white:new Color(.78f,.66f,.96f);
            bigStamp.sprite=Icon("LibCampIcon"+(i+1));
            big.text=z.name;
            big.fontSize=29; if(big.GetPreferredValues(z.name).x>288) big.fontSize=29*288/big.GetPreferredValues(z.name).x;
            title.text="《"+CampusPlan.Load().At(z.id).title+"》";
            stampText.text=clean?"已淨化":locked?"封鎖中":"紫霧中";
            stampPlate.color=clean?mint:locked?new Color32(108,104,128,255):plum;
            state.text=clean?"門開著，隨時可以再玩一次":locked?registry.Reason(z):z==registry.Next?"建議的下一站，還在等人進去":"還在等人進去";
            if(Trial.On)
            {
                bool can=Trial.Open(z.id); stampText.text=can?(clean?"已淨化":locked?"封鎖中":"可以玩"):"還沒開放"; stampPlate.color=can && !locked?mint:new Color32(108,104,128,255); if(!can) portrait.color=new Color(.62f,.60f,.66f);
                if(!can) state.text="這個地方還在準備，試玩版進不去";
                goText.text=can?Go:"還沒開放，只能走到門口看看"; goText.fontSize=can?Thumbs.Pick(18,24):Thumbs.Pick(17,21); goPlate.color=can?new Color32(240,176,60,255):dull;
            }
        }

        /// 往那個方向找圖上最順手的一區。
        int Step(Vector2 way)
        {
            int best=pick; float least=float.MaxValue; Vector2 from=tags[pick].anchoredPosition;
            for(int i=0;i<17;i++)
            {
                var d=tags[i].anchoredPosition-from; float along=Vector2.Dot(d,way); if(i==pick || along<12) continue;
                float cost=along+2.4f*Mathf.Abs(d.x*way.y-d.y*way.x); if(cost<least) { least=cost; best=i; }
            }
            return best;
        }

        void Update()
        {
            toast.gameObject.SetActive(Time.unscaledTime<until && !PlayerContext.PanelOpen && !PurificationDirector.Playing);
            if(slip && toast.gameObject.activeSelf) { slip=false; DisplaySettingsMenu.Cue("note"); }
            if(PurificationDirector.Playing && loud) until=Mathf.Max(until,Time.unscaledTime+Mathf.Max(4.5f,lasts));       // 演出蓋住的重要消息，演完再出現
            if (travel || !PlayerContext.Root || PurificationDirector.Playing ||
                DebugWeatherToggle.Visible || (!open && PlayerContext.PanelOpen)) return;
            var k=Keyboard.current;
            if (k!=null && (k.mKey.wasPressedThisFrame || open && k.escapeKey.wasPressedThisFrame))
            {
                if (open) StartCoroutine(Close());
                else { Show(true); DisplaySettingsMenu.Cue("map_open"); }
                return;
            }
            if (!open) return;
            if (k!=null && k.bKey.wasPressedThisFrame) { AlbumBook.Ask(); StartCoroutine(Close()); return; }
            var p=PlayerContext.Root;
            you.anchoredPosition=Map(p.position);
            var f=p.forward; you.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(f.z*atlas.sin,f.x)*Mathf.Rad2Deg-90);
            you.localScale=Vector3.one*(1+.08f*Mathf.Sin(Time.unscaledTime*5));
            float glow=.5f+.5f*Mathf.Sin(Time.unscaledTime*3.2f); halo.GetComponent<Image>().color=new Color(1,.62f,.05f,.65f+.35f*glow); halo.localScale=Vector3.one*(1+.05f*glow);
            pop=Mathf.MoveTowards(pop,1,Time.unscaledDeltaTime*6);
            portrait.rectTransform.localScale=Vector3.one*(.90f+.10f*pop+.05f*Mathf.Sin(pop*Mathf.PI));
            bool go=false;
            if(k!=null)
            {
                int next=pick;
                if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame) next=Step(Vector2.up);
                if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame) next=Step(Vector2.down);
                if(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame) next=Step(Vector2.left);
                if(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame) next=Step(Vector2.right);
                if(k.tabKey.wasPressedThisFrame) next=(pick+(k.shiftKey.isPressed?16:1))%17;
                if(next!=pick) { Pick(next); DisplaySettingsMenu.Cue("move"); }
                go=k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame;
            }
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                var at=mouse.position.ReadValue(); int over=-1;
                bool Hit(RectTransform r)=>RectTransformUtility.RectangleContainsScreenPoint(r,at);
                for(int i=0;i<17 && over<0;i++) if(Hit(tags[i])||Hit(rows[i])) over=i;
                if(over<0) { float least=float.MaxValue; for(int i=0;i<17;i++) if(Hit(bright[i].rectTransform)) { float d=((Vector2)bright[i].rectTransform.position-at).sqrMagnitude; if(d<least) { least=d; over=i; } } }
                bool click=mouse.leftButton.wasPressedThisFrame;
                if(over>=0 && over!=pick && ((at-lastMouse).sqrMagnitude>4||click)) { Pick(over); DisplaySettingsMenu.Cue("move"); }
                lastMouse=at;
                if(click && quit && Hit(quit)) { StartCoroutine(Close()); return; }
                // 手指先選再確認，免得點歪就走錯地方
                go|=click && (over>=0 && !Thumbs.On || Hit(detail));
            }
            if(go) StartCoroutine(Travel(registry.zones[pick]));
        }

        IEnumerator Close()
        {
            travel=true; DisplaySettingsMenu.Cue("map_close");
            yield return null;
            Show(false);
            travel=false;
        }

        IEnumerator Travel(ZoneRuntimeData z)
        {
            travel=true; DisplaySettingsMenu.Cue("map_go");
            yield return Fade(true);
            panel.gameObject.SetActive(false);
            PlayerContext.Teleport(z.spawn,z.yaw);
            if(z==registry.Next) Hush();      // 已經照著走到了，不用再提醒
            PlayerContext.Root.GetComponent<PlayerMotor>()?.ResetPitch();
            yield return Fade(false);
            Show(false);
            travel=false;
        }

        IEnumerator Fade(bool dark)
        {
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*4)
            {
                fade.color=new Color(.10f,.06f,.16f,dark?t:1-t);
                yield return null;
            }
            fade.color=dark?new Color(.10f,.06f,.16f,1):Color.clear;
        }

        /// 測試用：字有沒有超出自己的框、標籤有沒有互相壓到。
        internal List<string> Faults()
        {
            var bad=new List<string>();
            foreach(var t in words) if(t.isActiveAndEnabled && t.text.Length>0) { var s=t.GetPreferredValues(t.text); if(s.x>t.rectTransform.sizeDelta.x+3 || s.y>t.rectTransform.sizeDelta.y+4) bad.Add($"{t.text} {s.x:0}x{s.y:0} in {t.rectTransform.sizeDelta}"); }
            Rect R(RectTransform r)=>new(r.anchoredPosition-r.sizeDelta/2,r.sizeDelta);
            for(int i=0;i<17;i++) { var a=R(tags[i]); if(Mathf.Abs(a.center.x)+a.width/2>sheet.sizeDelta.x/2 || Mathf.Abs(a.center.y)+a.height/2>High/2) bad.Add("off the sheet "+Short[i]); for(int j=i+1;j<17;j++) if(a.Overlaps(R(tags[j]))) bad.Add(Short[i]+" x "+Short[j]); }
            return bad;
        }

        void OnDestroy() { foreach(var s in sprites.Values) if(s) Destroy(s); if (root) Destroy(root.gameObject); }
    }
}
