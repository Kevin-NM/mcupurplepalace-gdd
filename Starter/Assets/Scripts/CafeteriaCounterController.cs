using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Order = CafeteriaOrderData;

[RequireComponent(typeof(FoodPalaceManager), typeof(BoxCollider))]
public sealed class CafeteriaCounterController : MonoBehaviour, IClickable
{
    public Material card, glow;
    FoodPalaceManager game;
    Camera view;
    Canvas screen, hud;
    bool open, leaving, locked, wasEnabled;
    Vector3 home;
    Quaternion rotation;
    float travel, finale, clock;
    Keyboard keys;
    char typed;
    AudioSource speaker;
    AudioClip good, bad;

    public bool CanClick => isActiveAndEnabled && !locked && !open && !PlayerContext.PanelOpen &&
        PlayerContext.Zone == PalaceId.Dining &&
        Vector3.Distance(PlayerContext.HeadPosition, transform.TransformPoint(0,1,2.1f)) <= Order.Distance;

    void Start()
    {
        game = GetComponent<FoodPalaceManager>();
        view = Camera.main;
        screen = GameObject.Find("UI_Screen")?.GetComponent<Canvas>();
        speaker = gameObject.AddComponent<AudioSource>();
        good = Tone(880);
        bad = Tone(196);
        BuildArt();
        BuildHud();
        game.Delivered += Deliver;
        game.Mistake += Mistake;
        game.Wrong += Wrong;
        TickArt(0,0);
    }

    AudioClip Tone(int frequency)
    {
        var clip = AudioClip.Create("Bell", 4410, 1, 22050, false);
        var data = new float[4410];
        for (int i=0; i<data.Length; i++)
            data[i] = .28f * Mathf.Sin(i * 2 * Mathf.PI * frequency / 22050) * (1 - i/4410f);
        clip.SetData(data,0);
        return clip;
    }

    void Deliver() { ServeArt(); speaker.PlayOneShot(good); }
    void Wrong() => speaker.PlayOneShot(bad);
    void Mistake(string reason) { FailArt(); Wrong(); }
    void TextKey(char c) { if (Application.isFocused) typed = char.ToLowerInvariant(c); }

    public void OnClick(Vector3 point)
    {
        if (!CanClick) return;
        open = PlayerContext.PanelOpen = true;
        PlayerContext.Teleport(transform.TransformPoint(.9f,.05f,.6f),transform.eulerAngles.y);
        home = view.transform.localPosition;
        rotation = view.transform.localRotation;
        if (screen) { wasEnabled = screen.enabled; screen.enabled = false; }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (!open || leaving) return;
        game.Pause();
        leaving = true;
        hud.enabled = false;
    }

    public void Lock()
    {
        locked = true;
        if (!open) return;
        if (game.Served < Order.Target) { Restore(); return; }
        finale = Order.Finale;
        WinArt();
    }

    void Restore()
    {
        if (!open) return;
        if (view) view.transform.SetLocalPositionAndRotation(home, rotation);
        if (screen) screen.enabled = wasEnabled;
        if (hud) hud.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        open = leaving = PlayerContext.PanelOpen = false;
        travel = 0;
        game.Pause();
    }

    void OnDisable()
    {
        Restore();
        if (keys != null) keys.onTextInput -= TextKey;
        keys = null;
    }

    void OnDestroy()
    {
        if (game)
        {
            game.Delivered -= Deliver;
            game.Mistake -= Mistake;
            game.Wrong -= Wrong;
        }
        DisposeArt();
        if (hud) Destroy(hud.gameObject);
        if (circle) { Destroy(circle.texture); Destroy(circle); }
        if (font) Destroy(font);
        if (good) Destroy(good);
        if (bad) Destroy(bad);
    }

    void LateUpdate()
    {
        if (!locked && game.Won) Lock();
        if (keys != Keyboard.current)
        {
            if (keys != null) keys.onTextInput -= TextKey;
            keys = Keyboard.current;
            if (keys != null) keys.onTextInput += TextKey;
        }
        char key = typed;
        typed = default;
        if (!open)
        {
            if (CanClick && (key == 'e' || keys?.eKey.wasPressedThisFrame == true))
                OnClick(default);
            return;
        }
        if (PlayerContext.Zone != PalaceId.Dining) { Restore(); return; }
        float dt = Time.deltaTime;
        if (key == 27 || keys?.escapeKey.wasPressedThisFrame == true) Close();
        if (leaving || travel < 1)
        {
            travel = Mathf.MoveTowards(travel, leaving ? 0 : 1, dt/Order.CameraDuration);
            float t = Mathf.SmoothStep(0,1,travel);
            var parent = view.transform.parent;
            view.transform.SetPositionAndRotation(
                Vector3.Lerp(parent.TransformPoint(home),transform.TransformPoint(0,2.25f,4.4f),t),
                Quaternion.Slerp(parent.rotation*rotation,transform.rotation*Quaternion.Euler(20,180,0),t));
            if (leaving && travel == 0) Restore();
            return;
        }
        hud.enabled = true;
        var mouse = Mouse.current;
        var button = mouse?.leftButton;
        var input = new CookingInput {
            down = button?.wasPressedThisFrame == true, held = button?.isPressed == true,
            up = button?.wasReleasedThisFrame == true, dx = mouse?.delta.ReadValue().x ?? 0
        };
        if (locked)
        {
            finale -= dt;
            if (finale <= 0) { Close(); return; }
        }
        else if (game.Lost)
        {
            if (input.down && RectTransformUtility.RectangleContainsScreenPoint(retry.rectTransform,mouse.position.ReadValue()))
                game.Retry();
            else { DrawHud(); return; }
        }
        else
        {
            if (input.down) input.station = HitStation(view.ScreenPointToRay(mouse.position.ReadValue()));
            for (int i=0; i<3; i++)
                if (key == '1'+i || keys?[(Key)((int)Key.Digit1+i)].wasPressedThisFrame == true)
                    input.station = i+1;
            game.Tick(dt,input);
            if (game.Won) Lock();
        }
        clock += dt;
        TickArt(dt,input.dx);
        DrawHud();
    }
    TMP_FontAsset font;
    Image retry, ring, target, bar, zone, marker, pointer;
    TMP_Text top, tip, board, retryLabel;
    TMP_Text[] labels = new TMP_Text[3], tickets = new TMP_Text[4];
    Image[] patience = new Image[4], icons = new Image[4];
    readonly Color ink = new Color(.14f,.075f,.12f,.96f), gold = new Color(1,.71f,.17f);
    Sprite circle;

    Image Panel(float x,float y,float w,float h,Color color,Transform host=null)
    {
        var img = new GameObject("Paper",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        var r = img.rectTransform;
        r.SetParent(host ? host : hud.transform,false);
        r.anchorMin = r.anchorMax = new Vector2(x,y);
        r.sizeDelta = new Vector2(w,h);
        img.color = color;
        return img;
    }

    TMP_Text Label(float x,float y,float w,float h,int size)
    {
        var bg = Panel(x,y,w,h,ink);
        var text = new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var r = text.rectTransform;
        r.SetParent(bg.transform,false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.sizeDelta = Vector2.zero;
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        return text;
    }

    void BuildHud()
    {
        font = TMP_FontAsset.CreateFontAsset("Microsoft JhengHei","Regular",60);
        hud = new GameObject("三秒快廚",typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
        hud.renderMode = RenderMode.ScreenSpaceOverlay;
        hud.sortingOrder = 99;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        scaler.matchWidthOrHeight = .5f;
        hud.enabled = false;
        top = Label(.55f,.94f,590,54,26);
        board = Label(.145f,.842f,300,75,20);
        board.transform.parent.GetComponent<Image>().color = new Color(.05f,.21f,.18f);
        tip = Label(.5f,.075f,820,60,26);
        string[] names = {"1   飯糰","2   湯麵","3   珍奶"};
        for(int i=0;i<3;i++)
        {
            labels[i] = Label(.24f+.26f*i,.22f,175,47,24);
            labels[i].text = names[i];
        }
        for(int i=0;i<4;i++)
        {
            tickets[i] = Label(.57f+.118f*i,.74f+i*.024f, 144,52,18);
            var host = tickets[i].transform.parent;
            patience[i] = Panel(.5f,0,120,6,gold,host);
            icons[i] = Panel(.5f,1,17,17,gold,host);
        }
        pointer = Panel(.5f,.30f,10,32,gold);
        for(int i=-1;i<=1;i+=2)
            Panel(.5f,0,10,24,gold,pointer.transform).rectTransform.localRotation = Quaternion.Euler(0,0,45*i);
        var tex = new Texture2D(256,256,TextureFormat.RGBA32,false);
        for(int y=0;y<256;y++)
            for(int x=0;x<256;x++)
                tex.SetPixel(x,y,Mathf.Abs(Vector2.Distance(new Vector2(x,y),new Vector2(127.5f,127.5f))-122)<5 ? Color.white : Color.clear);
        tex.Apply();
        circle = Sprite.Create(tex,new Rect(0,0,256,256),Vector2.one*.5f);
        target = Panel(.24f,.47f,132,132,Color.white);
        ring = Panel(.24f,.47f,132,132,gold);
        target.sprite = ring.sprite = circle;
        bar = Panel(.5f,.305f,300,22,ink);
        zone = Panel(.5f,.5f,80,22,gold,bar.transform);
        marker = Panel(0,.5f,7,34,Color.white,bar.transform);
        retryLabel = Label(.5f,.5f,440,156,30);
        retry = retryLabel.transform.parent.GetComponent<Image>();
    }

    void DrawHud()
    {
        var q = game.Queue;
        var cook = game.Cook;
        var order = game.Order.GetValueOrDefault();
        int k = (int)order.Kind;
        top.text = game.Tutorial ? $"三秒快廚     教學 {game.TutorialIndex+1} / 3     Esc 暫停" :
            $"出餐  {game.Served} / 12      剩 {game.Remaining:0.0} 秒      氣走  {game.Angry} / 3";
        var s = WeatherRuleHub.Instance?.Latest;
        var w = Order.Weights(s);
        board.text = s == null || !s.valid || float.IsNaN(s.temperature) ? "氣象站離線\n今日均衡供應" :
            $"{s.stationName}  {s.temperature:0.#}°C\n"+(w.tea>.5 ? "熱到爆！珍奶爆單" : w.noodles>.5 ? "暖胃湯麵熱賣中" : "今日均衡供應");
        for(int i=0;i<4;i++)
        {
            var host = tickets[i].transform.parent;
            host.gameObject.SetActive(i<q.Count && !game.Won);
            if(i>=q.Count) continue;
            var d = q.GetOrder(i);
            bool twoOrders = i == 0 && q.Second.HasValue;
            // 教授兩張單共用耐心條，預留第二行，避免圖示遮住第一道菜。
            ((RectTransform)host).sizeDelta = new Vector2(144, twoOrders ? 80 : 52);
            tickets[i].text = twoOrders ? d.Name + "\n" + q.Second.Value.Name : d.Name;
            tickets[i].color = i==0 ? gold : Color.white;
            icons[i].rectTransform.localRotation = Quaternion.Euler(0,0,d.Kind==Order.Dish.Rice ? 45 : 0);
            icons[i].rectTransform.sizeDelta = d.Kind switch {
                Order.Dish.Rice => new Vector2(16,16), Order.Dish.Noodles => new Vector2(28,12), _ => new Vector2(13,24) };
            float ratio = game.Tutorial ? 0 : Mathf.Clamp01(q.PatienceRatio(i));
            patience[i].rectTransform.sizeDelta = new Vector2(120*ratio,6);
            patience[i].color = Color.Lerp(Color.red,gold,ratio);
        }
        retry.gameObject.SetActive(game.Lost);
        retryLabel.text = game.Message+"\n<color=#FFC34B>再試一次</color>";
        bool active = cook.Active;
        pointer.gameObject.SetActive(!active && game.Order.HasValue && (game.Tutorial || game.Flash>0));
        pointer.rectTransform.anchorMin = pointer.rectTransform.anchorMax = new Vector2(.24f+.26f*k,.31f+.01f*Mathf.Sin(clock*(game.Flash>0 ? 40 : 6)));
        target.enabled = ring.enabled = active && k==0;
        ring.rectTransform.localScale = Vector3.one*cook.Progress;
        bar.gameObject.SetActive(active && k!=0);
        bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(.24f+.26f*k,.30f);
        float low = k==1 ? order.Low : order.Special ? .5f : .97f;
        float high = k==1 ? order.High : order.Special ? .85f : 1;
        zone.rectTransform.anchorMin = zone.rectTransform.anchorMax = new Vector2((low+high)/2,.5f);
        zone.rectTransform.sizeDelta = new Vector2(300*(high-low),22);
        marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(cook.Progress,.5f);
        tip.text = game.Won ? "出餐完成！餐飲樓恢復暖橘色" : game.Lost ? "點選再試一次，或按 Esc 離開" :
            game.Message.Length>0 ? game.Message : !game.Order.HasValue ? "下一位客人就要到了" :
            !active ? $"請做 {order.Name}    點料理台或按 {k+1} 選台" :
            !cook.Ready ? "先放開左鍵，準備開始" :
            k==0 ? $"金環縮到白圈時點左鍵    {cook.Count} / {order.Beats}" :
            k==1 ? "按住左鍵煮麵，白線進入金區時放開" :
            $"按住左鍵左右搖    {cook.Count} 下    "+(order.Special ? "搖 3～5 下放開" : "搖滿 6 下");
    }

    // 紙卡以 +Z 為正面，所有位置相對於餐飲房間。
    readonly System.Collections.Generic.Dictionary<int, Material> inks = new();
    readonly Transform[] guests = new Transform[5], meals = new Transform[3], mistakes = new Transform[3];
    readonly Transform[] steam = new Transform[32];
    readonly Collider[] stations = new Collider[3];
    Transform strands, lamp;
    int dishIndex, previousHits, flying = -1, spoiled = -1;
    float bounce, lean, flight, cleaning, burst;

    Transform Group(Transform parent, string label, float x, float y, float z)
    {
        Transform t = new GameObject(label).transform;
        t.SetParent(parent, false);
        t.localPosition = new Vector3(x,y,z);
        return t;
    }

    Material Ink(int rgb)
    {
        if (rgb < 0) return glow;
        if (!inks.TryGetValue(rgb, out Material ink))
        {
            ink = new Material(card);
            ink.SetTextureScale("_BaseMap", new Vector2(.1f,.2f));
            ink.SetTextureOffset("_BaseMap", new Vector2(.7625f,.525f));
            ink.SetColor("_BaseColor", new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,255));
            inks.Add(rgb, ink);
        }
        return ink;
    }

    Transform Cut(Transform parent, int rgb, float x, float y, float z, float w, float h, float d=.04f, float angle=0, bool round=false)
    {
        var piece = GameObject.CreatePrimitive(round ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        var col = piece.GetComponent<Collider>();
        col.enabled = false;
        Destroy(col);
        var t = piece.transform;
        t.SetParent(parent,false);
        t.localPosition = new Vector3(x,y,z);
        t.localRotation = Quaternion.Euler(round ? 90 : 0,0,angle);
        t.localScale = round ? new Vector3(w,d*.5f,h) : new Vector3(w,h,d);
        piece.GetComponent<Renderer>().sharedMaterial = Ink(rgb);
        return t;
    }

    const int Paper = 0xfff6de, DarkInk = 0x382134;

    Transform Guest(int i, int hair, int coat)
    {
        bool prof = i == 4;
        var t = Group(transform, prof ? "Professor" : "Student",0,0,0);
        Cut(t,Paper,0,.64f,0,.66f,.86f);
        Cut(t,coat,0,.65f,.03f,.6f,.8f);
        Cut(t,Paper,0,.91f,.06f,.18f,.18f,.02f,45);
        Cut(t,prof ? 0xdf5135 : DarkInk,0,.76f,.08f,.07f,.33f);
        Cut(t,Paper,0,1.22f,0,.68f,.65f,.06f,0,true);
        Cut(t,hair,0,1.23f,.05f,.62f,.58f,.04f,0,true);
        Cut(t,0xffca94,0,1.17f,.08f,.54f,.45f,.04f,0,true);
        Cut(t,hair,0,1.38f,.11f,.53f,.14f,.04f,prof ? 0 : 6-i*5);
        foreach (int side in new[]{-1,1})
        {
            Cut(t,DarkInk,.17f*side,.14f,0,.18f,.28f);
            Cut(t,0xffca94,.29f*side,.54f,.06f,.12f,.14f,.05f,0,true);
            if (prof)
            {
                Cut(t,DarkInk,.12f*side,1.2f,.13f,.23f,.16f);
                Cut(t,Paper,.12f*side,1.2f,.16f,.18f,.11f);
                Cut(t,hair,.05f*side,1.08f,.14f,.12f,.05f,.03f,-side*20);
            }
            Cut(t,DarkInk,.12f*side,1.2f,.19f,.044f,.071f);
            Cut(t,0xef856c,.17f*side,1.09f,.114f,.09f,.04f,.02f,0,true);
        }
        Cut(t,DarkInk,0,1.06f,.12f,.075f,.024f);
        if (prof)
        {
            Cut(t,DarkInk,0,1.53f,0,.76f,.09f);
            Cut(t,-1,.35f,1.4f,.03f,.032f,.24f);
        }
        t.gameObject.SetActive(false);
        return t;
    }

    Vector3 DishOrigin(int i) => new Vector3(1.4f*(1-i),1.04f,2.1f);

    void BuildArt()
    {
        guests[0] = Guest(0,DarkInk,0xdd4054);
        guests[1] = Guest(1,0x894521,0x2ca795);
        guests[2] = Guest(2,0xdf9539,0x5754a6);
        guests[3] = Guest(3,0x612c59,0xe17a28);
        guests[4] = Guest(4,0xd8d5e0,0x2f3966);

        Cut(transform,0x883b2d,0,.46f,2.1f,4.05f,.92f,.67f);
        Cut(transform,Paper,0,.92f,2.1f,4.18f,.09f,.76f);
        for (int j=-9;j<=9;j++)
            Cut(transform,j%2==0 ? 0xe85829 : 0xffbb47,j*.21f,.51f,1.75f,.21f,.7f);
        lamp = Cut(transform,-1,0,.89f,2.45f,4,.08f);
        lamp.gameObject.SetActive(false);
        int[] colors = {0x23826d,0xd84633,0x923a75};
        for (int i=0;i<3;i++)
        {
            var origin = DishOrigin(i);
            var tray = Group(transform,"Tray",origin.x,.99f,2.1f);
            Cut(tray,Paper,0,0,0,1.17f,.06f,.73f);
            Cut(tray,colors[i],0,.02f,0,1.1f,.06f,.68f);
            var zone = tray.gameObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = new Vector3(0,.29f,0);
            zone.size = new Vector3(1.16f,.74f,.72f);
            stations[i] = zone;
            meals[i] = Group(transform,"Dish",origin.x,origin.y,origin.z);
            mistakes[i] = Group(transform,"Spoiled",origin.x,origin.y,origin.z);
            mistakes[i].gameObject.SetActive(false);
        }
        var rice = meals[0];
        Cut(rice,Paper,0,.26f,0,.45f,.45f,.1f,45);
        Cut(rice,Paper,0,.15f,0,.59f,.28f,.11f);
        Cut(rice,0x173535,0,.12f,.07f,.22f,.23f);
        Cut(rice,0xe63e32,0,.33f,.08f,.12f,.12f,.04f,0,true);
        Cut(mistakes[0],0x8026ae,0,.24f,0,.48f,.48f,.3f);
        var bowl = meals[1];
        Cut(bowl,Paper,0,.18f,0,.69f,.35f,.12f,0,true);
        Cut(bowl,0xe74732,0,.18f,.04f,.62f,.3f,.1f,0,true);
        Cut(bowl,Paper,0,.32f,.02f,.7f,.08f,.16f);
        strands = Group(bowl,"Noodles",0,.34f,0);
        for (int j=-2;j<=2;j++)
            Cut(strands,0xffb020,j*.058f,.5f,0,.043f,1);
        Cut(strands,DarkInk,.13f,1,.06f,.59f,.042f);
        Cut(mistakes[1],DarkInk,0,.23f,0,.68f,.41f,.14f,0,true);
        for(int j=-1;j<=1;j++)
            Cut(mistakes[1],0x714121,j*.14f,.42f,0,.07f,.3f,.05f,j*25);
        var tea = meals[2];
        Cut(tea,Paper,0,.26f,0,.39f,.51f,.12f);
        Cut(tea,0xd79255,0,.26f,.06f,.34f,.46f);
        Cut(tea,0xe54869,.08f,.59f,0,.06f,.28f,.05f,-12);
        Cut(tea,Paper,0,.51f,0,.46f,.07f,.15f);
        for(int j=0;j<7;j++)
        {
            Cut(tea,DarkInk,(j%4)*.077f-.114f+(j/4)*.03f,.09f+(j/4)*.074f,.1f,.062f,.062f,.02f,0,true);
            Cut(mistakes[2],j%2==0 ? Paper : 0xfcd191,Mathf.Sin(j*2f)*.17f,.19f+j*.07f,.02f*j,.24f,.24f,.05f,0,true);
        }
        for(int j=0;j<steam.Length;j++)
        {
            steam[j]=Cut(transform,j%3==0 ? Paper : -1,0,0,0,.1f,.1f,.03f,0,true);
            steam[j].gameObject.SetActive(false);
        }
    }

    int HitStation(Ray ray)
    {
        for(int i=0;i<3;i++)
            if(stations[i].Raycast(ray,out _,20)) return i+1;
        return 0;
    }

    void ServeArt() { flying=dishIndex; flight=0; }
    void FailArt() { spoiled=dishIndex; cleaning=CafeteriaOrderData.ClearDelay; }
    void WinArt() { burst=1.8f; }

    void TickArt(float dt,float dx)
    {
        bool professor=!game.Tutorial && game.Served>=10;
        lamp.gameObject.SetActive(professor);
        for(int i=0;i<5;i++)
        {
            int slot = -1;
            if (game.Tutorial || professor) slot = 0;
            else for (int j=0; j<game.Queue.Count; j++)
                if ((game.Queue.CustomerId(j)-1)%4 == i) slot=j;
            bool visible= !game.Won && (game.Tutorial ? i==0 : (professor==(i==4) && slot>=0 && slot<game.Queue.Count));
            guests[i].gameObject.SetActive(visible);
            if(!visible) continue;
            float slide=game.Tutorial ? 0 : game.Queue.Slide(slot);
            guests[i].localPosition=new Vector3(-.7f-.75f*slot-.75f*slide,0,.9f-.55f*slot-.55f*slide);
        }
        var cook=game.Cook;
        if(game.Order.HasValue) dishIndex=(int)game.Order.Value.Kind;
        if(cook.Active && cook.Count>previousHits) bounce=.18f;
        previousHits=cook.Active ? cook.Count : 0;
        bounce=Mathf.Max(0,bounce-dt);
        float squash=.24f*Mathf.Sin(bounce*Mathf.PI/.18f);
        lean=Mathf.Lerp(lean,cook.Active && dishIndex==2 ? Mathf.Clamp(-dx,-22,22) : 0,1-Mathf.Exp(-20*dt));
        strands.localScale=new Vector3(1,.11f+(cook.Active && dishIndex==1 ? cook.Progress*.49f : 0),1);
        if((cleaning-=dt)<=0) spoiled=-1;
        if((flight+=dt/.42f)>=1) flying=-1;
        for(int i=0;i<3;i++)
        {
            mistakes[i].gameObject.SetActive(i==spoiled);
            var t=meals[i];
            t.gameObject.SetActive(i!=spoiled);
            t.localPosition=DishOrigin(i);
            t.localRotation=Quaternion.Euler(0,0,i==2 ? lean : 0);
            t.localScale=i==0 ? new Vector3(1+squash,1-squash,1) : Vector3.one;
            if(i!=flying) continue;
            t.localPosition=Vector3.Lerp(DishOrigin(i),new Vector3(-.7f,1,.98f),flight)
                + Vector3.up*(2*flight*(1-flight));
            t.localScale*=1-.6f*flight;
        }
        burst=Mathf.Max(0,burst-dt);
        for(int j=0;j<steam.Length;j++)
        {
            var t=steam[j];
            t.gameObject.SetActive(burst>0);
            if(burst<=0) continue;
            float f=1-burst/1.8f;
            t.localPosition=new Vector3(Mathf.Sin(j*2.4f)*(1+1.3f*f),1+f*(2+j%6*.45f),2+.33f*Mathf.Cos(j));
            t.localScale=new Vector3(.18f,.025f,.2f)*Mathf.Sin(Mathf.PI*f);
        }
    }

    void DisposeArt()
    {
        foreach(var ink in inks.Values) Destroy(ink);
        inks.Clear();
    }
}
