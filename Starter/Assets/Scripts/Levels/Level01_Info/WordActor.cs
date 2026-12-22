using System.Collections.Generic;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level01_Info
{
/// 稿紙上的一個字塊或一個東西。規則改變時，樣子當場跟著變：
/// 有屬性的東西站起來，沒有屬性就摺平；停是鎖上底座、推是裝上推車、贏是金光、我是紅框加鞋子。
internal sealed class WordActor : MonoBehaviour
{
    internal int id; internal Piece piece; internal Power power=(Power)255; internal bool lit;
    WordRoom room; Transform body, thin, thick, eyes, shut, shoes, leafL, leafR, glow, pivot;
    readonly Dictionary<string,Transform> faces=new(); readonly Dictionary<Power,Transform> marks=new(); List<Material> skins;
    BearRig bear; TMP_Text zzz;
    V from, to; float t=1, span=.15f, hop, age; int way=2; bool pushing;
    float stand=1, standSpeed, standGoal=1, squash, squashSpeed, shine, flash, tilt, open, yaw=180, dropDelay, drop, idle, lift, liftGoal;
    internal bool cheering, perched; internal float floor; float perch; bool shownYet=true;
    internal V Home => to; internal bool Moving => t<1 || drop>0;
    internal V Top => transform.localPosition+V.up*(piece.Word?.7f:1.1f);

    internal void Build(WordRoom r,int index,Piece p,Transform page)
    {
        room=r; id=index; piece=p; transform.SetParent(page,false); body=new GameObject("Body").transform; body.SetParent(transform,false); age=index*1.37f;
        if(p.Word)
        {
            Part("Tile_"+(int)p.kind); if(p.pinned) Part("Pin");
            if(p.kind==Kind.Me) { eyes=Part("Tile_Eyes"); shut=Part("Tile_Shut"); if(!p.pinned) Part("Tile_Shoes"); }
            skins=r.Dress(body); foreach(var m in skins) { m.SetFloat("_Quiet",1); m.SetFloat("_Ink",p.kind==Kind.Win?1:0); }
            return;
        }
        if(p.kind==Kind.Bear) { bear=r.bear; bear.transform.SetParent(body,false); bear.transform.localPosition=V.zero; bear.cheering=false; zzz=r.Text3(transform,new V(.58f,1.0f,-.05f),4,Color.white); zzz.text="z z"; zzz.fontStyle=FontStyles.Bold; zzz.outlineWidth=.32f; zzz.outlineColor=new Color32(44,52,104,255); skins=new(); }
        else if(p.kind==Kind.Fog) { thick=Part("Fog_Thick"); thin=Part("Fog_Thin"); }
        else if(p.kind==Kind.Door) { Part("Door_Base"); leafL=Part("Door_L"); leafR=Part("Door_R"); leafL.localPosition=Offset("Door_L"); leafR.localPosition=Offset("Door_R"); glow=Part("Door_Light"); glow.localPosition=Offset("Door_Light"); }
        else { Part("Box_Body"); shoes=Part("Box_Shoes"); }
        if(p.kind is Kind.Fog or Kind.Box) foreach(var n in new[]{"Mad","Sleep","Happy","Oops","Awake"}) { var f=Part("Face_"+n); f.gameObject.SetActive(false); faces[n]=f; }
        if(p.kind!=Kind.Bear) skins=r.Dress(body);
        foreach(var (k,n) in new[]{(Power.Stop,"Mark_Stop"),(Power.Push,"Mark_Push"),(Power.Win,"Mark_Win"),(Power.Me,"Mark_Me")}) { var m=room.Copy(n,transform); m.localPosition=V.zero; m.gameObject.SetActive(false); marks[k]=m; }
    }
    Transform Part(string n) { var q=room.Copy(n,body); q.localPosition=V.zero; q.localRotation=Quaternion.identity; return q; }
    /// 模型裡有自己支點的零件（門板），要放回原來的位置。
    V Offset(string n) => room.transform.InverseTransformPoint(room.Find(n).position);

    internal void Place(V at) { from=to=at; t=1; transform.localPosition=at; }
    /// 開場時從上面落到格子裡。
    internal void Fall(float delay) { drop=1; dropDelay=delay; Reveal(false); }
    /// 還沒落下的東西整個藏起來，連腳下的記號也不能先露出來。
    void Reveal(bool on)
    {
        if(shownYet==on) return; shownYet=on; body.gameObject.SetActive(on); if(zzz) zzz.gameObject.SetActive(on && (power&Power.Me)==0);
        foreach(var (k,m) in marks) m.gameObject.SetActive(on && (power&k)!=0 && (k!=Power.Stop || (power&Power.Push)==0));
    }
    internal bool landed;

    internal void Go(V target,int direction,float seconds,float height,bool push)
    {
        from=transform.localPosition; from.y=to.y; to=target; t=0; span=seconds; hop=height; if(direction>=0) way=direction; pushing=push; idle=0;
        if(height<=0 && direction>=0) tilt=1;
    }
    internal void Finish() { if(t<1) { t=1; transform.localPosition=to; } }
    internal void Bump(int direction) { way=direction; bumped=1; idle=0; squashSpeed-=2.2f; }
    float bumped;
    internal void Bounce(float amount) => squashSpeed+=amount*14;
    internal void Flash(float amount) => flash=Mathf.Max(flash,amount);

    internal void Light(bool on) { lit=on; if(eyes) { eyes.gameObject.SetActive(on); shut.gameObject.SetActive(!on); } }

    /// 套用新的屬性。quiet 是剛開場，不彈跳。
    internal void Become(Power p,bool quiet)
    {
        if(p==power) return; bool first=power==(Power)255; power=p; if(quiet||first) { } else { flash=1; Bounce(p==Power.None?-.5f:.55f); }
        bool me=(p&Power.Me)!=0, win=(p&Power.Win)!=0, push=(p&Power.Push)!=0, stop=(p&Power.Stop)!=0;
        standGoal=p==Power.None?0:1; if(quiet||first) stand=standGoal; liftGoal=push?.12f:0;
        marks[Power.Me].gameObject.SetActive(me && piece.kind!=Kind.Bear || me); marks[Power.Win].gameObject.SetActive(win); marks[Power.Push].gameObject.SetActive(push); marks[Power.Stop].gameObject.SetActive(stop && !push);
        string face=me?"Awake":win?"Happy":push?"Oops":stop?"Mad":"Sleep"; foreach(var (n,f) in faces) f.gameObject.SetActive(n==face);
        if(shoes) shoes.gameObject.SetActive(me); if(glow) glow.gameObject.SetActive(win);
        var wash=win?new Color(1,.74f,.22f,piece.kind==Kind.Fog?.85f:piece.kind==Kind.Box?.45f:0):p==Power.None?new Color(.86f,.86f,.90f,piece.kind==Kind.Fog?.10f:.45f):new Color(1,1,1,0);
        foreach(var m in skins) m.SetColor("_Wash",wash);
    }

    internal void Tick(float dt)
    {
        age+=dt;
        if(drop>0)
        {
            dropDelay-=dt; if(dropDelay>0) return;
            Reveal(true);
            drop=Mathf.Max(0,drop-dt/.24f); if(drop<=0) { landed=true; squashSpeed=-4.5f; PaintedStage.Burst(room.dust,transform.position+V.up*.1f,5); }
        }
        if(t<1)
        {
            t=Mathf.Min(1,t+dt/span); float e=hop>0?t:1-(1-t)*(1-t); transform.localPosition=V.Lerp(from,to,e)+V.up*(Mathf.Sin(Mathf.PI*t)*hop);
        }
        else transform.localPosition=V.Lerp(transform.localPosition,to+V.up*floor,1-Mathf.Exp(-24*dt));
        squashSpeed+=(-420*squash-20*squashSpeed)*dt; squash=Mathf.Clamp(squash+squashSpeed*dt,-.32f,.32f);
        standSpeed+=(300*(standGoal-stand)-19*standSpeed)*dt; stand=Mathf.Clamp(stand+standSpeed*dt,0,1.25f);
        lift=Mathf.MoveTowards(lift,liftGoal,dt*1.4f); perch=Mathf.MoveTowards(perch,perched?1:0,dt*5); flash=Mathf.MoveTowards(flash,0,dt*4.6f); tilt=Mathf.MoveTowards(tilt,0,dt/.20f); bumped=Mathf.MoveTowards(bumped,0,dt*6); shine=Mathf.MoveTowards(shine,lit?1:0,dt*7);
        foreach(var m in skins) { m.SetFloat("_Lit",shine); m.SetFloat("_Flash",flash*.55f); }
        var (dx,dy)=WordRules.Ways[way]; var ahead=new V(dx,0,-dy);
        body.localPosition=V.up*(lift+perch*.58f+drop*drop*5)+ahead*(.16f*Mathf.Sin(bumped*Mathf.PI));
        float flat=piece.Word || bear?1:Mathf.Lerp(piece.kind==Kind.Fog?.02f:.13f,1,stand);
        if(piece.Word) body.localRotation=Quaternion.Euler(ahead.z*7*Mathf.Sin(tilt*Mathf.PI),0,-ahead.x*7*Mathf.Sin(tilt*Mathf.PI));
        body.localScale=new V(1-squash*.5f,(1+squash)*flat,1-squash*.5f)*(1-.36f*perch);
        if(piece.Word) { if(eyes && lit) { float b=Mathf.Repeat(age,3.7f)<.12f?.12f:1; eyes.localScale=new V(1,b,1); } return; }
        if(bear) { Bear(dt); return; }
        // 臉不跟著壓扁，永遠朝向鏡頭
        bool me=(power&Power.Me)!=0, win=(power&Power.Win)!=0;
        foreach(var (n,f) in faces)
        {
            if(!f.gameObject.activeSelf) continue;
            if(piece.kind==Kind.Fog) { f.localPosition=V.Lerp(new V(0,.085f/flat,-.02f),new V(0,.52f,-.30f),stand); f.localRotation=Quaternion.Euler(Mathf.Lerp(80,46,stand),0,0); }
            else { f.localPosition=new V(0,.690f,-.10f); f.localRotation=Quaternion.Euler(80,0,0); }
            f.localScale=new V(1,1/Mathf.Max(.05f,flat),1)*1.12f; if(flat<.9f) f.localScale=V.one*1.12f;
        }
        if(thick) { thick.localScale=V.one*Mathf.Clamp01(stand*1.15f)*(1+.02f*Mathf.Sin(age*2.1f)); thick.gameObject.SetActive(stand>.12f); thin.gameObject.SetActive(stand<.6f); thin.localScale=new V(1,1/Mathf.Max(.02f,flat),1)*(1+.04f*Mathf.Sin(age*1.5f)); }
        if(leafL) { open=Mathf.MoveTowards(open,win?1:0,dt*3.2f); float a=112*Mathf.SmoothStep(0,1,open); var axis=Quaternion.Euler(35.5f,0,0)*V.up; leafL.localRotation=Quaternion.AngleAxis(a,axis); leafR.localRotation=Quaternion.AngleAxis(-a,axis); }
        if(marks[Power.Win].gameObject.activeSelf) marks[Power.Win].localRotation=Quaternion.Euler(0,age*38,0);
        if(cheering || me && t>=1 && !cheering) { float j=Mathf.Abs(Mathf.Sin(age*(cheering?8:2.6f))); body.localPosition+=V.up*(cheering?.30f:.035f)*j; }
        foreach(var m in skins) if(win) m.SetFloat("_Emit",.12f+.10f*Mathf.Sin(age*4)); else m.SetFloat("_Emit",0);
    }

    void Bear(float dt)
    {
        bool me=(power&Power.Me)!=0; idle+=dt; float goal=way switch{0=>0,1=>90,2=>180,_=>270}; if(idle>1.4f || cheering) goal=way is 1?152:way is 3?208:180;
        yaw=Mathf.LerpAngle(yaw,goal,1-Mathf.Exp(-18*dt)); bear.transform.localRotation=Quaternion.Euler(0,yaw,0); bear.cheering=cheering;
        if(zzz.gameObject.activeSelf!=(!me && shownYet)) zzz.gameObject.SetActive(!me && shownYet);
        if(!me) { zzz.transform.localPosition=new V(.58f+.05f*Mathf.Sin(age*2),1.0f+.08f*Mathf.Sin(age*1.6f),-.05f); bear.slam=0; body.localRotation=Quaternion.Euler(12,0,7); bear.Pose(0,true,0,0); return; }
        body.localRotation=Quaternion.identity; bear.slam=Mathf.MoveTowards(bear.slam,pushing && t<1 || bumped>.2f?.85f:0,dt*9); bear.Pose(t<1?1:0,true,0,dt);
    }
}
}
