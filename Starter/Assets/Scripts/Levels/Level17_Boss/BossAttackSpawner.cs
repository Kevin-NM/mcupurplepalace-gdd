using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
namespace MingChuan.Level17_FinalBoss
{
internal sealed class BossAttackSpawner
{
    readonly FinalBossEntity boss;
    readonly Transform ring, beam, ball;
    float radius, speed, timer, angle;
    int sequence;
    bool gold, returning, crossed;
    Vector3 velocity;
    public bool Ready { get; private set; }
    public BossAttackSpawner(FinalBossEntity boss)
    {
        this.boss = boss;
        ring = boss.Group("考卷震波",new(0,.225f,17.5f));
        for(int i=0;i<96;i++)
        {
            var q = Quaternion.Euler(0,3.75f*i,0);
            boss.Fold(q*Vector3.forward,new(.068f,.45f,.014f),FinalBossEntity.Violet,ring).localRotation=q;
        }
        beam = boss.Fold(Vector3.zero,new(.7f,7,.7f),FinalBossEntity.Violet);
        ball = boss.Group("壓力球",Vector3.zero);
        boss.Fold(Vector3.zero,Vector3.one*1.25f,FinalBossEntity.Violet,ball,PrimitiveType.Sphere);
        boss.Fold(Vector3.zero,Vector3.one*1.35f,FinalBossEntity.Gold,ball,PrimitiveType.Sphere);
    }

    public void Reset()
    {
        ring.gameObject.SetActive(false);
        beam.gameObject.SetActive(false);
        ball.gameObject.SetActive(false);
        timer=2;
        sequence=0;
        angle=-1.5f;
        Ready=false;
    }

    public void Wave(float rate)
    {
        speed=rate;
        crossed=false;
        radius=.1f;
        ring.gameObject.SetActive(true);
        boss.Sound(0);
    }

    public bool Tick(int phase,float dt,Transform eye,bool click,System.Action damage)
    {
        var player=eye.position-Vector3.up*1.6f;
        timer-=dt;
        if (phase==2)
        {
            beam.gameObject.SetActive(true);
            angle+=dt*1.35f;
            beam.localPosition=new(7*Mathf.Sin(angle),3.5f,8+5*Mathf.Cos(angle));
            if(Vector3.Distance(beam.position-Vector3.up*3.5f,player)<1.05f) damage();
        }
        if(timer<=0 && !ball.gameObject.activeSelf)
        {
            if(phase==3 && sequence<2) Wave(7);
            if(phase==1)
            {
                if(sequence%4==0) Wave(7);
                else
                {
                    gold=sequence%4==3;
                    ball.GetChild(0).gameObject.SetActive(!gold);
                    ball.GetChild(1).gameObject.SetActive(gold);
                    ball.position=boss.Face;
                    ball.gameObject.SetActive(true);
                    returning=false;
                    velocity=(eye.position-ball.position).normalized*(gold ? 4 : 7);
                    boss.Sound(2);
                }
            }
            sequence++;
            timer=phase==3 ? 3.4f : 3.8f;
        }
        if(ring.gameObject.activeSelf)
        {
            radius+=dt*speed;
            ring.localScale=new(radius,1,radius);
            Vector3 delta=player-ring.position;
            if(!crossed && radius>=new Vector2(delta.x,delta.z).magnitude)
            {
                crossed=true;
                if(delta.y<.225f) damage();
            }
            if(radius>22) ring.gameObject.SetActive(false);
        }
        Ready=false;
        if(!ball.gameObject.activeSelf) return false;
        if(returning)
        {
            ball.position=Vector3.MoveTowards(ball.position,boss.Face,22*dt);
            if(Vector3.Distance(ball.position,boss.Face)>.2f) return false;
            ball.gameObject.SetActive(false);
            boss.Sound(1);
            return true;
        }
        ball.position+=velocity*dt;
        var offset=ball.position-eye.position;
        Ready=gold && offset.magnitude<=5 && Vector3.Dot(offset.normalized,eye.forward)>.92f;
        if(click && Ready)
        {
            returning=true;
            boss.Sound(2);
        }
        else if(offset.magnitude<.87f || ball.localPosition.y<0 || ball.localPosition.z< -2)
        {
            if(offset.magnitude<.87f) damage();
            ball.gameObject.SetActive(false);
        }
        return false;
    }
}
}
