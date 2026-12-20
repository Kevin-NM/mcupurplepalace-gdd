using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame : MonoBehaviour
{
    public event Action OnLevelCleared, OnLevelExited;
    public TMP_FontAsset font;
    Action<bool> callback;
    // Tile coordinates start at the top left. Art and traversal share this grid.
    static readonly string[] Map={
        "#####################",
        "#....##.......##....#",
        "#..P.##...H...##..O.#",
        "#....##...G...##....#",
        "###V######L######D###",
        "#~~V~~~~~~L~~~~~~:..#",
        "#~~V~~~~~.B.~~~~~:..#",
        "#..:~~~~~...~~~~~:..#",
        "#..:~~~~~~~~~~~~~:..#",
        "#..::::::::::::::::.#",
        "#..A......:......:..#",
        "#...........T.......#",
        "#####################",
    };
    const string Flowers="PBOG";
    static readonly string[] Seasons={"春","夏","秋","冬"};
    static readonly int[] Accent={0xff99af,0x72e6a7,0xffaa55,0x97deff};
    static readonly Vector2Int StartTile=new(10,9);
    readonly bool[] found=new bool[4];
    readonly AudioClip[] sounds=new AudioClip[5];
    AudioSource speaker;
    int season, count, facing;
    Vector2Int tile, safe;
    Vector2 position;
    float nextStep, finishAt, toastUntil, changed;
    string toast;
    bool running, opened, ownsFont;
    TMP_Text hint, progress, seasonText;
    Camera eye;

    char Cell(int col,int row)=>col<0 || col>=21 || row<0 || row>=13 ? '#' : Map[row][col];
    char At(Vector2Int p)=>Cell(p.x,p.y);
    bool Walkable(char c)=>c switch {
        '#' or 'H'=>false, 'V'=>season==0, 'L'=>season==1, '~'=>season==3,
        'D'=>opened, _=>true
    };

    public void Begin(Action<bool> finish)
    {
        callback=finish;
        StartLevel();
    }

    public void StartLevel()
    {
        if(eye) return;
        var cam=new GameObject("四季畫板");
        cam.transform.SetParent(transform,false);
        eye=cam.AddComponent<Camera>();
        eye.orthographic=true;
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=new Color32(19,29,48,255);
        eye.cullingMask=1<<5;
        eye.farClipPlane=5;
        transform.position=new Vector3(2400,200,0);
        speaker=gameObject.AddComponent<AudioSource>();
        int[] pitch={523,659,587,440,784};
        for(int i=0;i<5;i++)
            sounds[i]=PaperChime.Make("Garden",.45f,false,pitch[i],pitch[i]*5/4,pitch[i]*3/2);
        BuildScreen();
        running=true;
        RetryLevel();
    }

    public void RetryLevel()
    {
        if(!running || finishAt>0) return;
        tile=safe=StartTile;
        position=tile;
        facing=0;
        nextStep=0;
        Switch(0);
    }

    void Tell(string text)
    {
        toast=text;
        toastUntil=Time.time+1.35f;
    }

    void Switch(int next)
    {
        season=next;
        changed=Time.time;
        toastUntil=0;
        if(!Walkable(At(tile)))
        {
            tile=safe;
            position=tile;
            Tell("腳下的路消失了，已回到安全處");
        }
        speaker.PlayOneShot(sounds[next]);
        DrawBase();
        Collect();
    }

    void Collect()
    {
        char c=At(tile);
        if(c=='A' && !opened && season==2)
        {
            opened=true;
            Tell("落葉散開，東門解封！");
            speaker.PlayOneShot(sounds[4]);
        }
        int i=Flowers.IndexOf(c);
        if(i>=0 && !found[i])
        {
            found[i]=true;
            count++;
            speaker.PlayOneShot(sounds[4]);
            toastUntil=0;
        }
        if(c=='T' && count==4)
        {
            finishAt=Time.time+2;
            speaker.PlayOneShot(sounds[4]);
        }
    }

    void Walk(Keyboard k)
    {
        var dir=Vector2Int.zero;
        if(k.wKey.isPressed || k.upArrowKey.isPressed) dir=Vector2Int.down;
        else if(k.sKey.isPressed || k.downArrowKey.isPressed) dir=Vector2Int.up;
        else if(k.aKey.isPressed || k.leftArrowKey.isPressed) dir=Vector2Int.left;
        else if(k.dKey.isPressed || k.rightArrowKey.isPressed) dir=Vector2Int.right;
        if(dir==Vector2Int.zero) { nextStep=0; return; }
        if(Time.time<nextStep || position!=(Vector2)tile) return;
        facing=dir.x<0?1:dir.x>0?2:dir.y<0?3:0;
        char c=At(tile+dir);
        if(!Walkable(c))
        {
            if(c!='#' && c!='H') Tell(c switch {
                'D'=>"西岸的落葉下藏著開關", 'L'=>"夏天，荷葉會連成橋",
                'V'=>"春天，藤蔓會伸過河道", _=>"冬天，湖面才會結冰"});
            return;
        }
        tile+=dir;
        if(c!='V' && c!='L' && c!='~') safe=tile;
        nextStep=Time.time+.145f;
        toastUntil=0;
    }

    string Hint()
    {
        if(finishAt>0) return "四季花開　・　明園已淨化";
        if(Time.time<toastUntil) return toast;
        if(count==4) return "按 R 回岸，走到右下方的金色祭壇";
        if(tile.y<4)
        {
            if(tile.x<6) return found[0] ? "按 1 讓春藤生長，沿橋回到南岸" : "採下西北角的粉花";
            if(tile.x>14) return found[2] ? "沿東門往下走，回到南岸" : "採下東北角的橘花";
            return found[3] ? "按 2 搭荷葉回小島，再按 4 走冰面" : "採下涼亭前的綠花";
        }
        if(At(tile)=='L') return found[3] ? "沿荷葉往下，回到湖心小島" : "沿荷葉往上走，採涼亭前的綠花";
        if(tile.y>=6 && tile.y<=7 && tile.x>=9 && tile.x<=11)
        {
            if(!found[1]) return "採下湖心小島上的藍花";
            return found[3] ? "按 4 凍結湖面，走回南岸" : "按 2 轉到夏天，沿荷葉向北走";
        }
        if(At(tile)=='A' && !opened) return "按 3 轉到秋天，吹散落葉打開東門";
        if(!found[0]) return "按 1 讓春藤生長，沿左側綠橋往上走";
        if(!found[1]) return "按 4 轉到冬天，踏冰走到湖心小島";
        if(!found[3]) return "冬天先到湖心，再轉夏天開荷葉";
        if(!opened) return "西南角的落葉堆，等著一陣秋風";
        return "東門已開，往右上方找橘花";
    }

    void Update()
    {
        if(!running) return;
        var k=Keyboard.current;
        if(finishAt>0)
        {
            if(Time.time>=finishAt) { Complete(true); return; }
        }
        else if(k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame) { ExitLevel(); return; }
            if(k.rKey.wasPressedThisFrame) RetryLevel();
            float wheel=Mouse.current?.scroll.ReadValue().y ?? 0;
            int next=k.spaceKey.wasPressedThisFrame ? (season+1)%4 :
                k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:
                k.digit3Key.wasPressedThisFrame?2:k.digit4Key.wasPressedThisFrame?3:
                (season+(wheel>0?1:wheel<0?3:0))%4;
            if(next!=season) Switch(next);
            Walk(k);
        }
        bool walking=position!=(Vector2)tile;
        position=Vector2.MoveTowards(position,tile,Time.deltaTime*9);
        if(walking && position==(Vector2)tile) Collect();
        DrawFrame(walking);
    }

    public void ExitLevel()=>Complete(false);
    void Complete(bool success)
    {
        if(!running) return;
        running=false;
        if(success) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        callback?.Invoke(success);
    }

    void OnDestroy()
    {
        foreach(var clip in sounds) if(clip) Destroy(clip);
        if(ownsFont && font) Destroy(font);
        if(screen) Destroy(screen);
    }
}
}
