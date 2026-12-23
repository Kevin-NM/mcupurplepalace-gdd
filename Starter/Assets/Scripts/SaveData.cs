using System;
using System.IO;
using UnityEngine;
using MingChuan.CampusCore;

[Serializable]
public sealed class SaveData
{
    public int version, mask, count;
    public int court;   // 第 10 關演完幾章，舊存檔沒有這一欄就是 0
    public Album.Entry[] album;   // 校園紀念冊，舊存檔沒有這一欄，過關章從 mask 補
    public Vector3 position;
    public float yaw;
    public string timestamp, area, preview;
    [NonSerialized] public Texture2D thumbnail;
    public static string DirectoryPath=>Path.Combine(Application.persistentDataPath,"SaveData");
    public static string FileName(int slot)=>Path.Combine(DirectoryPath,slot==0?"auto.json":$"slot-{slot:00}.json");

    static string Snapshot()
    {
        var cam=Camera.main;
        if (!cam) return "";
        var previous=RenderTexture.active;
        var original=cam.targetTexture;
        var buffer=RenderTexture.GetTemporary(320,180,24);
        var photo=new Texture2D(320,180,TextureFormat.RGB24,false);
        try
        {
            cam.targetTexture=buffer;
            cam.Render();
            RenderTexture.active=buffer;
            photo.ReadPixels(new Rect(0,0,320,180),0,0);
            return Convert.ToBase64String(photo.EncodeToJPG(78));
        }
        finally
        {
            cam.targetTexture=original;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(buffer);
            UnityEngine.Object.Destroy(photo);
        }
    }

    public static bool Write(int slot, CampusZoneRegistry registry)
    {
        var player=PlayerContext.Root;
        if (!player || !registry) return false;
        try
        {
            var data=new SaveData { version=2, position=player.position, yaw=player.eulerAngles.y,
                timestamp=DateTime.Now.ToString("yyyy/MM/dd  HH:mm"), count=registry.GetPurifiedCount(), court=MingChuan.Level10_Society.CourtProgress.Done, album=Album.Save() };
            float distance=float.MaxValue;
            foreach(var z in registry.zones)
            {
                if (z.state==ZoneState.Purified) data.mask|=1<<(int)z.id;
                float d=Mathf.Min(Vector2.Distance(z.location,new(player.position.x,player.position.z)),Vector3.Distance(z.spawn,player.position));
                if (d>=distance) continue;
                distance=d;
                data.area=z.name;
            }
            try { data.preview=Snapshot(); }
            catch(Exception e) { Debug.LogWarning("存檔縮圖失敗 "+e.Message); }
            Directory.CreateDirectory(DirectoryPath);
            string path=FileName(slot);
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(path+".tmp",path,null);
            else File.Move(path+".tmp",path);
            return true;
        }
        catch(Exception e) { Debug.LogWarning("存檔失敗 "+e.Message); return false; }
    }

    public static SaveData Read(int slot)
    {
        string path=FileName(slot);
        if (!File.Exists(path)) return null;
        try
        {
            var data=JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data==null || data.version is <1 or >2 || !(data.position.sqrMagnitude<62500) ||
                !(Mathf.Abs(data.yaw)<=360) || data.count<0 || data.count>17) return null;
            if (!string.IsNullOrEmpty(data.preview))
            {
                var bytes=Convert.FromBase64String(data.preview);
                data.thumbnail=new Texture2D(2,2);
                data.thumbnail.LoadImage(bytes);
            }
            return data;
        }
        catch(Exception e) { Debug.LogWarning("讀檔失敗 "+e.Message); return null; }
    }
}
