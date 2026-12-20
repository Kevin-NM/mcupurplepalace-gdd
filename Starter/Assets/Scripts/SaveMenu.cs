using System.IO;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class DisplaySettingsMenu
{
    readonly SaveData[] slots=new SaveData[6];
    bool browsing,saving;
    int confirm=-1;
    string feedback="";
    bool Outdoors=>PlayerContext.Zone==PalaceId.None && CampusZoneRegistry.Instance;

    void ReleaseSlots()
    {
        foreach(var data in slots)
            if (data!=null && data.thumbnail) Destroy(data.thumbnail);
    }

    void Browse(bool save)
    {
        ReleaseSlots();
        for(int i=0;i<slots.Length;i++) slots[i]=SaveData.Read(i);
        saving=save;
        browsing=true;
        confirm=-1;
        focus=save?1:0;
        feedback=save?"選擇手動存檔欄位":"選擇校園紀錄";
    }

    void BrowseInput(Keyboard k)
    {
        if (k.escapeKey.wasPressedThisFrame)
        {
            if (confirm>=0) { confirm=-1; feedback="已取消"; }
            else { browsing=false; focus=0; ReleaseSlots(); }
            return;
        }
        int old=focus;
        if (k.leftArrowKey.wasPressedThisFrame) focus=(focus+6)%7;
        if (k.rightArrowKey.wasPressedThisFrame) focus=(focus+1)%7;
        if (k.downArrowKey.wasPressedThisFrame) focus=focus==6?0:Mathf.Min(6,focus+3);
        if (k.upArrowKey.wasPressedThisFrame) focus=focus<3?6:focus-3;
        if (old!=focus) confirm=-1;
        activate=k.enterKey.wasPressedThisFrame;
    }

    void Choose(int slot)
    {
        if (saving && slot==0) { feedback="自動存檔由通關時更新"; return; }
        if (!saving && slots[slot]==null) { feedback="沒有可讀取的紀錄"; return; }
        if (confirm!=slot && (saving?File.Exists(SaveData.FileName(slot)):!title))
        {
            confirm=slot;
            feedback=saving?"再次選取以覆寫此紀錄":"再次選取以讀檔，未儲存的進度會消失";
            return;
        }
        confirm=-1;
        if (saving)
        {
            if (!SaveData.Write(slot,CampusZoneRegistry.Instance)) { feedback="儲存失敗，請檢查磁碟空間"; return; }
            Browse(true);
            focus=slot;
            feedback=$"已儲存至  {slot:00}";
        }
        else
        {
            CampusZoneRegistry.Instance.Restore(slots[slot]);
            browsing=false;
            ReleaseSlots();
            Close();
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
    }

    void Album(float x,float y)
    {
        Fill(new Rect(0,0,x*2,y*2),Ink);
        Text(new Rect(x-430,y-257,860,42),saving?"校園手帳    /    儲存進度":"校園手帳    /    讀取進度",28,Paper,true);
        for(int i=0;i<slots.Length;i++)
        {
            var data=slots[i];
            float left=x-424+286*(i%3), top=y-205+201*(i/3);
            var card=new Rect(left,top,274,190);
            Fill(card,focus==i?Gold:Teal);
            Fill(new Rect(left+3,top+3,268,184),Ink);
            var picture=new Rect(left+7,top+6,260,114);
            Fill(picture,Shade);
            if (data!=null && data.thumbnail) GUI.DrawTexture(picture,data.thumbnail,ScaleMode.ScaleAndCrop);
            else Text(picture,File.Exists(SaveData.FileName(i))?"無法讀取":"空白紀錄",17,Mint);
            string name=i==0?"AUTO":$"{i:00}";
            if (data!=null)
            {
                name+="   "+data.area+"   "+data.count+"/17";
                Text(new Rect(left,top+119,274,23),data.timestamp,15,Paper);
            }
            if (Button(i,new Rect(left+7,top+143,256,37),confirm==i?"再次確認":name,confirm==i))
            { Choose(i); return; }
            var mouse=Mouse.current;
            if (mouse!=null && mouse.leftButton.wasPressedThisFrame)
            {
                var pos=mouse.position.ReadValue();
                if (card.Contains(new Vector2(pos.x,Screen.height-pos.y)/GUI.matrix.m00)) { Choose(i); return; }
            }
        }
        Text(new Rect(x-428,y+205,644,43),feedback,18,Gold);
        if (Button(6,new Rect(x+245,y+205,175,40),"返回   Esc"))
        { browsing=false; focus=0; ReleaseSlots(); }
    }
}
