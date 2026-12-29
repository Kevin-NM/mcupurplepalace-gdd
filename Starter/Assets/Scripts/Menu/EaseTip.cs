using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 連輸幾次之後，小熊從上面探頭說可以打開「輕鬆玩」。一趟只說一次。
internal sealed class EaseTip : MonoBehaviour
{
    const float Life=7.5f; MenuPaper paper; RectTransform card; Image bear; float age;
    internal static void Show() { if(MenuPaper.Font) new GameObject("Ease tip").AddComponent<EaseTip>(); }
    void Awake()
    {
        paper=new MenuPaper("Ease tip",795); card=paper.Group(null,"Card",default,new(640,96)); card.anchorMin=card.anchorMax=new(.5f,1); card.localScale=Vector3.one*Thumbs.Pick(1,1.15f);
        paper.Box(card,new(4,-7),new(640,96),new Color(.06f,.02f,.13f,.4f)); paper.Box(card,Vector2.zero,new(640,96),MenuPaper.Ink); paper.Box(card,Vector2.zero,new(630,86),MenuPaper.Cream); bear=paper.Box(card,new(-262,14),new(124,124),Color.white,"LibDrillCoachHappy");
        paper.Text(card,"這裡有點難，沒關係！",new(44,18),new(500,34),24,MenuPaper.Ink); paper.Text(card,Thumbs.Say("按 Esc，把「輕鬆玩」打開，就不會失敗了","點左上角的「II」，把「輕鬆玩」打開，就不會失敗了"),new(44,-16),new(500,30),19,new Color32(91,68,120,255)); Place();
    }
    void Place() { float a=Mathf.Clamp01(age/.35f)-1, up=1-(1+2.7f*a*a*a+1.7f*a*a); if(age>Life-.3f) up=(age-Life+.3f)/.3f; card.anchoredPosition=new(0,-66-Thumbs.Edge.w+190*up); bear.rectTransform.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(age*5)); }
    void Update() { if(LevelPause.Frozen) { if(age>1) age=Mathf.Max(age,Life-.3f); return; } age+=Mathf.Min(Time.unscaledDeltaTime,.05f); if(age>=Life || CampusZoneRegistry.Instance && !CampusZoneRegistry.Instance.InChallenge) { Destroy(gameObject); return; } Place(); }
    void OnDestroy() => paper?.Release();
}
