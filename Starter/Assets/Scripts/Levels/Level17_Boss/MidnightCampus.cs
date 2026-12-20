using UnityEngine;

namespace MingChuan.Level17_FinalBoss
{
internal sealed partial class FinalBossEntity
{
    static readonly Color Ink=new Color32(29,19,62,255), Iris=new Color32(133,68,190,255),
        Cream=new Color32(255,235,187,255), Coral=new Color32(247,76,98,255),
        Slate=new Color32(68,51,111,255), Aqua=new Color32(89,224,223,255);

    Transform Orb(Vector3 p,Vector3 size,Color color,Transform parent=null) =>
        Fold(p,size,color,parent,PrimitiveType.Sphere);

    // A night owl proctor wearing a mortarboard and a reversible exam visor.
    Transform Scholar()
    {
        Orb(new(0,4,0),new(4.8f,5.4f,2.4f),Ink,body);
        Orb(new(0,4,-.23f),new(4.5f,5.1f,2.2f),Plum,body);
        Orb(new(0,4,-.62f),new(3.2f,4.1f,1.5f),Iris,body);
        for(int i=-2;i<=2;i++)
            Fold(new(i*.63f,2.3f+.12f*Mathf.Abs(i),-.9f),new(.88f,1.15f,.26f),Ink,body)
                .localRotation=Quaternion.Euler(0,0,45);
        Orb(new(0,7,0),new(6,4.4f,2.6f),Ink,body);
        Orb(new(0,7,-.18f),new(5.8f,4.15f,2.5f),Iris,body);
        var visor=Group("監考眼鏡",Vector3.zero);
        visor.SetParent(body,false);
        visor.localPosition=new(0,7,-1.3f);
        for(int s=-1;s<=1;s+=2)
        {
            Orb(new(s*1.06f,6.95f,-1.12f),new(3.04f,3.05f,.89f),Cream,body);
            Orb(new(s*1.15f,7,-1.5f),new(1.84f,1.94f,.4f),Ink,body);
            Orb(new(s*1.1f,6.99f,-1.66f),new(1.17f,1.24f,.2f),Gold,body);
            Orb(new(s,6.96f,-1.76f),new(.62f,.94f,.1f),Ink,body);
            Orb(new(s-.13f,7.19f,-1.82f),new(.32f,.32f,.08f),Color.white,body);
            Orb(new(s*1.88f,6.15f,-1.51f),new(.61f,.25f,.11f),Coral,body);
            Fold(new(s*1.32f,7.68f,-1.87f),new(2.5f,.37f,.23f),Ink,body)
                .localRotation=Quaternion.Euler(0,0,22*s);
            Fold(new(s*1.03f,5.05f,-1.32f),new(2.25f,.49f,.13f),Coral,body)
                .localRotation=Quaternion.Euler(0,0,19*s);
            Fold(new(s*.99f,4.79f,-1.35f),new(2.2f,.12f,.13f),Gold,body)
                .localRotation=Quaternion.Euler(0,0,19*s);
            for(int i=0;i<3;i++)
                Orb(new(s*(2.25f+i*.26f),7.88f+i*.35f,-.11f),
                    new(1.12f,.98f,.8f),i==2?Violet:Plum,body);
            for(int i=0;i<24;i++)
            {
                float a=i*15*Mathf.Deg2Rad;
                Fold(new(s*1.15f+1.08f*Mathf.Cos(a),1.08f*Mathf.Sin(a),-.79f),
                    new(.102f,.31f,.07f),Gold,visor).localRotation=Quaternion.Euler(0,0,15*i);
            }
        }
        Fold(new(0,0,-.79f),new(.38f,.14f,.1f),Gold,visor);
        Fold(new(0,6.37f,-1.94f),new(.67f,.67f,.57f),Gold,body).localRotation=Quaternion.Euler(0,45,45);
        Fold(new(0,8.74f,0),new(3.55f,.86f,2.5f),Ink,body);
        Fold(new(0,8.48f,0),new(3.6f,.13f,2.54f),Gold,body);
        Fold(new(0,9.19f,0),new(4.45f,.28f,4.45f),Ink,body).localRotation=Quaternion.Euler(0,45,0);
        Fold(new(2.88f,8.31f,-.2f),new(.09f,1.73f,.09f),Gold,body);
        Orb(new(2.88f,7.53f,-.2f),new(.31f,.39f,.31f),Gold,body);
        Fold(new(2.88f,7.11f,-.2f),new(.31f,.53f,.31f),Coral,body);
        return visor;
    }

    void BuildNight()
    {
        Orb(new(-14,12,33),new(10,10,1),Cream);
        var rand=new System.Random(1701);
        for(int i=0;i<72;i++)
        {
            float x=rand.Next(-31,32), y=rand.Next(6,23);
            Fold(new(x,y,32),Vector3.one*(.05f+.04f*(i%4)),i%3==0?Gold:Cream)
                .localRotation=Quaternion.Euler(0,0,45);
        }
        for(int i=-7;i<=7;i++)
        {
            float h=rand.Next(4,10);
            Fold(new(i*4,h*.5f,27),new(4,h,3),i%2==0?Slate:Ink);
            Fold(new(i*4,h,27),new(4.1f,.15f,3.2f),Iris);
            for(int k=0;k<8;k++)
                Fold(new(i*4-1.35f+k%4*.91f,h-1-k/4*1.5f,25.45f),new(.56f,.84f,.05f),
                    rand.Next(4)==0?Cream:Plum);
        }
        Fold(new(0,-.23f,9),new(80,.2f,60),Ink);
        for(int i=-1;i<11;i++)
            Fold(new(0,-.007f,2*i),new(25,.003f,.04f),Slate);
        for(int s=-1;s<=1;s+=2)
        {
            Fold(new(s*10.65f,.01f,9),new(.1f,.02f,23),Gold);
            Fold(new(s*11.8f,.4f,9),new(.42f,.8f,23),Slate);
            for(int j=0;j<6;j++)
            {
                float z=j*4-1;
                Fold(new(s*11.8f,1.2f,z),new(.7f,2.4f,.7f),Ink);
                Fold(new(s*11.8f,2.57f,z),new(.79f,.75f,.79f),Cream);
                Fold(new(s*11.8f,3,z),new(1,.16f,1),Coral);
                Orb(new(s*14,3,z),new(4.9f,6,5),j%2==0?Plum:Slate);
            }
            for(int i=0;i<4;i++)
                Fold(new(s*10,.45f+i*3,20),new(1.35f,.24f,1.35f),Gold);
            Fold(new(s*10,10,20),new(2.5f,.55f,2.5f),Ink);
            Fold(new(s*10,7,19.35f),new(.61f,3.6f,.1f),Coral);
            Fold(new(s*10,7,19.24f),new(.44f,.44f,.1f),Cream)
                .localRotation=Quaternion.Euler(0,0,45);
        }
        for(int i=0;i<48;i++)
        {
            var q=Quaternion.Euler(0,7.5f*i,0);
            Fold(new Vector3(0,.003f,7.5f)+q*Vector3.forward*3,new(.35f,.01f,.06f),i%6==0?Gold:Aqua)
                .localRotation=q;
        }
    }
}
}
