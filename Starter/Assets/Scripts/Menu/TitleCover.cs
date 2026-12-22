using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

/// 會動的封面：直接站在校門口拍。紫霧、天色和來拍合照的朋友都照最近一份存檔的淨化紀錄，不碰目前的遊戲進度。
internal sealed class TitleCover : MonoBehaviour
{
    // 合照站位（x、離地高度、z）。名單照 CampusCast.Roster；沒有指定站位的新角色會自動補進後排空位。
    static readonly Dictionary<ZoneId,V> Spots=new()
    {
        [ZoneId.Info]=new(-3.7f,0,-9.0f), [ZoneId.Design]=new(.5f,0,-9.8f), [ZoneId.Dining]=new(-2.2f,0,-7.9f), [ZoneId.Soccer]=new(2.3f,0,-5.6f),
        [ZoneId.Gym]=new(-5.3f,0,-8.3f), [ZoneId.Library]=new(-5.0f,4.28f,-2.6f), [ZoneId.Tourism]=new(.85f,0,-6.9f), [ZoneId.Technology]=new(2.7f,0,-7.6f),
        [ZoneId.Network]=new(1.0f,2.7f,-4.6f), [ZoneId.Society]=new(-1.45f,0,-6.0f), [ZoneId.Teaching]=new(-3.5f,0,-6.2f), [ZoneId.Dorm]=new(-2.4f,1.7f,-4.6f),
        [ZoneId.Housing]=new(1.95f,0,-8.2f), [ZoneId.Garden]=new(-6.6f,0,-9.3f), [ZoneId.Side]=new(-1.1f,4.2f,-5.6f)
    };
    static readonly V[] Places={new(-4.6f,0,-6.8f),new(.5f,0,-5.4f),new(-1.9f,0,-5.2f),new(3.5f,0,-6.2f),new(-.4f,0,-4.2f),new(-3.0f,0,-3.9f),new(1.4f,0,-3.4f),new(3.4f,0,-3.9f),new(-1.6f,0,-2.8f)};
    static readonly V Stand=new(-1.15f,0,-10.2f);
    static readonly V Eye=new(2.7f,1.85f,-17.6f),Look=new(1.15f,2.75f,-6f);

    CampusStage stage;
    CampusZones zones;
    CampusCast cast;
    Transform view,group;
    V homePosition; Q homeRotation; float homeFov;
    BearRig bear;
    readonly List<(Transform t,V at,float scale,float phase,bool flat)> friends=new();
    int clean;
    float time,leave=-1;
    Action arrived;
    internal bool Live { get; private set; }

    internal void Show(int mask)
    {
        stage=CampusStage.Instance; if(!stage || !Camera.main) return;
        zones=stage.GetComponent<CampusZones>(); cast=stage.GetComponent<CampusCast>();
        if(!Live)
        {
            view=Camera.main.transform;
            homePosition=view.localPosition; homeRotation=view.localRotation; homeFov=Camera.main.fieldOfView;
        }
        Live=true; leave=-1; time=0; arrived=null;
        zones.Preview(mask);
        clean=0; for(int i=1;i<=17;i++) if((mask&(1<<i))!=0) clean++;
        if(group) DestroyImmediate(group.gameObject);
        friends.Clear();
        group=stage.Group("Cover",V.zero,stage.world);
        bear=new GameObject("Cover bear").AddComponent<BearRig>();
        // 零件是在原點組起來的，組好才能搬到站位
        bear.transform.SetParent(group,false); bear.size=.86f;
        bear.Build(stage);
        bear.transform.position=Stand; bear.transform.rotation=Q.Euler(0,157,0);
        int place=0;
        foreach(var role in CampusCast.Roster)
        {
            if((mask&(1<<(int)role.id))==0) continue;
            if(!Spots.TryGetValue(role.id,out var at)) { if(place>=Places.Length) continue; at=Places[place++]; } var root=stage.Group("Cover "+role.id,at,group); var body=cast.Puppet(role.part,root); body.localScale=V.one*role.scale;
            friends.Add((root,at,1,(int)role.id*1.37f,CampusCast.Flat(role.act)));
        }
        // 有人來拍照，同學也會跟著湊熱鬧
        for(int i=0;i<5 && i*3<clean && place<Places.Length;i++) { var at=Places[place++]; var root=stage.Group("Cover kid",at,group); cast.Puppet("Kid"+i,root).localScale=V.one*.62f; friends.Add((root,at,1,i*.9f,true)); }
        LateUpdate();
    }

    /// 鏡頭滑進玩家眼睛裡，合照的人散場。
    internal void Glide(Action then) { if(!Live) { then?.Invoke(); return; } leave=0; arrived=then; }

    internal void Stop()
    {
        if(!Live) return;
        Live=false; leave=-1; arrived=null;
        if(view) { view.SetLocalPositionAndRotation(homePosition,homeRotation); if(Camera.main) Camera.main.fieldOfView=homeFov; }
        if(group) Destroy(group.gameObject);
        friends.Clear(); bear=null;
        if(zones) zones.Sync();
    }

    void LateUpdate()
    {
        if(!Live || !view) return;
        float dt=Time.deltaTime; time+=dt;
        // 滑鼠帶一點視差，沒動滑鼠時自己慢慢飄
        var mouse=UnityEngine.InputSystem.Mouse.current; var lean=Vector2.zero;
        if(mouse!=null && Screen.width>0) lean=Vector2.ClampMagnitude(mouse.position.ReadValue()/new Vector2(Screen.width,Screen.height)*2-Vector2.one,1.2f);
        pan=Vector2.Lerp(pan,lean,1-Mathf.Exp(-2.5f*dt));
        var eye=Eye+new V(.34f*Mathf.Sin(time*.23f)+.22f*pan.x,.10f*Mathf.Sin(time*.31f)+.09f*pan.y,.22f*Mathf.Sin(time*.17f));
        var turn=Q.LookRotation(Look-eye); float fov=41;
        if(leave>=0)
        {
            leave+=dt/1.5f; float k=Mathf.SmoothStep(0,1,leave); var parent=view.parent;
            eye=V.Lerp(eye,parent.TransformPoint(homePosition),k); turn=Q.Slerp(turn,parent.rotation*homeRotation,k); fov=Mathf.Lerp(fov,homeFov,k);
        }
        view.SetPositionAndRotation(eye,turn); Camera.main.fieldOfView=fov;
        float stay=leave<0?1:Mathf.Clamp01(1-leave*2.6f);
        if(bear)
        {
            bear.cheering=clean>=17; bear.hail=clean is >0 and <17 && Mathf.Repeat(time,6)<2.4f?Mathf.Min(1,Mathf.Min(Mathf.Repeat(time,6)*4,(2.4f-Mathf.Repeat(time,6))*4)):0;
            bear.Pose(0,true,0,dt); bear.transform.localScale*=Mathf.Max(.001f,stay);
        }
        foreach(var (t,at,scale,phase,flat) in friends)
        {
            float hop=clean>=17?.34f*Mathf.Abs(Mathf.Sin(time*4.4f+phase)):.07f*Mathf.Abs(Mathf.Sin(time*2.1f+phase)); var to=eye-at;
            if(at.y is >1 and <4.25f) hop=.22f*Mathf.Sin(time*1.7f+phase)+.2f;                // 飄在半空的
            t.position=at+V.up*(stage.plan.Height(at.x,at.z)+.03f+hop); t.rotation=Q.Euler(0,Mathf.Atan2(-to.x,-to.z)*Mathf.Rad2Deg+(flat?0:6*Mathf.Sin(time*.8f+phase)),4*Mathf.Sin(time*2.1f+phase)); t.localScale=V.one*Mathf.Max(.001f,scale*stay);
        }
        if(leave<1) return;
        var done=arrived; Stop(); done?.Invoke();
    }
    Vector2 pan;
    void OnDisable() => Stop();
}
