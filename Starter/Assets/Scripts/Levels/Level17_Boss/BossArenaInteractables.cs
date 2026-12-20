using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
namespace MingChuan.Level17_FinalBoss
{
internal sealed class BossArenaInteractables
{
    readonly FinalBossEntity boss;
    readonly Transform lamps, cannon, crowd, plane, gate;
    readonly Transform[] lights = new Transform[2], beams = new Transform[2];
    readonly Transform[] petals = new Transform[100];
    public bool Exposed => beams[0].gameObject.activeSelf && beams[1].gameObject.activeSelf;
    public bool Mounted {get; private set;}
    public BossArenaInteractables(FinalBossEntity boss,int count)
    {
        this.boss=boss;
        var dark = new Color(.11f,.07f,.21f);
        for(int i=-6;i<=6;i++)
            boss.Fold(new(i*2,-.11f,9),new(1.98f,.2f,23),i%2==0 ? dark : new Color(.16f,.1f,.26f));
        gate=boss.Fold(new(0,10,20),new(23,1,1),FinalBossEntity.Gold);
        lamps=boss.Group("探照燈",Vector3.zero);
        crowd=boss.Group("同學會",Vector3.zero);
        cannon=boss.Group("七彩巨砲",new(0,0,7.5f));
        plane=boss.Group("紙飛機",new(0,2,7.5f));
        for(int i=0;i<2;i++)
        {
            int sign=i*2-1;
            boss.Fold(new(sign*10,5,20),new(1,10,1),FinalBossEntity.Plum);
            lights[i]=boss.Fold(new(sign*7.5f,1,11),new(1,2,1),Color.cyan,lamps);
            boss.Fold(new(sign*3.75f,.02f,6.25f),new(.18f,.04f,12),Color.cyan,lamps)
                .localRotation=Quaternion.Euler(0,sign*38,0);
            beams[i]=boss.Fold(new(sign*3.75f,2.5f,13.6f),new(.3f,.3f,9.5f),Color.yellow,lamps);
            beams[i].LookAt(boss.Target);
            boss.Fold(new(sign*.58f,0,0),new(1,.1f,3),Color.white,plane)
                .localRotation=Quaternion.Euler(0,-sign*24,sign*20);
        }
        for(int i=0;i<7;i++)
            boss.Fold(new(0,.13f*i,0),new(3-i*.15f,.08f,3-i*.15f),Color.HSVToRGB(i/7f,.8f,1),cannon);
        for(int i=0;i<count;i++)
        {
            float x=(i%2==0 ? -1 : 1)*(2+i/2);
            boss.Fold(new(x,.85f,2),new(.76f,1.7f,.2f),Color.HSVToRGB(i/(float)count,.65f,1),crowd);
            boss.Fold(new(x,2,2),new(.65f,.65f,.35f),new Color(1,.84f,.64f),crowd);
        }
        for(int i=0;i<petals.Length;i++)
            petals[i]=boss.Fold(Vector3.zero,new(.28f,.08f,.4f),Color.HSVToRGB(i%10*.1f,.55f,1));
    }
    public void Reset(int phase)
    {
        foreach(var t in petals) t.gameObject.SetActive(false);
        gate.gameObject.SetActive(false);
        lamps.gameObject.SetActive(phase==2);
        foreach(var t in beams) t.gameObject.SetActive(false);
        cannon.gameObject.SetActive(phase==3);
        crowd.gameObject.SetActive(phase==3);
        plane.gameObject.SetActive(false);
        Mounted=false;
    }
    public string Interact(Vector3 pos,bool use,float time,BossAttackSpawner attacks)
    {
        if(lamps.gameObject.activeSelf)
        {
            for(int i=0;i<2;i++)
            {
                if(beams[i].gameObject.activeSelf) continue;
                if(Vector3.Distance(pos,lights[i].position)>2.8f) continue;
                if(use)
                {
                    beams[i].gameObject.SetActive(true);
                    boss.Sound(2);
                    if(!Exposed) attacks.Wave(9);
                    else attacks.Reset();
                }
                return "E   開啟探照燈";
            }
            return "沿青色導線前往左右探照燈，按 E 點亮";
        }
        crowd.localPosition=Vector3.up*Mathf.Abs(Mathf.Sin(time*5))*.45f;
        cannon.localPosition=new(0,Mathf.Max(0,8-time*4),7.5f);
        if(time<7) return "同學聲援！生命全滿   /   跳過兩波震波，前往中央七彩砲台";
        if(Vector3.Distance(pos,cannon.position)>2.9f) return "前往廣場中央七彩砲台";
        if(use) Mounted=true;
        return "E   啟動紙飛機巨砲";
    }

    public void Celebrate(float time)
    {
        plane.gameObject.SetActive(time<1);
        plane.localPosition=new(0,2+3*time,7.5f+10*time);
        if(time<1) return;
        gate.gameObject.SetActive(true);
        float t=time-1;
        for(int i=0;i<petals.Length;i++)
        {
            var p=petals[i];
            p.gameObject.SetActive(true);
            p.localPosition=new(Mathf.Sin(i*7)*t*6,5+t*(i%8)-3*t*t,17-t*(2+i%7));
            p.localRotation=Quaternion.Euler(t*180,i*15,t*130);
        }
    }
}
}
