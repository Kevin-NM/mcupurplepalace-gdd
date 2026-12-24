using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level07_Language
{
/// 突發事件、偽裝王的三個階段與收場。操作和平常一樣：看、點、蓋章、轉地球儀。
public sealed partial class GlobeCustomsGame
{
    // ---------------------------------------------------------------- 證件大風吹：桌上這本護照是誰的
    IEnumerator Swap()
    {
        mode=Mode.Walk;
        for(int i=0;i<3;i++)
        {
            var t=Doll(sim.trio[i].look,true); row.Add(t);
            t.Seat(new V(9+i*1.2f,0,2.38f)); t.Go(new V(-1.18f+i*1.30f,0,2.38f));
        }
        Note("三位旅客一起來了……",2);
        yield return Wait(2.4f);
        hud.Shout("證件大風吹！",pink,1.5f);
        sound.Play("gust");
        shake=.3f;
        for(int i=0;i<5;i++) PaintedStage.Burst(stage.dust,transform.TransformPoint(new V(-2+i,1.9f,1.2f)),12);
        foreach(var t in row) t.Upset();
        yield return Wait(1.3f);
        while(sim.book<3)
        {
            int turn=sim.book;
            Issue(sim.Page);
            mode=Mode.Swap;
            while(sim.book==turn) yield return null;
            mode=Mode.Judge;
            papers.Return();
            yield return Wait(.55f);
        }
        hud.Shout("全部還對了！",mint,1.1f);
        foreach(var t in row) t.Cheer(true);
        yield return Wait(.6f);
        Postage();
        for(int i=0;i<3;i++) { row[i].Fold(); if(i==0) sound.Play("fold"); yield return Wait(.18f); }
        yield return Wait(.5f);
        sound.Play("plane");
        yield return Wait(.6f);
        folk.AddRange(row); row.Clear();
    }

    void GiveBack(PaperTraveler t)
    {
        int who=row.IndexOf(t); if(who<0 || sim.Returned(who)) return;
        if(sim.Give(who)) { t.Cheer(true); sound.Play("yes_1"); PaintedStage.Burst(stage.stars,t.transform.position+V.up*2.2f,10); Note(sim.book<3?"對了！下一本是誰的？":"",1.6f); }
        else { t.Upset(); Later("no",0); Note("不是我的啦！再看看照片的動物和毛色",2); }
    }

    // ---------------------------------------------------------------- 行李暴走：看準了按左鍵接住
    sealed class Bag { internal Transform body; internal float age, life; internal V from, to; internal bool caught, lost; internal float hop, spin; }
    readonly List<Bag> bags=new();
    IEnumerator Luggage()
    {
        mode=Mode.Walk;
        stage.alarm=.5f; stage.Post(CustomsPlan.rule[1],CustomsPlan.why[1],"<color=#FF6A78>行李機故障！</color>");
        hud.Shout("行李暴走！",pink,1.5f);
        sound.Play("belt_jam");
        yield return Wait(1.4f);
        hand.Hold(0);
        mode=Mode.Luggage;
        var tints=new[]{.02f,.10f,.36f,.52f,.62f,.76f,.88f,.45f};
        for(int i=0;i<CustomsSim.Suitcases;i++)
        {
            sim.Spring();
            var b=new Bag{body=stage.Copy("Case",transform),life=(2.7f-.09f*i)/sim.rush,hop=UnityEngine.Random.Range(.55f,1.0f),spin=UnityEngine.Random.Range(-1f,1f)};
            stage.Skin(b.body,"LibCoat").SetColor("_Tint",Color.HSVToRGB(tints[i],.62f,.96f));
            b.body.localScale=V.one*.80f;
            bool near=i%3==2;       // 有些往桌子這邊跳
            b.from=new V(-2.3f,1.45f,2.1f); b.to=near?new V(3.0f,1.45f,.9f):new V(4.3f,1.45f,1.9f);
            b.body.localPosition=b.from;
            bags.Add(b);
            sound.Play("bag_out",1,-.4f);
            yield return Wait((1.42f-.07f*i)/sim.rush);
        }
        while(bags.Exists(b=>!b.caught && !b.lost)) yield return null;
        mode=Mode.Judge;
        hand.Hold(-1);
        stage.alarm=0; stage.Post(CustomsPlan.rule[1],CustomsPlan.why[1],checks[1]);
        int got=sim.caught;
        hud.Shout(got>=CustomsSim.Suitcases-1?"太厲害了！":$"接住 {got} 件！",got>=4?mint:gold,1.3f);
        sound.Play(got>=4?"yes_2":"yes_1");
        Note(got>=CustomsSim.Suitcases-1?"行李全部回到轉盤上":"掉下去的也撿回來了，繼續工作",2.4f);
        Postage();
        yield return Wait(1.7f);
        foreach(var b in bags) if(b.body) Destroy(b.body.gameObject);
        bags.Clear();
    }

    void MoveBags()
    {
        foreach(var b in bags)
        {
            if(!b.body) continue;
            b.age+=dt;
            if(b.caught)
            {
                // 蓋上「已收好」，彈回後面的轉盤。
                float q=Mathf.Clamp01(b.age/.75f); b.body.localPosition=V.Lerp(b.from,b.to,q)+V.up*2.2f*Mathf.Sin(q*Mathf.PI); b.body.localScale=V.one*Mathf.Lerp(.80f,.62f,q); b.body.localRotation=Quaternion.Euler(0,0,-360*q);
                if(q>=1) { Destroy(b.body.gameObject); b.body=null; }
                continue;
            }
            float t=b.age/b.life;
            if(t>=1.12f) { if(!b.lost) { b.lost=true; sound.Play("bag_drop",1,.5f); } Destroy(b.body.gameObject); b.body=null; continue; }
            float bounce=Mathf.Abs(Mathf.Sin(t*Mathf.PI*3));
            b.body.localPosition=V.LerpUnclamped(b.from,b.to,t)+V.up*(b.hop*bounce-(t>1?9*(t-1):0));
            b.body.localRotation=Quaternion.Euler(0,b.spin*20,b.spin*16*Mathf.Sin(t*Mathf.PI*6));
            if(before(b,3)) sound.Play("bag_hop",.8f,Mathf.Clamp(b.body.localPosition.x*.15f,-.6f,.6f));
        }
        bool before(Bag b,int hops) => (int)(b.age/b.life*hops)!=(int)((b.age-dt)/b.life*hops) && b.age<b.life;
    }

    void Snatch(Ray ray,Vector2 pointer,float unit)
    {
        Bag best=null; float near=108*Reach;
        foreach(var b in bags)
        {
            if(!b.body || b.caught || b.age>b.life) continue;
            float d=Vector2.Distance((Vector2)view.WorldToScreenPoint(b.body.position+V.up*.35f)*unit,pointer);
            if(d<near) { near=d; best=b; }
        }
        V at=best!=null?best.body.localPosition+new V(0,.4f,-.30f):Float(ray,out _);
        if(best!=null) { best.caught=true; best.from=best.body.localPosition; best.to=new V(-1.2f+UnityEngine.Random.Range(-2f,2f),1.0f,8.2f); best.age=-.12f; }
        hand.Slam(at,V.back,()=>
        {
            Thump(transform.TransformPoint(at),best!=null?Proof.Ticket:Proof.Person);
            if(best==null) return;
            sim.Catch(); Yes(Mathf.Min(3,1+sim.caught/3));
            hud.Shout($"接住！ {sim.caught}",mint,.6f);
        });
    }

    // ---------------------------------------------------------------- 停電：手電筒跟著游標
    IEnumerator Blackout(bool on)
    {
        mode=Mode.Walk;
        if(on)
        {
            for(int i=0;i<3;i++) { stage.dark=i%2==0?.75f:.1f; if(i==0) sound.Play("power_off"); yield return Wait(.13f); }
            for(;stage.dark<1;stage.dark=Mathf.Min(1,stage.dark+dt*2.4f)) yield return null;
            hud.Shout("停電了！",new Color(.70f,.78f,1),1.4f);
            yield return Wait(.8f);
            sound.Play("torch");
            Note(Thumbs.Say("手電筒跟著游標走","手指按在哪裡，手電筒就照哪裡"),2.4f);
            yield return Wait(.9f);
        }
        else
        {
            sound.Play("power_on");
            for(int i=0;i<2;i++) { stage.dark=.35f; yield return Wait(.09f); stage.dark=.9f; yield return Wait(.09f); }
            for(;stage.dark>0;stage.dark=Mathf.Max(0,stage.dark-dt*2.2f)) yield return null;
            hud.Shout("電來了！",gold,1.2f);
            yield return Wait(.9f);
        }
    }

    // ---------------------------------------------------------------- 專機隊伍：照片裡沒有的就是紫霧
    IEnumerator Lineup()
    {
        mode=Mode.Walk;
        foreach(var (_,t) in line) Destroy(t.gameObject); line.Clear();
        stage.fakesOut=true; stage.alarm=.35f;
        var set=new GameObject("Group");
        for(int i=0;i<5;i++) { var d=Doll(sim.photo[i],false); d.transform.SetParent(set.transform,false); d.Seat(new V((i-2)*1.16f,0,i%2*.25f)); d.Tick(0); }
        papers.Group(stage.Crowd(set));
        sound.Play("papers");
        for(int i=0;i<sim.line.Length;i++) { var t=Doll(sim.line[i],true); row.Add(t); t.Seat(new V(9+i*1.0f,.52f,3.7f)); t.Go(new V((i-3)*1.33f,.52f,3.7f)); }
        hud.Shout("混進假團員！",pink,1.6f);
        sound.Play("laugh");
        yield return Wait(2.8f);
        hand.Hold(1);
        Note("團體照只有五位，隊伍卻有七位。用紅章找出多的兩位",5);
        mode=Mode.Lineup;
        while(sim.Fakes>0) yield return null;
        mode=Mode.Judge;
        yield return Wait(.9f);
        hand.Hold(-1);
        stage.alarm=0;
        hud.Shout("全團到齊！",mint,1.3f);
        sound.Play("yes_3");
        for(int i=0;i<row.Count;i++) if(!sim.fake[i]) row[i].Cheer(true);
        yield return Wait(.8f);
        Postage();
        papers.Group(null);
        // 團員排隊走向專機。
        for(int i=0;i<row.Count;i++) if(!sim.fake[i]) { row[i].Go(new V(.4f+(i-3)*.25f,0,14.5f)); yield return Wait(.12f); }
        yield return Wait(1.0f);
        folk.AddRange(row); row.Clear();
        stage.fakesOut=false;
        LineUp();
    }

    void Point(PaperTraveler t,V at)
    {
        int i=row.IndexOf(t); if(i<0 || sim.marked[i]) return;
        V world=transform.TransformPoint(at);
        hand.Slam(at,V.back,()=>
        {
            Thump(world,Proof.Person);
            var a=sim.Mark(i);
            if(a==Answer.Caught)
            {
                var g=stage.Card("Stamp",stage.Square(.95f),stage.Ink(0,Resources.Load<Texture2D>("LibMark8"),redInk),t.flip).transform; g.position=world+V.back*.10f;
                t.Unmask(false); sound.Play("torn_off"); Yes(sim.Fakes==0?2:1);
                hud.Shout(sim.Fakes==0?"都找到了！":"還有一位！",gold,1);
            }
            else if(a==Answer.Unfair) { t.Upset(); hud.Shout("他是團員！",pink,1.1f); Ouch("照片裡有他。帽子可以不同，看動物和毛色"); }
        });
    }

    // ---------------------------------------------------------------- 偽裝王一：三疊證件，每疊一個破綻
    IEnumerator Papers()
    {
        mode=Mode.Walk;
        if(!boss)
        {
            stage.alarm=.45f;
            boss=new GameObject("Impostor").AddComponent<FogImpostor>();
            boss.transform.SetParent(transform,false);
            boss.Build(stage,true);
            boss.Seat(new V(9,.95f,5)); boss.speed=2.4f; boss.size=.94f;
            boss.goal=new V(-.10f,.95f,2.75f);          // 靠左一點，帽簷和紫霧不碰到今日規定
            yield return Wait(2.0f);
        }
        var g=sim.guest;
        var sitter=new GameObject("Boss photo").AddComponent<FogImpostor>();
        sitter.Build(stage,false);
        sitter.size=.80f; sitter.Tick(0);
        papers.Put(g,stage.Shoot(sitter.gameObject,1.12f));
        sound.Play("papers");
        Say(g.hello,g.voice);
        stage.scanning=g.items!=null; stage.Scan(g.items);
        if(g.items!=null) sound.Play("scan",1,-.5f);
        if(sim.world.night) Note("他把天色也弄黑了！看看地球儀",3); else if(sim.world.season) Note("季節也跟著變了！看看地球儀",3);
        lesson=false; verdict=Answer.Ignored;
        mode=Mode.Inspect;
        while(verdict==Answer.Ignored) yield return null;
        mode=Mode.Judge;
        Say(g.sorry,g.voice);
        Note(g.Reason(caughtFlaw,sim.world),3);
        boss.Strip();
        PaintedStage.Burst(stage.smoke,boss.Center,20);
        yield return Wait(1.6f);
        papers.Return();
        Hush();
        stage.Scan(null); stage.scanning=false;
        yield return Wait(.6f);
        hand.Hold(-1);
    }

    // ---------------------------------------------------------------- 偽裝王二：到處探頭，旅客也被他推出來擋
    IEnumerator Hunt()
    {
        mode=Mode.Judge;
        PaintedStage.Burst(stage.smoke,boss.Center,60);
        hud.Shout("現出原形！",pink,1.3f);
        sound.Play("laugh_big");
        shake=.4f; stage.alarm=1;
        boss.goal=new V(.12f,-2.6f,3.0f); boss.speed=4;
        yield return Wait(1.2f);
        hand.Hold(1);
        mode=Mode.Hunt;
        hud.Shout("探頭就蓋章！",gold,1.4f);
        int spot=-1, turn=0; var cover=new[]{Cast.Doudou,Cast.Keke,Cast.Afu,Cast.Mei};
        while(sim.hits<CustomsSim.HuntHits)
        {
            int next=UnityEngine.Random.Range(0,spot<0?4:3);
            if(spot>=0 && next>=spot) next++;
            spot=next; turn++;
            V at=FogImpostor.spots[spot];
            if(turn%3==2)
            {
                // 無辜的旅客。蓋下去不扣愛心，但會浪費時間。
                var who=cover[turn/3%cover.Length];
                var t=Doll(CustomsPlan.Face(who),true); row.Add(t); decoy=who;
                t.transform.localScale=V.one*.86f; t.Upset();
                sound.Play("pop_up",1,Mathf.Clamp(at.x*.18f,-.7f,.7f));
                for(float u=0;u<1.5f;u+=dt) { float up=Mathf.Clamp01(Mathf.Min(u,1.5f-u)*6); t.Seat(at+V.down*Mathf.Lerp(3.2f,.85f,up)); yield return null; }
                row.Remove(t); Destroy(t.gameObject);
                yield return Wait(.2f);
                continue;
            }
            boss.size=FogImpostor.spots[spot].w;
            boss.Seat(at+V.down*2.6f);
            boss.goal=at; boss.speed=11;
            sound.Play("pop_up",1,Mathf.Clamp(at.x*.18f,-.7f,.7f));
            int before=sim.hits;
            for(float t=0;t<(2.1f-.28f*sim.hits)/sim.rush && sim.hits==before;t+=dt) yield return null;
            if(sim.hits>before) yield return Wait(.65f);
            else
            {
                sound.Play("laugh");
                if(sim.Escape()) Ouch("探頭三次都沒蓋到"); else Note("被牠躲掉了，再來！",1.2f);
            }
            boss.goal=at+V.down*2.8f; boss.speed=9;
            yield return Wait(.45f);
            while(mode==Mode.Lost) yield return null;
        }
        hand.Hold(-1);
    }
    Cast decoy;

    void Swat(Ray ray,Vector2 pointer,float unit)
    {
        float gap=Vector2.Distance((Vector2)view.WorldToScreenPoint(boss.Center)*unit,pointer);
        bool got=gap<118*Reach && boss.dizzyTime<=0 && boss.goal.y>0 && (boss.transform.localPosition-boss.goal).magnitude<1.1f;
        bool friend=!got && row.Count>0 && Vector2.Distance((Vector2)view.WorldToScreenPoint(row[0].transform.position+V.up*1.8f)*unit,pointer)<105;
        V at=got?transform.InverseTransformPoint(boss.Center)+V.back*.42f:Float(ray,out _);
        hand.Slam(at,V.back,()=>
        {
            Thump(transform.TransformPoint(at),Proof.Person);
            if(friend) { Later("no"); Note($"那是{CustomsPlan.Name(decoy)}！別蓋錯人",1.6f); return; }
            if(!got || !boss) return;
            sim.Swat();
            boss.Hurt();
            PaintedStage.Burst(stage.smoke,boss.Center,18);
            hud.Shout($"啪！ {sim.hits} / 3",gold,.8f);
            Yes(sim.hits);
        });
    }

    // ---------------------------------------------------------------- 偽裝王三：逃到地球儀上
    IEnumerator Chase()
    {
        mode=Mode.Judge;
        boss.goal=new V(1.4f,3.4f,1.6f); boss.speed=3; boss.size=.6f;
        hud.Shout("他逃到地球儀上了！",pink,1.5f);
        sound.Play("laugh_big");
        eye=new V(.55f,3.12f,-2.45f); look=new V(.72f,2.38f,0);
        for(float t=0;t<1.1f;t+=dt) { boss.size=Mathf.Lerp(.6f,.12f,t/1.1f); boss.goal=V.Lerp(new V(1.4f,3.4f,1.6f),new V(1.84f,2.5f,.2f),t/1.1f); yield return null; }
        PaintedStage.Burst(stage.smoke,boss.Center,20);
        boss.Seat(new V(0,-6,4)); 
        globe.Route(sim.route); globe.Run(true);
        hand.Hold(-1);
        while(sim.hideout!=null)
        {
            int now=sim.clue;
            Say(sim.riddle,.5f);
            globe.hiding=-1;
            if(now>0) Note(now==1?"亮的是白天，暗的是晚上，紅線是赤道":"依序點兩個地方，攔住他",3.5f);
            mode=Mode.Chase;
            while(sim.clue==now && sim.hideout!=null) yield return null;
            mode=Mode.Judge;
            Hush();
            yield return Wait(1.3f);
            hand.Hold(-1);
            globe.Route(Array.Empty<int>());
        }
        globe.Run(false);
        hand.Hold(-1);
        eye=deskEye; look=deskLook;
    }

    /// 在地球儀上選了一個地方。
    void Guess(int pick)
    {
        var answer=sim.Guess();
        if(answer==null) return;
        if(answer==true)
        {
            globe.hiding=pick; hand.Hold(1);
            V spot=globe.Spot(pick);
            hand.Slam(transform.InverseTransformPoint(spot)+V.back*.08f,V.back,()=>
            {
                Thump(spot,Proof.Person);
                PaintedStage.Burst(stage.smoke,spot,14);
                int n=sim.hideout==null?CustomsSim.Clues:sim.clue;
                hud.Shout(n==CustomsSim.Clues?"抓到了！":$"抓到尾巴！ {n} / 3",gold,1);
                Yes(n);
            });
            return;
        }
        globe.Route(sim.route);
        globe.Spin(UnityEngine.Random.value<.5f?620:-620);
        sound.Play("laugh");
        if(sim.escapes%3==0) Ouch("猜錯三次了，慢慢看線索"); else Note("不在那裡！再聽一次他說的話",2.2f);
        if(mode!=Mode.Lost) Say(sim.riddle,.5f);
    }

    IEnumerator Crush()
    {
        mode=Mode.Crush;
        hand.Hold(-1);
        boss.size=1.15f;
        boss.Seat(new V(0,-3,4.4f)); boss.goal=new V(0,.05f,4.4f); boss.speed=5;
        eye=new V(0,3.5f,-3.4f); look=new V(0,2.5f,3);
        sound.Play("laugh_big");
        yield return Wait(1.1f);
        boss.scared=true;
        hud.Shout("最後一章！",gold,1.1f);
        var giant=stage.Copy("StampRed",transform); props.Add(giant);
        giant.localScale=V.one*6;
        void Drop(float y) => giant.localPosition=new(0,y,4.4f);
        for(float t=0;t<1;t+=dt/.85f) { Drop(Mathf.Lerp(13,5.0f,t)); yield return null; }
        yield return Wait(.28f);
        for(float t=0;t<1;t+=dt/.13f) { Drop(Mathf.Lerp(5.0f,.02f,t*t)); yield return null; }
        Drop(.02f);
        shake=1.1f; freeze=.10f;
        sound.Play("stamp_giant");
        hud.Flash(new Color(1,.95f,.85f,.8f));
        hud.Shout("啪！！",pink,1.2f);
        PaintedStage.Burst(stage.smoke,transform.TransformPoint(new V(0,.5f,4.0f)),70);
        PaintedStage.Burst(stage.stars,transform.TransformPoint(new V(0,.8f,3.4f)),60);
        Destroy(boss.gameObject);
        boss=null;
        // 壓成一張貼紙，紅章印在臉上。
        sticker=stage.Group("Flat fog",new V(0,.75f,3.0f));
        stage.Copy("FogBody",sticker); stage.Copy("FogDizzy",sticker);
        sticker.localRotation=Quaternion.Euler(62,0,0);
        sticker.localScale=V.one*1.35f;
        stage.Card("Mark",stage.Square(1.5f),stage.Ink(0,Resources.Load<Texture2D>("LibMark8"),redInk),sticker).transform.localPosition=new(0,1.02f,-.24f);
        sticker.gameObject.SetActive(false);
        yield return Wait(.45f);
        sticker.gameObject.SetActive(true);
        for(float t=0;t<1;t+=dt/.5f) { Drop(Mathf.Lerp(.02f,14,t*t)); yield return null; }
        props.Remove(giant); Destroy(giant.gameObject);
        yield return Wait(.5f);
        stage.alarm=0;
        // 飛起來，貼到專機的機身上，變成一張紀念貼紙。
        eye=new V(-1.2f,4.2f,-1.5f); look=new V(-1.6f,3.2f,12);
        sound.Play("plane");
        V a=sticker.localPosition, b=new(-5.6f,1.7f,15.55f);
        for(float t=0;t<1;t+=dt/1.1f)
        {
            float q=t*t*(3-2*t);
            sticker.localPosition=V.Lerp(a,b,q)+V.up*3*Mathf.Sin(q*Mathf.PI);
            sticker.localRotation=Quaternion.Euler(62*(1-q),0,720*q);
            sticker.localScale=V.one*Mathf.Lerp(1.35f,.92f,q);
            yield return null;
        }
        sticker.localPosition=b; sticker.localRotation=Quaternion.identity;
        sound.Play("stamp",1,-.2f);
        PaintedStage.Burst(stage.stars,sticker.position+V.back*.4f,24);
        hud.Shout("變成貼紙了！",gold,1.3f);
        yield return Wait(1.5f);
    }

    // ---------------------------------------------------------------- 收場：專機載著大家起飛
    IEnumerator Win()
    {
        mode=Mode.Won;
        stage.alarm=0;
        globe.nightTo=globe.seasonTo=0;
        stage.Celebrate();
        eye=wideEye+V.up*.1f; look=wideLook+V.up*.45f;
        title="P 觀光語文大樓已淨化";
        hud.Shout("全員出發！",gold,2.2f);
        sound.Play("win");
        bear.cheering=true;
        Clear(folk);
        // 今天遇過的朋友都來道別。
        var friends=new[]{Cast.Granny,Cast.Keke,Cast.Doudou,Cast.Afu,Cast.Mei,Cast.Guide};
        for(int i=0;i<friends.Length;i++)
        {
            var t=Doll(CustomsPlan.Face(friends[i]),false);
            t.Seat(new V(-4.9f+i*1.95f,0,3.4f+i%2*1.3f)); t.Cheer(true);
            folk.Add(t);
        }
        var planes=new List<(Transform body,V[] path,float start)>();
        for(int i=0;i<22;i++)
        {
            var p=stage.Copy("PaperPlane",transform); props.Add(p);
            stage.Skin(p,"LibCoat").SetColor("_Tint",Color.HSVToRGB(UnityEngine.Random.value,.45f,1));
            p.gameObject.SetActive(false);
            float R(float a,float b) => UnityEngine.Random.Range(a,b);
            float x=R(2.4f,6)*(i%2*2-1);     // 從小熊兩側飛過
            planes.Add((p,new[]{new V(x*.8f,R(1.5f,4.5f),-8.5f),new V(x,R(2.6f,4.4f),-1),new V(-x*.5f,R(3.4f,4.8f),5),new V(x*.35f,R(3.6f,4.6f),12),new V(x*1.8f,R(7,13),34)},4.2f+i*.17f));
        }
        V jet=stage.jet.localPosition, tag=sticker?sticker.localPosition-jet:V.zero;
        bool roar=false; skip=false;
        for(float t=0;t<14;t+=dt)
        {
            // 專機滑行、抬頭、飛出畫面，尾巴上貼著紫霧貼紙。
            float run=Mathf.Max(0,t-2.6f); if(run>0 && !roar) { roar=true; sound.Play("jet"); }
            var at=jet+new V(run*run*1.5f,Mathf.Max(0,run-1.6f)*Mathf.Max(0,run-1.6f)*1.3f,0); float lift=Mathf.Clamp01((run-1.4f)/1.6f)*12;
            stage.jet.localPosition=at; stage.jet.localRotation=Quaternion.Euler(0,0,lift);
            if(sticker) { sticker.localPosition=at+Quaternion.Euler(0,0,lift)*tag; sticker.localRotation=Quaternion.Euler(0,0,lift); }
            if(run>0 && at.x<24 && UnityEngine.Random.value<dt*26) PaintedStage.Burst(stage.dust,transform.TransformPoint(at+new V(-6,1.3f,-.6f)),2);
            foreach(var (p,path,start) in planes)
            {
                float u=(t-start)/2.6f;
                p.gameObject.SetActive(u>0 && u<1);
                if(u<=0 || u>=1) continue;
                V a=CustomsStage.Path(path,u), b=CustomsStage.Path(path,u+.02f);
                p.localPosition=a;
                if((b-a).sqrMagnitude>1e-6f) p.localRotation=Quaternion.LookRotation(b-a)*Quaternion.Euler(0,0,40*Mathf.Sin(t*3+start*9));
            }
            foreach(var f in folk) if(UnityEngine.Random.value<dt*1.2f) f.Cheer(true);
            if(t>8.2f && !AlbumShown) { AlbumPanel(true); skip=false; }
            if(t>9.4f && skip) t=Mathf.Max(t,12.8f);
            if(t>12.9f) hud.dark=true;
            yield return null;
        }
    }
}
}
