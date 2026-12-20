using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level05_Gym
{
/// 體育館賽道。平台碰撞與外觀在這裡擺放，尺寸與 tools/library_art/sports.py 的模型相同。
internal sealed class GymCourseBuilder : PaintedStage
{
    internal sealed class Pickup { public Transform body; public V home; public bool star, taken; public float pop; }
    internal sealed class Roller { public Transform body; public float phase, x; public V home; }

    internal readonly List<GymDynamicPlatform> decks=new();
    internal readonly Transform[] flags=new Transform[5], rings=new Transform[4];
    internal readonly List<Pickup> pickups=new();
    internal readonly List<Roller> rollers=new();
    internal GymDynamicPlatform lift;
    internal Transform finish;
    internal ParticleSystem dust, shine, confetti, goo;
    internal int Coins { get; private set; }
    internal bool blueTurn;

    readonly Material[] hoopGlow=new Material[4], hoopBody=new Material[4], flagCloth=new Material[5];
    readonly Transform[] crowd=new Transform[3], cloths=new Transform[5];
    readonly V[] crowdSeat=new V[3];
    readonly float[] hoopPop=new float[4];
    readonly List<(Transform body,V home,float spin)> toys=new();
    Transform lava;
    float flagWave, cheer;

    Transform Deck(string model,float x,float y,float z,float w,float l)
    {
        var t=Group(model,new(x,y,z));
        Copy(model,t);
        var c=t.gameObject.AddComponent<BoxCollider>();
        c.center=new(0,-.24f,0);
        c.size=new(w,.48f,l);
        return t;
    }

    void Flag(int i,float x,float y,float z,float length)
    {
        Deck("DeckFlag"+i,x,y,z,5,length);
        flags[i]=Group("CP "+i,new(x,y+.06f,z));
        var pole=Copy("FlagPole",transform);
        pole.localPosition=new(x-2.05f,y,z+length*.5f-.8f);
        cloths[i]=Copy("FlagCloth",transform);
        cloths[i].localPosition=pole.localPosition+V.up*2.2f;
        flagCloth[i]=Skin(cloths[i],"LibCloth");
        flagCloth[i].SetColor("_Tint",new Color(.50f,.30f,.75f));
    }

    void Pad(float x,float y,float z,bool final=false)
    {
        string model=final?"PadGold":"Pad";
        var t=Deck(model,x,y,z,4.4f,3.6f);
        var pad=t.gameObject.AddComponent<GymSpringPad>();
        pad.finale=final;
        pad.cap=Copy(model+"Cap",t);
    }

    void Ring(int i,float x,float y,float z,float scale)
    {
        var t=rings[i]=Group("Hoop",new(x,y,z));
        var h=Copy("Hoop",t);
        h.localScale=V.one*scale;
        hoopGlow[i]=Skin(h,"LibGlow");
        hoopBody[i]=Skin(h,"LibShiny");
        var halo=Halo(t,new Color(.30f,.16f,.04f));
        halo.localScale=V.one*7*scale;
    }

    GymDynamicPlatform Dynamic(Transform t,GymDynamicPlatform.PlatformMode mode)
    {
        var d=t.gameObject.AddComponent<GymDynamicPlatform>();
        d.mode=mode;
        decks.Add(d);
        return d;
    }

    void Coin(V p,bool star=false)
    {
        var k=new Pickup{body=Copy(star?"Star":"Coin",transform),home=p,star=star};
        k.body.localPosition=p;
        if(star) Halo(k.body,new Color(.08f,.42f,.20f)).localScale=V.one*2.8f;
        else Coins++;
        pickups.Add(k);
    }

    void Line(V a,V b,int n) { for(int i=0;i<n;i++) Coin(V.Lerp(a,b,n==1?.5f:i/(n-1f))); }
    /// 金幣排成跳躍軌跡，順便告訴玩家該往哪跳。
    void Arc(V a,V b,float rise,int n) { for(int i=0;i<n;i++) { float t=(i+1f)/(n+1); Coin(V.Lerp(a,b,t)+V.up*(4*rise*t*(1-t))); } }

    internal void BuildCourse()
    {
        Load("Gym");
        foreach(var n in new[]{"Hall","Court","Bleachers","Banners","Crowd0","Crowd1","Crowd2"}) Shadows(Find(n),false);
        for(int i=0;i<3;i++) { crowd[i]=Take("Crowd"+i); crowdSeat[i]=crowd[i].localPosition; }
        foreach(var fans in crowd) { Skin(fans,"LibCloth").SetColor("_Tint",new Color(.74f,.74f,.80f)); Skin(fans,"LibPlain").SetColor("_Tint",new Color(.80f,.78f,.82f)); }
        Skin(Find("Bleachers"),"LibPlain").SetColor("_Tint",new Color(.62f,.64f,.74f));
        V up=V.up*.95f;

        // 暖身：彈簧上看台。
        Flag(0,0,.5f,0,5);
        Pad(0,.5f,4);
        Arc(new(0,1.5f,4.6f),new(0,4,9),2.6f,3);
        Flag(1,0,3,10.8f,7);
        Line(new V(-1,3,9.2f)+up,new V(-1,3,12.8f)+up,3);

        // 彈簧與籃框：左右擺動的三連跳。
        float[] px={0,1.5f,-1.5f,0};
        for(int i=0;i<3;i++)
        {
            float z=16+9*i, mid=(px[i]+px[i+1])/2;
            Pad(px[i],3,z);
            Ring(i,Mathf.Lerp(px[i],mid,.6f),8.1f,z+3,1);
            if(i<2) { Deck("DeckRun",mid,3,z+4.5f,4.4f,5.45f); Line(new V(mid,3,z+3.6f)+up,new V(mid,3,z+5.6f)+up,2); }
        }
        Coin(new(1.15f,9.5f,29.4f),true);
        lift=Dynamic(Deck("DeckLift",0,3,43,5,6),GymDynamicPlatform.PlatformMode.Lift);
        Flag(2,0,5.5f,48.5f,5);

        // 崩塌橋與支線星星。
        float[] cx={0,1.4f,0,-1.4f,0};
        for(int i=0;i<5;i++)
        {
            float z=53+5*i;
            Dynamic(Deck("DeckCrumble",cx[i],5.5f,z,3.8f,3.35f),GymDynamicPlatform.PlatformMode.Crumble);
            if(i<4) Arc(new V(cx[i],5.5f,z+1.2f)+up,new V(cx[i+1],5.5f,z+3.8f)+up,.9f,2);
        }
        Deck("DeckMove",-5.1f,5.8f,62.6f,4.1f,3.8f);
        Coin(new(-5.1f,7.2f,62.6f),true);
        for(int i=0;i<2;i++)
        {
            Dynamic(Deck("DeckMove",0,6.5f+i,78+5*i,4.1f,3.8f),GymDynamicPlatform.PlatformMode.Moving).phase=i*Mathf.PI;
            Line(new(-1.8f,7.8f+i,78+5*i),new(1.8f,7.8f+i,78+5*i),3);
        }
        Flag(3,0,8.5f,88.5f,6);

        // 紅藍翻面板：每跳一次就交換。
        for(int i=0;i<5;i++)
        {
            float z=94.4f+4.3f*i;
            Dynamic(Deck("FlipRed",-1.6f,8.5f,z,2.8f,3),GymDynamicPlatform.PlatformMode.Flip);
            var blue=Dynamic(Deck("FlipBlue",1.6f,8.5f,z,2.8f,3),GymDynamicPlatform.PlatformMode.Flip);
            blue.blue=true;
            Coin(new V(i%2==0?-1.6f:1.6f,8.5f,z)+up);
        }
        Flag(4,0,8.5f,117,6);

        // 大籃球滾道。
        Deck("DeckAlley",0,8.5f,129.2f,6.4f,18);
        for(int i=0;i<3;i++)
        {
            var r=new Roller{body=Copy("GiantBall",transform),phase=i*2.1f,home=new(0,9.65f,124+5*i)};
            rollers.Add(r);
            Line(new V(i%2==0?2:-2,8.5f,122+5*i)+up,new V(i%2==0?2:-2,8.5f,125.5f+5*i)+up,3);
        }
        Coin(new(-2.6f,9.7f,131.6f),true);
        Pad(0,8.5f,140.1f,true);
        Ring(3,0,14.6f,143.3f,3.1f/2.25f);
        finish=Group("Scoreboard",new(0,12,147.8f));
        Copy("Finish",finish);

        // 漂在紫霧上的器材，讓場景不只有一條路。
        var random=new System.Random(11);
        for(int i=0;i<15;i++)
        {
            var b=Copy("GiantBall",transform);
            float s=.45f+.45f*(float)random.NextDouble();
            b.localScale=V.one*s;
            toys.Add((b,new V((i%2==0?-1:1)*(4.6f+1.6f*(float)random.NextDouble()),.25f,6+i*9.6f),s));
        }
        Hide("GiantBall","Star","Coin","Hoop","Finish","FlagPole","FlagCloth","Pad","PadCap","PadGold","PadGoldCap","DeckRun","DeckLift","DeckCrumble","DeckMove","FlipRed","FlipBlue","DeckAlley","Podium","DeckFlag0","DeckFlag1","DeckFlag2","DeckFlag3","DeckFlag4");

        lava=Card("Goo",Sheet(new(-13,0,-10),new(13,0,-10),new(13,0,160),new(-13,0,160)),Keep(new Material(Resources.Load<Shader>("LibraryGoo")))).transform;
        var sky=Glow(8,Color.white,Resources.Load<Texture2D>("LibDay"));
        for(int s=-1;s<=1;s+=2)
            for(int i=0;i<6;i++) Card("Day",Sheet(new(s*30,-12,-60+60*i),new(s*30,-12,60*i),new(s*30,46,60*i),new(s*30,46,-60+60*i)),sky);
        dust=Puffs("Dust",new Color(.55f,.52f,.46f),.5f,.55f,1.6f,-.05f);
        shine=Puffs("Shine",new Color(1.7f,1.2f,.4f),.5f,.26f,4.5f,.4f,"LibStar");
        goo=Puffs("Splash",new Color(.50f,.20f,.70f),.9f,.9f,5,.9f);
        confetti=Puffs("Confetti",new Color(.95f,.95f,1),4.5f,.22f,10,.3f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.35f,.2f),new Color(.2f,.9f,.9f));
        Air(new Color(.34f,.40f,.62f),new Color(.30f,.19f,.34f),new Color(.52f,.66f,.90f),.0030f,new Color(1.50f,1.27f,.95f),.80f);
    }

    internal void Score(int i)
    {
        hoopGlow[i].SetColor("_Tint",new Color(.15f,1.6f,1.8f));
        hoopBody[i].SetColor("_Tint",new Color(.18f,1.7f,9f));
        hoopPop[i]=1;
        cheer=1;
        Burst(shine,rings[i].position,26);
    }

    internal void Raise(int i)
    {
        flagCloth[i].SetColor("_Tint",new Color(.20f,1.05f,.95f));
        flagWave=1;
        cheer=.8f;
        Burst(shine,cloths[i].position+V.up*.4f+V.right*.7f,14);
    }

    internal void Flip()
    {
        blueTurn=!blueTurn;
        foreach(var d in decks) if(d.mode==GymDynamicPlatform.PlatformMode.Flip) d.Solid=d.blue==blueTurn;
    }

    internal void ResetFlip() { blueTurn=false; Flip(); }

    internal void ClearPurpleFogFloor()
    {
        var p=Deck("Podium",finish.localPosition.x,10,finish.localPosition.z+2.2f,4,3);
        p.gameObject.SetActive(true);
        cheer=3;
    }

    internal void Animate(float winTime,float dt)
    {
        float t=Time.time;
        cheer=Mathf.MoveTowards(cheer,.16f,dt*.7f);
        flagWave=Mathf.MoveTowards(flagWave,0,dt);
        for(int i=0;i<3;i++) crowd[i].localPosition=crowdSeat[i]+V.up*(.26f*Mathf.Min(1.3f,cheer)*Mathf.Abs(Mathf.Sin(t*6+i*1.05f)));
        for(int i=0;i<4;i++)
        {
            hoopPop[i]=Mathf.MoveTowards(hoopPop[i],0,dt*1.8f);
            rings[i].localScale=V.one*(1+.16f*Mathf.Sin(hoopPop[i]*Mathf.PI*3)*hoopPop[i]);
            rings[i].GetChild(0).localRotation=Quaternion.Euler(0,0,t*22);
            hoopGlow[i].SetFloat("_Emit",1.5f+.6f*Mathf.Sin(t*5+i));
        }
        for(int i=0;i<5;i++) cloths[i].localRotation=Quaternion.Euler(0,14*Mathf.Sin(t*2.4f+i)-8,3*Mathf.Sin(t*5+i));
        foreach(var k in pickups)
        {
            if(k.taken)
            {
                if(k.pop<=0) continue;
                k.pop-=dt*2.6f;
                k.body.localPosition+=V.up*dt*3;
                k.body.localScale=V.one*Mathf.Max(0,k.pop);
                k.body.Rotate(0,1100*dt,0);
                if(k.pop<=0) k.body.gameObject.SetActive(false);
                continue;
            }
            k.body.localRotation=Quaternion.Euler(0,t*(k.star?80:170)+k.home.z*24,0);
            k.body.localPosition=k.home+V.up*(k.star?.16f:.06f)*Mathf.Sin(t*2.5f+k.home.z);
        }
        foreach(var r in rollers)
        {
            float old=r.x, w=t*1.25f+r.phase;
            r.x=2.05f*Mathf.Sin(w);
            r.body.localPosition=r.home+new V(r.x,.12f*Mathf.Abs(Mathf.Cos(w*2)),0);
            r.body.GetChild(0).Rotate(0,0,-(r.x-old)/1.15f*Mathf.Rad2Deg,Space.World);
        }
        for(int i=0;i<toys.Count;i++)
        {
            var (body,home,s)=toys[i];
            body.localPosition=home+new V(.25f*Mathf.Sin(t*.6f+i),.16f*Mathf.Sin(t*1.4f+i*2)-(winTime>0?.4f*Mathf.Min(1,winTime):0),0);
            body.localRotation=Quaternion.Euler(16*Mathf.Sin(t*.9f+i),i*50+t*9,12*Mathf.Cos(t*.8f+i));
        }
        if(winTime<0) return;
        lava.localPosition=V.down*winTime*.45f;
        if(winTime<3.5f && Random.value<dt*9) Burst(confetti,finish.position+new V(Random.Range(-5f,5f),Random.Range(2f,5f),Random.Range(-7f,0)),22);
    }
}
}
