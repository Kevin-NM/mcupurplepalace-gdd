using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using static MingChuan.Level06_Library.LibMath;

namespace MingChuan.Level06_Library
{
/// 門後四個區域各自的規則。
public sealed partial class LibrarySim
{
    // ---------------------------------------------------------------- 迴轉書庫：鐘一響，整排書架滑到下一個位置
    public const float Beat=12, Hold=8.6f; public float mazeClock; public bool cardRead; public float cardShow; public readonly int answer; public readonly bool[] wrong=new bool[6];
    int Phase => (int)(mazeClock/Beat)%4; float Within => mazeClock%Beat;
    /// 書架正在滑動，聲音很大，這時候可以跑。
    public bool Sliding => Within>=Hold; public float SlideLeft => Math.Clamp((Beat-Within)/(Beat-Hold),0,1); public float UntilSlide => Math.Max(0,Hold-Within);
    public float Gap(int row) { var g=map.rows[row].gaps; return Lerp(g[Phase],g[(Phase+1)%4],Smooth((Within-Hold)/(Beat-Hold))); }
    public float NextGap(int row) => map.rows[row].gaps[(Phase+1)%4];
    bool InGap(V p) { for(int r=0;r<map.rows.Length;r++) if(Math.Abs(p.X-map.rows[r].x)<.9f && Math.Abs(p.Z-Gap(r))<map.gapWidth/2-.25f) return true; return false; }
    public V FindPos(int i) { var f=map.finds[i]; var r=map.rows[f.row]; return new V(r.x+f.side*.52f,1.38f,Gap(f.row)+f.off); }
    public bool FindOut(int i) { float z=FindPos(i).Z; return !wrong[i] && z>-.6f && z<11.6f; }
    void TickMaze()
    {
        cardShow-=Dt; if(Room!=Hall.Maze) return;
        float was=Within; mazeClock+=Dt; if(was<Hold-1.3f && Within>=Hold-1.3f) Say("maze_chime"); if(was<Hold && Within>=Hold) Say("maze_slide");
    }
    void TouchMaze()
    {
        if(Room!=Hall.Maze) return;
        if(Near(new V(-7.5f,1.0f,.05f),2.1f,38)) Look(Aimed.Catalogue,0);
        if(carrying<0 && !returned[(int)Tome.Index]) for(int i=0;i<map.finds.Length;i++) if(FindOut(i) && Near(FindPos(i),2.1f,24)) Look(Aimed.Guess,i);
    }
    void Guess(int i)
    {
        if(i==answer) { Take((int)Tome.Index); return; }
        wrong[i]=true; Say("sneeze",FindPos(i)); Noise(FindPos(i),8,2.2f); tip=Hint.Wrong;
    }

    // ---------------------------------------------------------------- 老閱覽室：每塊地板都會叫，閃電之後的雷聲會蓋掉一切
    public float stormClock,pull; public int stormIndex; public bool passage;
    public const float FlashLead=1.0f; public bool BigNext => map.storms[stormIndex%map.storms.Length].big>0; float Rumble => BigNext?4.4f:2.4f; float Wait => stormIndex==0?3.2f:map.storms[stormIndex%map.storms.Length].wait;
    /// 還剩幾秒雷聲，0 是沒有。
    public float Thunder { get { if(Room!=Hall.Storm) return 0; float t=stormClock-Wait-FlashLead; return t>=0 && t<Rumble?Rumble-t:0; } }
    public float ThunderPart => Thunder/Rumble; public float SinceFlash => stormClock-Wait;
    V LapBook { get { var g=map.listeners[2]; return new V(g.path[0].x+.34f,1.0f,g.path[0].z-.22f); } }
    void TickStorm()
    {
        if(Room!=Hall.Storm) return; float was=stormClock; stormClock+=Dt; float t=Wait;
        if(was<t && stormClock>=t) Say("flash"); if(BigNext && was<t+.4f && stormClock>=t+.4f) Say("flash"); if(was<t+FlashLead && stormClock>=t+FlashLead) Say(BigNext?"thunder_big":"thunder");
        if(stormClock>=t+FlashLead+Rumble) { stormClock=0; stormIndex++; }
    }
    void TouchStorm(Pad k)
    {
        if(Room!=Hall.Storm || returned[(int)Tome.Storm] || carrying==(int)Tome.Storm) return;
        bool near=carrying<0 && Near(LapBook,2.0f,34); if(near) Look(Aimed.Pull,0);
        if(aimed!=Aimed.Pull || !k.Hold) { pull=Math.Max(0,pull-Dt*.25f); return; }
        float was=pull; pull+=Dt/1.4f; if((int)(was*4)!=(int)(pull*4)) { Say("pull",LapBook); Noise(LapBook,4.5f,1.5f); }
        if(pull>=1) { passage=true; Take((int)Tome.Storm); Say("curtain",new V(-1.8f,1.4f,30.8f)); }
    }

    // ---------------------------------------------------------------- 彩窗室：光穿過玻璃會染色，照到鏡子會轉彎，水晶花只吃自己的顏色
    public readonly float[] mirrorYaw=new float[3],mirrorGoal=new float[3],bloom=new float[3]; public readonly bool[] bloomed=new bool[3]; public float glassBook; public V mothPos; public bool mothSettled; float mothWait,mothIdle;
    public readonly List<(V p,int color)> beamPath=new(); public int litFlower=-1; public bool mothBlocks;
    public bool AllBloomed => bloomed[0] && bloomed[1] && bloomed[2];
    void TickGlass()
    {
        for(int i=0;i<3;i++) mirrorYaw[i]=Toward(mirrorYaw[i],mirrorGoal[i],Dt*34);
        litFlower=-1; mothBlocks=false; beamPath.Clear(); if(Room!=Hall.Glass) return;
        if(Focused) Trace(); TickMoth();
        for(int i=0;i<3;i++)
        {
            if(bloomed[i]) continue; bool on=litFlower==i; if(on && Flat(mothPos,new V(map.flowers[i].x,0,map.flowers[i].z))<.8f && !mothSettled) { mothBlocks=true; on=false; }
            bloom[i]=Math.Clamp(bloom[i]+Dt*(on?1/1.5f:-.4f),0,1); if(on && bloom[i]>=1) { bloomed[i]=true; Say("bloom_"+(i+1),new V(map.flowers[i].x,1.4f,map.flowers[i].z)); }
        }
        if(AllBloomed) { float was=glassBook; glassBook=Math.Min(1,glassBook+Dt/2.4f); if(was<.3f && glassBook>=.3f) Say("glass_done"); }
    }
    void Trace()
    {
        var a=Aim; float flat=MathF.Sqrt(a.X*a.X+a.Z*a.Z); beamPath.Add((Eye,-1)); if(flat<.2f) return;
        float dx=a.X/flat,dz=a.Z/flat,drop=a.Y/flat,y=Eye.Y,x=pos.X,z=pos.Z,total=0; int color=-1,last=-1;
        for(int step=0;step<9;step++)
        {
            float best=24-total; int what=-1,which=0;
            foreach(var (x0,z0,x1,z1,h) in Blocks(Hall.Glass)) if(h>1.3f) { float t=Slab(x,z,dx,dz,x0,z0,x1,z1); if(t<best) { best=t; what=0; } }
            if(drop<0) { float t=y/-drop; if(t<best) { best=t; what=0; } } else if(drop>0) { float t=(6.5f-y)/drop; if(t<best) { best=t; what=0; } }
            for(int i=0;i<3;i++)
            {
                float t=Line(map.panes[i].x,map.panes[i].z,map.panes[i].yaw,map.panes[i].w/2); if(last!=10+i && t<best && High(t,.55f,2.35f)) { best=t; what=1; which=i; }
                t=Line(map.mirrors[i].x,map.mirrors[i].z,mirrorYaw[i],.60f); if(last!=20+i && t<best && High(t,.8f,2.3f)) { best=t; what=2; which=i; }
                float ex=map.flowers[i].x-x,ez=map.flowers[i].z-z,along=ex*dx+ez*dz,off=Math.Abs(ex*dz-ez*dx); if(along>.2f && along<best && off<.52f*wide && High(along,.9f,2.1f)) { best=along; what=3; which=i; }
            }
            x+=dx*best; z+=dz*best; y+=drop*best; total+=best; beamPath.Add((new V(x,y,z),color)); spot=new V(x,0,z); if(what<=0) return;
            if(what==1) { int c=map.panes[which].color; if(color>=0 && color!=c) return; color=c; last=10+which; }
            else if(what==2) { float n=mirrorYaw[which]*Deg,nx=MathF.Sin(n),nz=MathF.Cos(n),d=2*(dx*nx+dz*nz); dx-=d*nx; dz-=d*nz; last=20+which; }
            else { float f=map.flowers[which].yaw*Deg; if(color==map.flowers[which].color && -(dx*MathF.Sin(f)+dz*MathF.Cos(f))>.45f) litFlower=which; return; }
        }
        bool High(float t,float lo,float hi) { float h=y+drop*t; return h>lo && h<hi; }
        float Line(float cx,float cz,float facing,float half)
        {
            float nx=MathF.Sin(facing*Deg),nz=MathF.Cos(facing*Deg),v=dx*nx+dz*nz; if(Math.Abs(v)<.03f) return 1e9f; float t=((cx-x)*nx+(cz-z)*nz)/v; if(t<.05f) return 1e9f;
            float px=x+dx*t-cx,pz=z+dz*t-cz; return px*px+pz*pz<half*half?t:1e9f;
        }
    }
    void TickMoth()
    {
        if(mothSettled) return; var home=new V(map.moth.x,1.5f,map.moth.z); var lamp=new V(map.nightlamp.x,1.5f,map.nightlamp.z); bool lure=Focused && Flat(spot,mothPos)<7;
        mothWait=lure?mothWait+Dt:0; mothIdle=lure?0:mothIdle+Dt; V to=mothWait>.35f?new V(spot.X,1.5f,spot.Z):mothIdle>3.5f?home:mothPos; float left=Flat(to,mothPos); if(left>.05f) { var d=(to-mothPos)/left; mothPos+=d*Math.Min(left,2.5f*Dt); }
        if(Flat(mothPos,lamp)<1.3f) { mothSettled=true; mothPos=lamp; Say("moth_home",lamp); }
    }
    void TouchGlass()
    {
        if(Room!=Hall.Glass) return; for(int i=0;i<3;i++) if(Flat(pos,new V(map.mirrors[i].x,0,map.mirrors[i].z))<1.7f && Near(new V(map.mirrors[i].x,1.3f,map.mirrors[i].z),2.3f,40)) Look(Aimed.Mirror,i);
    }
    void Crank(int i,int way) { if(Math.Abs(mirrorGoal[i]-mirrorYaw[i])>16) return; mirrorGoal[i]+=15*way; var at=new V(map.mirrors[i].x,.9f,map.mirrors[i].z); Say("crank",at); Noise(at,4,1.5f); }

    // ---------------------------------------------------------------- 地下書庫：吃光的鎖，和最後一本愛捉弄人的書
    public float lockCharge; public bool gateOpen,lockCovered; public Prank prank; public int den,escapes; public V dawnPos,dawnFrom; public float prankClock=3,stare; public bool shy,chase;
    public V DenPos(int i) { var d=map.dens[i]; return new V(d.x,map.deep+1.35f,d.z); }
    public V DenFront(int i,float far) { var d=map.dens[i]; return DenPos(i)+new V(MathF.Sin(d.yaw*Deg)*far,0,MathF.Cos(d.yaw*Deg)*far); }
    void TickVault()
    {
        if(Room!=Hall.Vault || carrying==(int)Tome.Dawn || returned[(int)Tome.Dawn]) return;
        if(!gateOpen)
        {
            var at=new V(map.lamp.x,map.deep+map.lamp.y,map.lamp.z); lockCovered=false; foreach(var e in ears) if(e.kind==EarKind.Worm && e.room==Hall.Vault && Flat(e.pos,at)<1.35f) lockCovered=true;
            bool on=!lockCovered && Lit(at,9,13); lockCharge=Math.Clamp(lockCharge+Dt*(on?1/2.2f:-.25f),0,1); if(lockCharge>=1) { gateOpen=true; Say("gate",new V(0,map.deep+1.4f,-12.2f)); }
            return;
        }
        prankClock-=Dt; bool bright=Lit(dawnPos,11,8.5f); shy=prank==Prank.Hiding && bright && prankClock<=0;
        switch(prank)
        {
            case Prank.Hiding: stare=Math.Max(0,stare-Dt); if(prankClock<=0 && !bright) { prank=Prank.Peeking; prankClock=7; Say("giggle",dawnPos,1.5f); } break;
            case Prank.Peeking:
                if(bright) { stare+=Dt; if(stare>.55f) Startle(); } else { stare=Math.Max(0,stare-Dt*.5f); if(prankClock<=0) { prank=Prank.Hiding; prankClock=1.2f; } } break;
            case Prank.Fleeing:
                float t=Math.Clamp(1-prankClock/1.6f,0,1),k=Smooth(t); var b=DenPos(den); var mid=(dawnFrom+b)/2+new V(0,.7f,0); mid.X*=.4f; dawnPos=V.Lerp(V.Lerp(dawnFrom,mid,k),V.Lerp(mid,b,k),k);
                if(t>=1) { prank=Prank.Hiding; prankClock=1.4f; dawnPos=b; } break;
            case Prank.Dizzy: var f=DenFront(den,.95f); dawnPos=V.Lerp(dawnPos,f+new V(0,.05f*MathF.Sin(clock*3),0),1-MathF.Exp(-5*Dt)); if(prankClock<=0) { escapes=1; Startle(); } break;
        }
    }
    void Startle()
    {
        stare=0; if(prank!=Prank.Dizzy && ++escapes>=3) { prank=Prank.Dizzy; prankClock=11; Say("dizzy",dawnPos,1.3f); Noise(dawnPos,7,1,true); return; }
        // 牠一邊笑一邊逃，夢遊的警衛會往那邊走。
        Say("flutter",dawnPos,1.3f); Noise(dawnPos,8,1,true); prank=Prank.Fleeing; prankClock=1.6f; dawnFrom=dawnPos; int old=den; float score=-1; for(int i=0;i<map.dens.Length;i++) { if(i==old) continue; float d=Flat(DenPos(i),pos),s=(d>4 && d<15?10:0)+(float)dice.NextDouble()*4; if(s>score) { score=s; den=i; } }
    }
    /// 天快亮了：整座地下都在響，這一段可以放心跑。
    void StartChase(bool again)
    {
        chase=true; if(!again) Say("chase"); else Put(new V(0,map.deep,-17.6f),0); int n=0;
        foreach(var e in ears) if(e.room==Hall.Vault) { e.alert=0; e.bump=again?.6f:1.2f; e.hasGoal=false; if(e.kind==EarKind.Worm) { e.pos=new V(n++==0?-8.4f:8.4f,map.deep,-25.4f); e.yaw=0; } else if(again) e.pos=new V(0,map.deep,-24.6f); }
    }
    void TickChase()
    {
        if(!chase) return; if(carrying!=(int)Tome.Dawn) { chase=false; return; }
        if(pos.Z>-2.2f) { chase=false; Say("escaped"); foreach(var e in ears) if(e.room==Hall.Vault) Settle(e); }
    }

    // ---------------------------------------------------------------- 中途離開再進來
    public sealed class Kept { public bool[] returned,plates,wrong,bloomed; public bool cardRead,passage,gateOpen,moth; public int scolds,seed; public float portrait,clock; public float[] spot; public int carrying=-1, papers; }
    public Kept Keep(int seed) => new(){returned=(bool[])returned.Clone(),plates=(bool[])plates.Clone(),wrong=(bool[])wrong.Clone(),bloomed=(bool[])bloomed.Clone(),cardRead=cardRead,passage=passage,gateOpen=gateOpen,moth=mothSettled,scolds=scolds,seed=seed,portrait=portrait,clock=clock};
    public void Restore(Kept k)
    {
        Array.Copy(k.returned,returned,Books); Array.Copy(k.plates,plates,plates.Length); Array.Copy(k.wrong,wrong,wrong.Length); Array.Copy(k.bloomed,bloomed,3); cardRead=k.cardRead; passage=k.passage; gateOpen=k.gateOpen; scolds=k.scolds; portrait=k.portrait>0?1:0; clock=k.clock; if(k.spot!=null) { Put(new V(k.spot[0],k.spot[1],k.spot[2]),k.spot[3]); carrying=k.carrying; papers=0; foreach(var w in wads) if(papers<k.papers && !w.held) { w.held=true; papers++; } }
        for(int i=0;i<3;i++) if(bloomed[i]) bloom[i]=1; if(AllBloomed) glassBook=1; if(k.moth) { mothSettled=true; mothPos=new V(map.nightlamp.x,1.5f,map.nightlamp.z); } if(returned[(int)Tome.Dawn]) prank=Prank.Caught;
    }
}
}
