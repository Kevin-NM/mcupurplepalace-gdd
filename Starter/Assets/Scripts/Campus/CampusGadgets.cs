using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace MingChuan.CampusCore
{
    /// 每一棟屋頂上的大型主題裝置。被紫霧佔著時幾乎不動，淨化後才活過來。
    internal sealed class CampusGadgets : MonoBehaviour
    {
        CampusStage stage;
        CampusZones zones;
        Transform calm,sad,ball,belt,sticks,octo,pupilL,pupilR,gloveL,gloveR,hoop,owlHead,owlBody,flame,ray,globe,ring,magnet,
            beam,panL,panR,hour,minute,torch,torchRay,stack,goose,bus,crane,wingL,wingR,pen,chain,prize,prizeBase;
        readonly Transform[] folds=new Transform[3],beast=new Transform[6];
        readonly V[] home=new V[3];
        V goosePlace;
        Material rayPaint,torchPaint;
        readonly float[] clock=new float[18];                         // 每區自己的時間，生病時走得很慢

        Transform P(string n) => stage.Pivot(n);

        internal void Begin(CampusStage s,CampusZones z)
        {
            stage=s; zones=z;
            calm=P("Z01_G_Clean"); sad=P("Z01_G_Sick"); ball=P("Z02_G_Ball"); belt=P("Z03_G_Belt"); sticks=P("Z03_G_Sticks");
            octo=P("Z04_G_Octo"); pupilL=P("Z04_G_PupilL"); pupilR=P("Z04_G_PupilR"); gloveL=P("Z04_G_GloveL"); gloveR=P("Z04_G_GloveR"); hoop=P("Z05_G_Ball");
            owlHead=P("Z06_G_OwlHead"); owlBody=P("Z06_G_OwlBody"); flame=P("Z06_G_Flame"); globe=P("Z07_G_Globe"); ring=P("Z07_G_Ring"); magnet=P("Z08_G_Magnet");
            beam=P("Z10_G_Beam"); panL=P("Z10_G_PanL"); panR=P("Z10_G_PanR"); hour=P("Z11_G_Hour"); minute=P("Z11_G_Minute"); torch=P("Z12_G_Torch");
            stack=P("Z13_G_Stack"); goose=P("Z13_G_Goose"); bus=P("Z15_G_Bus"); crane=P("Z16_G_Crane"); wingL=P("Z16_G_WingL"); wingR=P("Z16_G_WingR");
            pen=P("Z17_G_Pen"); chain=P("Z17_G_Chain"); prize=P("Z17_G_Prize"); prizeBase=P("Z17_G_PrizeBase");
            if(prizeBase) beastRoot=prizeBase.position;
            for(int i=0;i<3;i++) folds[i]=P("Z16_G_Fold"+i);
            string[] b={"Body","Head","PupilL","PupilR","LidL","LidR"};
            for(int i=0;i<6;i++) beast[i]=P("Z17_G_Beast"+b[i]) ?? P("Z17_G_"+b[i]);
            if(goose && stack) goose.SetParent(stack,true);
            if(wingL && crane) { wingL.SetParent(crane,true); wingR.SetParent(crane,true); }
            if(flame) ray=Cone(flame.position,34,5.5f,new Color(1f,.74f,.34f,.16f),out rayPaint);
            if(torch) torchRay=Cone(torch.position,30,6.5f,new Color(1f,.90f,.62f,.20f),out torchPaint);
        }

        /// 光錐從原點沿 +z 射出。
        Transform Cone(V at,float length,float wide,Color color,out Material paint)
        {
            const int n=28;
            var v=new V[(n+1)*2]; var uv=new Vector2[v.Length]; var nm=new V[v.Length]; var t=new int[n*6];
            for(int i=0;i<=n;i++)
            {
                float a=2*Mathf.PI*i/n; var d=new V(Mathf.Cos(a),Mathf.Sin(a),0);
                v[i*2]=d*.8f; v[i*2+1]=d*wide+V.forward*length; nm[i*2]=nm[i*2+1]=d; uv[i*2]=new(i/(float)n,0); uv[i*2+1]=new(i/(float)n,1);
                if(i==n) break;
                int k=i*6,b=i*2; t[k]=b; t[k+1]=b+1; t[k+2]=b+3; t[k+3]=b; t[k+4]=b+3; t[k+5]=b+2;
            }
            paint=stage.Film(2,color);
            var g=stage.Card("Beam",stage.Hold(new Mesh{vertices=v,uv=uv,normals=nm,triangles=t}),paint,stage.world);
            g.transform.position=at;
            return g.transform;
        }

        static float Swing(float t,float speed) => Mathf.Sin(t*speed);

        void Update()
        {
            if(!stage.Awake_) return;
            float dt=Time.deltaTime;
            for(int i=1;i<=17;i++) clock[i]+=dt*Mathf.Lerp(.10f,1,zones.fronts[i-1].wake);
            float W(int i)=>zones.fronts[i-1].wake;
            var eye=Camera.main?Camera.main.transform.position:V.zero;

            if(calm) { bool ok=W(1)>.5f; calm.gameObject.SetActive(ok); sad.gameObject.SetActive(!ok); calm.localScale=new V(1,Mathf.Abs(Mathf.Repeat(clock[1],4.2f)-4.1f)<.07f?.12f:1,1); }
            if(ball)
            {
                float x=5.0f*Swing(clock[2],.55f)*W(2),dip=.10f*x*x*.9f; var r=zones.fronts[1].right;
                ball.position=Origin(ball)+r*x+V.down*Mathf.Max(0,Mathf.Abs(x)-3)*.62f+V.down*(.5f-.5f*Mathf.Cos(Mathf.Min(3,Mathf.Abs(x))))*-.2f;
                ball.rotation=Q.AngleAxis(-x/2.6f*Mathf.Rad2Deg,zones.fronts[1].outward);
            }
            if(belt) belt.rotation=Q.Euler(0,clock[3]*38,0);
            if(sticks) sticks.rotation=Q.AngleAxis(7*Mathf.Max(0,Swing(clock[3],2.2f)),zones.fronts[2].right);
            if(octo)
            {
                float b=Swing(clock[4],2.1f);
                octo.localScale=new V(1-.018f*b,1+.03f*b,1-.018f*b); octo.position=Origin(octo);
                float reach=1.2f*Swing(clock[4],1.3f);
                gloveL.position=Origin(gloveL)+new V(-.5f*reach,1.0f*Swing(clock[4],2.6f),0); gloveR.position=Origin(gloveR)+new V(-.5f*reach,1.0f*Swing(clock[4]+.9f,2.6f),0);
                var aim=(eye-octo.position-V.up*4).normalized*.16f;
                foreach(var p in new[]{pupilL,pupilR}) if(p) p.position=Origin(p)+new V(aim.x,aim.y*.6f+.03f*b*4,0);
            }
            if(hoop)
            {
                // 投進、落到門口上方、再彈回去
                float t=Mathf.Repeat(clock[5]*.42f,1),h=Mathf.Lerp(-.2f,2.7f,1-Mathf.Pow(2*t-1,2)); float s=t<.06f||t>.94f?.86f:1;
                hoop.position=Origin(hoop)+V.up*(W(5)>.05f?h-1.8f:-2.7f); hoop.localScale=new V(2-s,s,2-s); hoop.rotation=Q.Euler(clock[5]*50,0,clock[5]*20);
            }
            if(owlHead)
            {
                float turn=W(6)>.5f?Mathf.Round(Swing(clock[6],.5f)*1.4f)*38:0; owlHead.rotation=Q.Slerp(owlHead.rotation,Q.Euler(W(6)>.5f?0:16,turn,W(6)>.5f?8*Swing(clock[6],.8f):0),1-Mathf.Exp(-6*dt));
                flame.localScale=V.one*(1+.05f*Swing(Time.time,7)+.03f*Swing(Time.time,13));
                ray.rotation=Q.Euler(3,clock[6]*16,0); rayPaint.SetColor("_Color",new Color(1,.74f,.34f,.17f*W(6)));
            }
            if(globe) { globe.rotation=Q.Euler(0,-clock[7]*14,0); ring.rotation=Q.Euler(9*Swing(clock[7],.3f),-clock[7]*34,0); }
            if(magnet) magnet.rotation=Q.Euler(5*Swing(clock[8],.9f),12*Swing(clock[8],.35f),6*Swing(clock[8],.7f));
            if(beam)
            {
                var o=zones.fronts[9].outward; float a=W(10)<.5f?-15:9*Swing(clock[10],.7f); beam.rotation=Q.AngleAxis(a,o);
                foreach(var p in new[]{panL,panR}) { var arm=Origin(p)-beam.position; p.position=beam.position+Q.AngleAxis(a,o)*arm; p.rotation=Q.AngleAxis(3*Swing(clock[10]+arm.x,1.7f),o); }
            }
            if(hour)
            {
                var o=zones.fronts[10].outward; float m,h; var now=System.DateTime.Now;
                if(W(11)>.5f) { m=(now.Minute+now.Second/60f)*6; h=(now.Hour%12)*30+m/12; }
                else { m=354-5*Mathf.Repeat(Time.time*.5f,1)*Mathf.Sign(Swing(Time.time,3)); h=359; }   // 卡在十一點五十九分
                hour.rotation=Q.AngleAxis(-h,o); minute.rotation=Q.AngleAxis(-m,o);
            }
            if(torch)
            {
                var f=zones.fronts[11]; float yaw=38*Swing(clock[12],.42f),pitch=9+5*Swing(clock[12],.77f);
                var turn=Q.AngleAxis(yaw,V.up)*Q.AngleAxis(pitch*W(12)+22*(1-W(12)),-f.right); torch.rotation=turn;
                torchRay.rotation=Q.LookRotation(turn*f.outward); torchRay.position=torch.position+turn*f.outward*1.9f; torchPaint.SetColor("_Color",new Color(1,.90f,.62f,.22f*W(12)));
            }
            if(stack) stack.rotation=Q.Euler(0,0,0)*Q.AngleAxis(2.4f*Swing(clock[13],1.1f),zones.fronts[12].outward)*Q.AngleAxis(1.4f*Swing(clock[13],.8f),zones.fronts[12].right);
            if(bus) { bus.position=Origin(bus)+V.up*(.03f*Mathf.Abs(Swing(clock[15],5))*W(15)); bus.rotation=Q.AngleAxis(.8f*Swing(clock[15],2.5f),V.forward); }
            if(crane)
            {
                crane.position=Origin(crane)+V.up*(.35f*Swing(clock[16],1.6f)*W(16)); float flap=26*Swing(clock[16],3.2f)*W(16)-18*(1-W(16));
                wingL.localRotation=Q.Euler(0,0,-flap); wingR.localRotation=Q.Euler(0,0,flap);
            }
            for(int i=0;i<3;i++) if(folds[i])
            {
                // 生病時整排房子攤平在書頁上，淨化後一排一排彈起來，偶爾像翻書一樣點個頭
                float up=Mathf.Clamp01(W(16)*2.4f-(2-i)*.45f); up=1-Mathf.Pow(1-up,3)*Mathf.Cos(up*9); float nod=Mathf.Max(0,Mathf.Sin(clock[16]*.6f-i*.5f)-.93f)*150;
                folds[i].rotation=Q.Euler(Mathf.LerpUnclamped(82,0,up)+nod,0,0);
            }
            Beast(dt,eye);
        }

        readonly System.Collections.Generic.Dictionary<Transform,V> origins=new();
        V Origin(Transform t) { if(!origins.TryGetValue(t,out var p)) origins[t]=p=t.position; return p; }

        float leave;
        void Beast(float dt,V eye)
        {
            if(!pen) return;
            var f=zones.fronts[16]; float t=Time.time; bool awake=f.open && !f.clean;
            leave=Mathf.MoveTowards(leave,f.clean?1:0,f.clean && f.wake<1?dt*.7f:9);
            chain.gameObject.SetActive(!f.open); chain.rotation=Q.Euler(0,-t*6,0);
            pen.position=Origin(pen)+V.up*(f.open?.25f+.12f*Mathf.Sin(t*1.6f):0); pen.rotation=Q.Euler(0,f.open?t*14:0,0);
            float breath=1+.018f*Mathf.Sin(t*(awake?1.9f:1.0f)),gone=1-Mathf.SmoothStep(0,1,leave);
            for(int i=0;i<6;i++)
            {
                var p=beast[i]; if(!p) continue;
                p.gameObject.SetActive(gone>.03f);
                p.localScale=new V(1,i==0?breath:1,1)*Mathf.Max(.03f,gone);
                p.position=beastRoot+(Origin(p)-beastRoot)*Mathf.Max(.03f,gone)+V.up*((i==0?0:.12f)*Mathf.Sin(t*(awake?1.9f:1.0f))+(awake?0:-.25f*(i==0?0:1)));
                if(i==2||i==3) { var d=eye-p.position; d.y*=.6f; p.position+=d.normalized*(awake?.12f:0); }
                if(i>=4) p.rotation=Q.Euler(awake?(Mathf.Repeat(t,5.3f)<.16f?0:-38):2,0,0);
            }
            if(prize)
            {
                float k=Mathf.SmoothStep(0,1,leave); prize.gameObject.SetActive(k>.02f); prizeBase.gameObject.SetActive(k>.02f);
                prize.localScale=V.one*Mathf.Max(.02f,k); prizeBase.localScale=new V(1,Mathf.Max(.02f,k),1);
                prize.position=Origin(prize)+V.up*(.3f*Mathf.Sin(t*1.1f)); prize.rotation=Q.Euler(6*Mathf.Sin(t*.9f),t*18,10);
            }
        }
        V beastRoot;
    }
}
