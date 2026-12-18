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

    public bool CanClick => isActiveAndEnabled && !locked && !open && !PlayerContext.PanelOpen &&
        PlayerContext.Zone == PalaceId.Dining &&
        Vector3.Distance(PlayerContext.HeadPosition, transform.TransformPoint(0,1,2.1f)) <= Order.Distance;

    void Start()
    {
        game = GetComponent<FoodPalaceManager>();
        view = Camera.main;
        screen = GameObject.Find("UI_Screen")?.GetComponent<Canvas>();
        music = new DiningMusic(gameObject);
        BuildArt();
        BuildHud();
        game.Delivered += Deliver;
        game.Mistake += Mistake;
        game.Wrong += Wrong;
        TickArt(0,0);
    }

    void Deliver()
    {
        ServeArt();
        music.Serve();
        cheer=.72f;
        feedback.text=dishIndex==2 ? "啵！搖好啦" : dishIndex==0 ? "捏得漂亮！" : "好香啊！";
    }
    void Wrong() => music.Fail();
    void Mistake(string reason)
    {
        FailArt();
        Wrong();
        feedback.text = "哎呀！";
        cheer=.5f;
    }
    void TextKey(char c) { if (Application.isFocused) typed = char.ToLowerInvariant(c); }

    public void OnClick(Vector3 point)
    {
        if (!CanClick) return;
        open = PlayerContext.PanelOpen = true;
        PlayerContext.Teleport(transform.TransformPoint(.9f,.05f,.6f),transform.eulerAngles.y);
        if (!game.Lost) music.Open();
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
        scenery.gameObject.SetActive(false);
        hud.enabled = false;
    }

    public void Lock()
    {
        locked = true;
        if (!open) return;
        if (game.Served < Order.Target) { Restore(); return; }
        finale = Order.Finale;
        WinArt();
        music.Win();
    }

    void Restore()
    {
        if (!open) return;
        if (view) view.transform.SetLocalPositionAndRotation(home, rotation);
        if (screen) screen.enabled = wasEnabled;
        if (hud) hud.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        scenery.gameObject.SetActive(false);
        music.Close();
        open = leaving = PlayerContext.PanelOpen = false;
        travel = 0;
        game.Pause();
    }

    void OnDisable()
    {
        Restore();
        if (entrance) entrance.transform.parent.gameObject.SetActive(false);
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
        if (entrance) Destroy(entrance.transform.parent.gameObject);
        if (hud) Destroy(hud.gameObject);
        if (circle) { Destroy(circle.texture); Destroy(circle); }
        if (font) Destroy(font);
        music?.Dispose();
    }

    void LateUpdate()
    {
        if (!locked && game.Won) Lock();
        bool hint = !open && !locked && PlayerContext.Zone==PalaceId.Dining;
        entrance.transform.parent.gameObject.SetActive(hint);
        if (hint) entrance.text = CanClick ? "按 E 或點櫃檯開始料理" : "三秒快廚    走近櫃檯";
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
        if (!hud.enabled) scenery.gameObject.SetActive(true);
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
            {
                game.Retry();
                music.Open();
            }
            else { DrawHud(); return; }
        }
        else
        {
            if (input.down) input.station = HitStation(view.ScreenPointToRay(mouse.position.ReadValue()));
            for (int i=0; i<3; i++)
                if (key == '1'+i || keys?[(Key)((int)Key.Digit1+i)].wasPressedThisFrame == true)
                    input.station = i+1;
            bool cooking=game.Cook.Active;
            game.Tick(dt,input);
            if (!cooking && game.Cook.Active) music.Select();
            if (game.Lost) music.Lose();
            if (game.Won) Lock();
        }
        cheer = Mathf.Max(0,cheer-dt);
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
        Style(bg,ink);
        var text = new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var r = text.rectTransform;
        r.SetParent(bg.transform,false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.sizeDelta = Vector2.zero;
        text.font = font;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        return text;
    }

    // 九宮格伸縮的圓角貼紙，保留紙白邊與印刷陰影。
    Sprite MakeTrim()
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

    void Style(Image bg,Color color)
    {
        bg.sprite = trim;
        bg.type = Image.Type.Sliced;
        bg.color = color;
        var rim = bg.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color32(255,247,218,255);
        rim.effectDistance = new Vector2(2.5f,2.5f);
        var shadow = bg.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(67,24,39,130);
        shadow.effectDistance = new Vector2(0,-5);
    }

    void FinishHud()
    {
        top.transform.parent.GetComponent<Image>().color = new Color32(188,55,39,255);
        var placard=board.transform.parent;
        placard.localRotation=Quaternion.Euler(0,0,3);
        placard.GetComponent<Image>().color=new Color32(27,99,88,255);
        Color[] dyes={new Color32(0,126,111,255),new Color32(204,65,34,255),new Color32(117,63,162,255)};
        for(int i=0;i<3;i++)
        {
            Transform sticker=labels[i].transform.parent;
            sticker.GetComponent<Image>().color=dyes[i];
            sticker.localRotation=Quaternion.Euler(0,0,2*(1-i));
        }
        var cream=new Color32(255,242,204,255);
        tip.transform.parent.GetComponent<Image>().color=cream;
        tip.color=ink;
        chef=Panel(0,.57f,106,106,Color.white,tip.transform.parent);
        chef.sprite=people[5];
        entrance=Label(.5f,.9f,480,62,26);
        if (screen) entrance.transform.parent.SetParent(screen.transform,false);
        entrance.transform.parent.gameObject.SetActive(false);
        entrance.transform.parent.GetComponent<Image>().color = new Color32(178,58,31,255);
        feedback=Label(.31f,.695f,246,62,29);
        feedback.transform.parent.GetComponent<Image>().color=new Color32(224,69,42,255);
        feedback.transform.parent.localRotation=Quaternion.Euler(0,0,7);
        feedback.transform.parent.gameObject.SetActive(false);
        for(int i=0;i<confetti.Length;i++)
        {
            var piece=Panel(.5f,.5f,12,24,i%4==3 ? gold : dyes[i%3]);
            confetti[i]=piece;
            piece.gameObject.SetActive(false);
        }
        victory=Label(.5f,.60f,546,108,54);
        victory.text="完美出餐！";
        victory.transform.parent.GetComponent<Image>().color=new Color32(210,57,34,255);
        victory.transform.parent.gameObject.SetActive(false);
    }

    void AnimateHud()
    {
        victory.transform.parent.gameObject.SetActive(game.Won);
        if(game.Won)
        {
            float f=1-finale/Order.Finale;
            victory.transform.parent.localScale=Vector3.one*Mathf.Min(1,10*f)*(1+.08f*Mathf.Sin(f*18));
            victory.transform.parent.localRotation=Quaternion.Euler(0,0,5);
            for(int i=0;i<confetti.Length;i++)
            {
                var piece=confetti[i];
                piece.gameObject.SetActive(true);
                float x=(i%2==0 ? 1 : -1)*(.1f+(i%11)*.045f);
                float y=.3f+f*(2.4f+i%7*.21f)-3.3f*f*f;
                var r=piece.rectTransform;
                r.anchorMin=r.anchorMax=new Vector2(.5f+x*f*1.7f,y);
                r.localRotation=Quaternion.Euler(0,0,i*41+f*425);
            }
        }
        var point = feedback.transform.parent;
        point.gameObject.SetActive(cheer>0 && !game.Lost && !game.Won);
        if (cheer>0) point.localScale=Vector3.one*(1+.13f*Mathf.Sin(cheer*15));
        chef.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*5)*6);
        for(int i=0;i<3;i++)
        {
            bool highlight=game.Order.HasValue && i==(int)game.Order.Value.Kind &&
                (game.Tutorial || game.Flash>0 || game.Cook.Active);
            labels[i].transform.parent.localScale=Vector3.one*(highlight ? 1.08f+.04f*Mathf.Sin(clock*9) : 1);
        }
    }

    void BuildHud()
    {
        trim = MakeTrim();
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
        pointer = Panel(.5f,.30f,12,32,gold);
        for(int i=-1;i<=1;i+=2)
        {
            var fin=Panel(.5f,0,11,24,gold,pointer.transform).rectTransform;
            fin.anchoredPosition=new Vector2(7*i,3);
            fin.localRotation=Quaternion.Euler(0,0,-45*i);
        }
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
        FinishHud();
        retry = retryLabel.transform.parent.GetComponent<Image>();
    }

    void DrawHud()
    {
        AnimateHud();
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
            icons[i].sprite=food[(int)d.Kind];
            icons[i].color=Color.white;
            icons[i].rectTransform.sizeDelta=new Vector2(44,44);
            icons[i].rectTransform.anchoredPosition=new Vector2(0,14);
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

    // 圖集依左至右、上至下切片，UI 和場景共用相同的紙卡。
    readonly Sprite[] people = new Sprite[6], food = new Sprite[6];
    Sprite windowPrint, shelves, trim;
    Transform scenery;
    DiningMusic music;
    float cheer;
    TMP_Text feedback;
    Image chef;
    TMP_Text entrance, victory;
    readonly Image[] confetti = new Image[42];

    static void Slice(string resource, Sprite[] deck, int seam)
    {
        var atlas = Resources.Load<Texture2D>(resource);
        int width = atlas.width / 3;
        int split = Mathf.RoundToInt(atlas.height * seam / 1024f);
        for (int i = 0; i < deck.Length; i++)
        {
            int row = i / 3;
            var rect = new Rect(i%3 * width+1, row==0 ? atlas.height-split+1 : 1,
                width-2, (row==0 ? split : atlas.height-split)-2);
            deck[i] = Sprite.Create(atlas, rect, Vector2.one*.5f, width, 0, SpriteMeshType.FullRect);
        }
    }

    Transform Print(Transform parent, Sprite art, Vector3 at, float width, float height, float yaw=180)
    {
        Transform t = Group(parent,art.texture.name,at.x,at.y,at.z);
        var sr = t.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = art;
        t.localScale = new Vector3(width/art.bounds.size.x,height/art.bounds.size.y,1);
        t.localRotation = Quaternion.Euler(0,yaw,0);
        return t;
    }

    void Decorate()
    {
        Slice("KitchenGuests",people,512);
        Slice("KitchenMenu",food,496);
        var mural = Resources.Load<Texture2D>("KitchenWindows");
        windowPrint = Sprite.Create(mural,new Rect(0,0,mural.width,mural.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        var rack = Resources.Load<Texture2D>("KitchenShelves");
        shelves = Sprite.Create(rack,new Rect(0,0,rack.width,rack.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        Print(transform,windowPrint,new Vector3(0,2,5.28f),9.75f,4,0);
        foreach (int side in new[]{-1,1})
            Print(transform,shelves,new Vector3(4.38f*side,2,0),11.65f,4,90*side);
        // 料理視角才展開後景，探索時完整露出原出口。
        scenery = Print(transform,windowPrint,new Vector3(0,2,-4.73f),9.3f,4);
        scenery.gameObject.SetActive(false);
        for(int z=0;z<12;z++)
            for(int x=0;x<10;x++)
                Cut(transform,(x+z)%2==0 ? 0xffcb88 : 0xffe5b1,x-4.5f,.008f,z-5.5f,.996f,.014f,.996f);

        for(int i=0;i<guests.Length;i++)
        {
            var guest = Group(transform,i==4 ? "Professor" : "Student",0,0,0);
            guests[i]=guest;
            Print(guest,people[i],new Vector3(0,.91f,0),1.34f,1.76f);
            guest.gameObject.SetActive(false);
        }
    }

    Vector3 DishOrigin(int i) => new Vector3(1.4f*(1-i),1.04f,2.1f);

    void BuildArt()
    {
        Decorate();
        Cut(transform,0xcb6530,0,.46f,2.1f,4.05f,.92f,.67f);
        Cut(transform,Paper,0,.92f,2.1f,4.18f,.09f,.76f);
        for (int j=-9;j<=9;j++)
        {
            int tint = j%2==0 ? 0xff6040 : 0xffdf99;
            Cut(transform,tint,j*.21f,.51f,1.75f,.21f,.7f);
            Cut(transform,tint,j*.21f,.72f,2.451f,.21f,.34f);
            Cut(transform,tint,j*.21f,.55f,2.457f,.21f,.21f,.04f,0,true);
        }
        Print(transform,people[5],new Vector3(0,.5f,1.70f),.79f,.79f,0);
        lamp = Cut(transform,-1,0,.89f,2.45f,4,.08f);
        lamp.gameObject.SetActive(false);
        int[] colors = {0x23bf99,0xff6346,0x9760d9};
        for (int i=0;i<3;i++)
        {
            var origin = DishOrigin(i);
            var tray = Group(transform,"Tray",origin.x,.99f,2.1f);
            Cut(tray,Paper,0,0,0,1.17f,.06f,.73f);
            Cut(tray,colors[i],0,.02f,0,1.1f,.06f,.68f);
            for(int j=-5;j<=5;j++)
                Cut(tray,Paper,j*.094f,.052f,.30f,.05f,.006f,.015f);
            var shade = Cut(tray,0x723938,0,.055f,0,.63f,.18f,.004f,0,true);
            shade.localRotation=Quaternion.identity;
            var zone = tray.gameObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = new Vector3(0,.29f,0);
            zone.size = new Vector3(1.16f,.74f,.72f);
            stations[i] = zone;
            meals[i] = Group(transform,"Dish",origin.x,origin.y,origin.z);
            mistakes[i] = Group(transform,"Spoiled",origin.x,origin.y,origin.z);
            float size = i==2 ? .83f : .74f;
            Print(meals[i],food[i],new Vector3(0,size*.46f,0),size,size);
            Print(mistakes[i],food[i+3],new Vector3(0,.37f,0),.8f,.8f);
            mistakes[i].gameObject.SetActive(false);
        }
        strands = Group(meals[1],"Noodles",0,.46f,.08f);
        for (int j=-2;j<=2;j++)
            Cut(strands,0xffc134,j*.044f,.5f,0,.033f,1);
        Cut(strands,DarkInk,.13f,1,.06f,.59f,.042f);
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
            float phase=clock*4+i;
            float hop=slot==0 && cheer>0 ? .12f*Mathf.Abs(Mathf.Sin(cheer*10)) : 0;
            guests[i].localPosition=new Vector3(-.83f-.99f*slot-.56f*slide,hop,.9f-.33f*slot-.55f*slide);
            guests[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(phase)*(spoiled>=0 ? 8 : 2));
            guests[i].localScale=new Vector3(1,1+.018f*Mathf.Sin(phase*2),1);
        }
        var cook=game.Cook;
        if(game.Order.HasValue) dishIndex=(int)game.Order.Value.Kind;
        if(cook.Active && cook.Count>previousHits) bounce=.18f;
        previousHits=cook.Active ? cook.Count : 0;
        bounce=Mathf.Max(0,bounce-dt);
        float squash=.24f*Mathf.Sin(bounce*Mathf.PI/.18f);
        lean=Mathf.Lerp(lean,cook.Active && dishIndex==2 ? Mathf.Clamp(-dx,-22,22) : 0,1-Mathf.Exp(-20*dt));
        strands.gameObject.SetActive(cook.Active && dishIndex==1 && cook.Progress>0);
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
        foreach(var sprite in people) if(sprite) Destroy(sprite);
        foreach(var sprite in food) if(sprite) Destroy(sprite);
        if(windowPrint) Destroy(windowPrint);
        if(shelves) Destroy(shelves);
        if(trim) { Destroy(trim.texture); Destroy(trim); }
        foreach(var ink in inks.Values) Destroy(ink);
        inks.Clear();
    }
}
