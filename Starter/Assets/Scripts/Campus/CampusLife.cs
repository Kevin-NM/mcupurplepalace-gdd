using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Random=UnityEngine.Random;

namespace MingChuan.CampusCore
{
    /// 走近才會發現的小事：會讓路打招呼的同學、一靠近就飛走的鳥、可以踢的球、池裡的魚。沒有任務，也不計數。
    internal sealed class CampusLife : MonoBehaviour
    {
        sealed class Walker { internal Transform root,body,shade; internal float at,speed,side,phase,wait; internal int kind,line; internal bool greeted; internal V spot; internal float yaw; internal bool sits; }
        sealed class Bird { internal Transform t,l,r; internal V home,from,to; internal float phase,air=-1,turn; internal int flock; }
        sealed class Toy { internal Rigidbody body; internal V home; internal bool foot; internal float still; }
        CampusStage stage;
        CampusCast cast;
        CampusZones zones;
        readonly List<Walker> walkers=new();
        readonly List<Bird> birds=new();
        readonly List<Toy> toys=new();
        readonly List<(Transform t,float r,float w,float p,V c)> koi=new();
        readonly List<(Transform t,float a,float r,float h)> clouds=new();
        readonly List<(Transform t,Transform l,Transform r,V home,float p)> flutter=new();
        readonly List<(Transform t,V a,V b,float age,float life)> planes=new();
        V[] road; float[] length;
        Transform rainbow; readonly Transform[] seats=new Transform[2]; readonly float[] swing=new float[2],push=new float[2];
        ParticleSystem petals,sparks,gold;
        float throwAt,bang,goalAt=-9;
        static readonly V[] Flocks={new(-6,0,17),new(-21,0,24),new(20,0,8),new(-24,0,102),new(-43.5f,0,80),new(2.5f,0,118)};
        static readonly string[] Early={"咳咳……霧好濃，你也來早八？","那棟屋頂的東西，平常會動喔。","按 M 可以看地圖，別走丟了。","正門那團東西，好像在睡覺……","我室友被困在泡泡裡了！","聽說淨化五區，正門就會打開。"};
        static readonly string[] Late={"燈亮了耶，謝謝你！","鳥都回來了。","今天的雲好好看。","等等一起去二餐？","圖書館的金燈晚上會轉喔。","慢慢走，不趕早八。"};
        static readonly string[] Party={"全校都乾淨了！放學！","你看，彩虹！","學長姐說這叫傳說中的好天氣。","期末結束！我們去圓環拍照！"};

        internal void Begin(CampusStage s)
        {
            stage=s; cast=GetComponent<CampusCast>(); zones=GetComponent<CampusZones>();
            road=s.plan.road.Select(p=>new V(p.x,0,p.y)).ToArray(); length=new float[road.Length];
            for(int i=1;i<road.Length;i++) length[i]=length[i-1]+V.Distance(road[i],road[i-1]);
            People(); Birds(); Toys(); Pond(); Sky(); Swings();
            petals=s.Puffs("Petals",new Color(1,.72f,.80f),6,.13f,.5f,.03f,"LibBitPetal"); var e=petals.emission; e.enabled=true; e.rateOverTime=7; var m=petals.main; m.loop=true; var sh=petals.shape; sh.shapeType=ParticleSystemShapeType.Box; sh.scale=new V(7,1,7); petals.transform.position=new V(-7.6f,11,93.4f); petals.Play();
            sparks=s.Puffs("Fireworks",new Color(1,.8f,.5f),1.9f,.55f,15,.25f); gold=s.Puffs("Goal",new Color(1,.92f,.6f),2.6f,.18f,7,.4f,"LibCard");
            Mist();
        }

        // ---------------------------------------------------------------- 同學
        void People()
        {
            for(int i=0;i<9;i++) Kid(i%5,new Walker{at=length[^1]*(.04f+i*.105f),speed=(i%2==0?1:-1)*Random.Range(.85f,1.25f),side=(i%2==0?1:-1)*Random.Range(1.5f,2.3f)});
            foreach(var (k,x,z,yaw) in new[]{(1,-8.2f,31.9f,200f),(3,-9.9f,33.8f,80f),(0,2.4f,37.6f,250f),(2,20.0f,88.0f,0f),(4,22.4f,97.6f,180f),(0,14.6f,5.8f,150f),(4,-4.6f,8.2f,40f),(1,-3.2f,9.6f,220f),(2,-29.0f,102.6f,130f)})
                Kid(k,new Walker{sits=true,spot=new V(x,0,z),yaw=yaw});
        }
        void Kid(int kind,Walker w)
        {
            w.kind=kind; w.phase=walkers.Count*1.3f; w.line=walkers.Count*2;
            w.root=stage.Group("Classmate",V.zero,stage.world); w.body=cast.Puppet("Kid"+kind,w.root); w.body.localScale=V.one*.62f;
            // 雨天的紙傘
            const int n=8; var v=new List<V>{V.up*.34f}; var c=new List<Color>{Color.white}; var t=new List<int>(); var ink=new[]{new Color(.90f,.24f,.22f),new Color(.96f,.70f,.18f),new Color(.16f,.52f,.62f),new Color(.86f,.42f,.60f),new Color(.30f,.54f,.26f)}[kind];
            for(int i=0;i<n;i++) for(int q=0;q<2;q++) { float a=2*Mathf.PI*(i+q)/n; v.Add(new V(Mathf.Cos(a)*.62f,0,Mathf.Sin(a)*.62f)); c.Add(i%2==0?ink:new Color(.95f,.92f,.84f)); if(q==1) t.AddRange(new[]{0,v.Count-1,v.Count-2}); }
            var m=stage.Hold(new Mesh{name="Umbrella",vertices=v.ToArray(),colors=c.ToArray(),triangles=t.ToArray(),uv=new Vector2[v.Count]}); m.RecalculateNormals();
            w.shade=stage.Card("Umbrella",m,stage.Paper("LibCloth"),w.root).transform; w.shade.localPosition=new V(.22f,1.72f,0); walkers.Add(w);
        }
        V Along(float d,out V dir)
        {
            d=Mathf.Clamp(d,0,length[^1]-.01f); int i=System.Array.BinarySearch(length,d); if(i<0) i=~i; i=Mathf.Clamp(i,1,road.Length-1);
            dir=(road[i]-road[i-1]).normalized; return V.Lerp(road[i-1],road[i],(d-length[i-1])/Mathf.Max(.001f,length[i]-length[i-1]));
        }
        void Walk(float dt,V player)
        {
            bool rain=WeatherRules.Current.rain; var lines=stage.fog.party>.5f?Party:stage.fog.Life>.45f?Late:Early;
            foreach(var w in walkers)
            {
                V p; float yaw; float hop;
                w.phase+=dt;
                if(w.sits) { p=w.spot; yaw=w.yaw; hop=.03f*Mathf.Abs(Mathf.Sin(w.phase*2.2f)); }
                else
                {
                    if(w.wait<=0) w.at+=w.speed*dt; if(w.at>length[^1]-6 || w.at<4) { w.speed=-w.speed; w.at=Mathf.Clamp(w.at,4.01f,length[^1]-6.01f); w.side=-w.side; }
                    p=Along(w.at,out var dir); p+=new V(dir.z,0,-dir.x)*w.side; dir*=Mathf.Sign(w.speed); yaw=Mathf.Atan2(-dir.x,-dir.z)*Mathf.Rad2Deg; hop=.10f*Mathf.Abs(Mathf.Sin(w.phase*5.4f));
                }
                p.y=stage.plan.Height(p.x,p.z)+(new Vector2(p.x,p.z-12).sqrMagnitude<128?.04f:0); var to=player-p; to.y=0; float d=to.magnitude;
                if(d<2.9f && !PurificationDirector.Playing)
                {
                    w.wait=1.2f; if(!w.greeted) { w.greeted=cast.Greet(w.root,1.95f,lines[w.line%lines.Length]); if(w.greeted) w.line+=3; }
                }
                else if(d>7) w.greeted=false;
                w.wait-=dt;
                if(w.wait>0) { yaw=Mathf.Atan2(-to.x,-to.z)*Mathf.Rad2Deg; hop=.13f*Mathf.Abs(Mathf.Sin(w.phase*7))*Mathf.Clamp01(w.wait*2); }
                w.root.position=p; w.root.rotation=Paper(p,yaw,w.root.rotation,dt);
                w.body.localPosition=V.up*hop; w.body.localRotation=Q.Euler(0,0,(w.sits&&w.wait<=0?3:7)*Mathf.Sin(w.phase*(w.sits?2.2f:5.4f)));
                w.shade.gameObject.SetActive(rain);
            }
        }

        /// 紙偶只有一面有畫，所以永遠把正面留給鏡頭，走路時往前進的方向側一點。
        internal static Q Paper(V at,float yaw,Q now,float dt)
        {
            var cam=Camera.main; if(!cam) return now;
            var to=at-cam.transform.position; float see=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg,lean=Mathf.Clamp(Mathf.DeltaAngle(see,yaw),-34,34);
            if(Mathf.Abs(Mathf.DeltaAngle(see,yaw))>120) lean*=.5f;
            return Q.Slerp(now,Q.Euler(0,see+lean,0),1-Mathf.Exp(-10*dt));
        }

        // ---------------------------------------------------------------- 鳥
        void Birds()
        {
            Mesh Tri(Color c,params V[] v) { var t=new int[v.Length]; for(int i=0;i<t.Length;i++) t[i]=i; var k=new Color[v.Length]; System.Array.Fill(k,c); var m=stage.Hold(new Mesh{vertices=v,triangles=t,colors=k,uv=new Vector2[v.Length]}); m.RecalculateNormals(); return m; }
            var paper=stage.Paper("LibPaper"); Color white=new(.95f,.93f,.88f),grey=new(.62f,.66f,.74f);
            Mesh Body(Color c)=>Tri(c,new V(0,.10f,-.16f),new V(.05f,.10f,0),new V(0,.03f,0),new V(0,.10f,-.16f),new V(0,.03f,0),new V(-.05f,.10f,0),new V(0,.16f,.12f),new V(.05f,.10f,0),new V(0,.03f,0),new V(0,.16f,.12f),new V(0,.03f,0),new V(-.05f,.10f,0),new V(0,.16f,.12f),new V(-.05f,.10f,0),new V(.05f,.10f,0),new V(0,.10f,-.16f),new V(-.05f,.10f,0),new V(.05f,.10f,0),new V(0,.14f,.20f),new V(.025f,.17f,.11f),new V(-.025f,.17f,.11f));
            Mesh Wing(Color c,float s)=>Tri(c,new V(0,0,.07f),new V(0,0,-.09f),new V(s*.26f,.02f,-.05f));
            var a=(Body(white),Wing(white,1),Wing(white,-1)); var b=(Body(grey),Wing(grey,1),Wing(grey,-1));
            for(int f=0;f<Flocks.Length;f++) for(int i=0;i<6;i++)
            {
                var c=(i+f)%3==0?b:a; var o=Flocks[f]+new V(Random.Range(-1.6f,1.6f),0,Random.Range(-1.6f,1.6f)); o.y=stage.plan.Height(o.x,o.z)+.03f;
                var t=stage.Card("Bird",c.Item1,paper,stage.world).transform; t.localScale=V.one*1.35f; var r=stage.Card("R",c.Item2,paper,t).transform; var l=stage.Card("L",c.Item3,paper,t).transform; r.localPosition=new V(.03f,.11f,0); l.localPosition=new V(-.03f,.11f,0);
                birds.Add(new Bird{t=t,l=l,r=r,home=o,phase=Random.value*9,flock=f,turn=Random.Range(0,360f)});
            }
            for(int i=0;i<12;i++)
            {
                var col=new[]{new Color(.98f,.72f,.24f),new Color(.92f,.46f,.70f),new Color(.96f,.96f,.98f),new Color(.40f,.66f,.96f)}[i%4]; var z=stage.plan.doors[i]; var h=new V(z.x,0,z.z)+Q.Euler(0,z.face,0)*new V(3.2f,0,2.4f); h.y=stage.plan.Height(h.x,h.z)+.9f;
                var t=stage.Group("Butterfly",h,stage.world); var r=stage.Card("R",Wing(col,.55f),paper,t).transform; var l=stage.Card("L",Wing(col,-.55f),paper,t).transform; flutter.Add((t,l,r,h,i*1.9f));
            }
        }
        void Fly(float dt,V player)
        {
            float reach=PlayerContext.IsRunning?6.5f:3.8f;
            for(int f=0;f<Flocks.Length;f++)
            {
                bool scare=(new V(player.x,0,player.z)-Flocks[f]).sqrMagnitude<reach*reach;
                foreach(var b in birds)
                {
                    if(b.flock!=f) continue;
                    if(scare && b.air<0 && Random.value<dt*9) { b.air=0; stage.sound.Play("flock"); b.from=b.t.position; var away=(b.from-player); away.y=0; b.to=b.from+away.normalized*Random.Range(13,22)+new V(Random.Range(-6,6f),Random.Range(9,14f),Random.Range(-6,6f)); }
                    b.phase+=dt;
                    if(b.air>=0)
                    {
                        b.air+=dt; const float go=2.6f,stay=11; float flap=Mathf.Sin(b.phase*26)*55;
                        V p=b.air<go?V.Lerp(b.from,b.to,Mathf.SmoothStep(0,1,b.air/go)):b.air<go+stay?b.to+new V(Mathf.Sin(b.phase*.8f)*7,Mathf.Sin(b.phase*1.3f),Mathf.Cos(b.phase*.8f)*7)-new V(0,0,7):V.Lerp(b.to,b.home,Mathf.SmoothStep(0,1,(b.air-go-stay)/go));
                        if(b.air>go+stay*.8f && b.air<go+stay && (player-b.home).sqrMagnitude<90) b.air-=dt;       // 人還在就不下來
                        b.l.localScale=b.r.localScale=V.one; var d=p-b.t.position; if(d.sqrMagnitude>1e-6f) b.t.rotation=Q.Slerp(b.t.rotation,Q.LookRotation(d),1-Mathf.Exp(-8*dt)); b.t.position=p; b.l.localRotation=Q.Euler(0,0,-flap); b.r.localRotation=Q.Euler(0,0,flap);
                        if(b.air>2*go+stay) { b.air=-1; b.t.position=b.home; }
                    }
                    else
                    {
                        float peck=Mathf.Repeat(b.phase,2.4f)<.5f?35*Mathf.Abs(Mathf.Sin(b.phase*13)):0; if(Random.value<dt*.35f) { b.turn+=Random.Range(-90,90f); var n=b.home+Q.Euler(0,b.turn,0)*V.forward*.5f; if((n-Flocks[f]).magnitude<3) { n.y=stage.plan.Height(n.x,n.z)+.03f; b.home=n; } }
                        b.t.position=V.MoveTowards(b.t.position,b.home,dt*.8f); b.t.rotation=Q.Slerp(b.t.rotation,Q.Euler(peck,b.turn,0),1-Mathf.Exp(-9*dt)); b.l.localRotation=Q.Euler(0,0,52); b.r.localRotation=Q.Euler(0,0,-52); b.l.localScale=b.r.localScale=new V(.62f,1,1.5f);
                    }
                }
            }
            for(int i=0;i<flutter.Count;i++)
            {
                var (t,l,r,h,p)=flutter[i]; bool on=zones.fronts[i].wake>.9f; t.gameObject.SetActive(on); if(!on) continue;
                float a=Time.time*.7f+p,k=38+34*Mathf.Sin(Time.time*17+p); t.position=h+new V(Mathf.Sin(a)*1.5f,.35f*Mathf.Sin(a*2.3f),Mathf.Cos(a*.8f)*1.1f); t.rotation=Q.Euler(0,a*50,0); l.localRotation=Q.Euler(0,0,-k); r.localRotation=Q.Euler(0,0,k);
            }
        }

        // ---------------------------------------------------------------- 可以踢的球
        void Toys()
        {
            var kick=PlayerContext.Root?PlayerContext.Root.gameObject.AddComponent<CampusKick>():null; if(kick) kick.life=this;
            Transform Copy(string fbx,string part,float size)
            {
                foreach(var f in Resources.Load<GameObject>(fbx).GetComponentsInChildren<MeshFilter>()) if(f.name==part)
                {
                    var g=new GameObject(part,typeof(MeshFilter),typeof(MeshRenderer)).transform; g.SetParent(stage.world,false); g.GetComponent<MeshFilter>().sharedMesh=f.sharedMesh; g.GetComponent<MeshRenderer>().sharedMaterials=f.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>stage.Paper(m.name)).ToArray();
                    g.localScale=V.one*size/f.sharedMesh.bounds.size.x; return g;
                }
                return null;
            }
            void Ball(string fbx,string part,float size,float x,float z,float mass,float bounce,bool foot)
            {
                var g=Copy(fbx,part,size); if(!g) return;
                var h=new V(x,stage.plan.Height(x,z)+size*.6f,z); g.position=h;
                var c=g.gameObject.AddComponent<SphereCollider>(); c.center=g.GetComponent<MeshFilter>().sharedMesh.bounds.center; c.radius=g.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x; c.sharedMaterial=stage.Hold(new PhysicsMaterial{bounciness=bounce,dynamicFriction=.4f,staticFriction=.4f,bounceCombine=PhysicsMaterialCombine.Maximum});
                var b=g.gameObject.AddComponent<Rigidbody>(); b.mass=mass; b.linearDamping=.25f; b.angularDamping=.6f; b.interpolation=RigidbodyInterpolation.Interpolate; b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                toys.Add(new Toy{body=b,home=h,foot=foot});
            }
            Ball("SoccerCast","Football",.46f,-21,30,.4f,.62f,true); Ball("SoccerCast","Football",.46f,-18.4f,38,.4f,.62f,true); Ball("SoccerCast","Football",.46f,-23.5f,21,.4f,.62f,true);
            Ball("Moving","HoopBall",.48f,-44,70.5f,.5f,.78f,false); Ball("Moving","HoopBall",.48f,-47,72.5f,.5f,.78f,false); Ball("GymCast","RollBall",1.5f,24.5f,11.5f,.8f,.7f,false);
        }
        internal string Where() => string.Join(" ",toys.Select(t=>t.body.name+t.body.position.ToString("F1")+t.home.ToString("F1")));
        internal void Kick(Rigidbody b,V dir,bool run)
        {
            foreach(var t in toys) if(t.body==b) { dir.y=0; b.linearVelocity=V.Lerp(b.linearVelocity,dir.normalized*(run?10.5f:5.2f)+V.up*(run?3.6f:1.3f),.9f); t.still=0; stage.sound.Play("kick",run?1:.65f,0,b.mass>.7f?.75f:1); return; }
        }
        void Roll(float dt,V player)
        {
            foreach(var t in toys)
            {
                var p=t.body.position; t.still+=t.body.linearVelocity.sqrMagnitude<.05f?dt:-t.still;
                bool lost=p.y<stage.plan.Height(p.x,p.z)-1.5f || p.x<-55 || p.x>33 || p.z<-15.4f || p.z>141;
                if(t.foot && Time.time>goalAt+2 && Mathf.Abs(p.x+21)<2.9f && (p.z>46.0f && p.z<48 || p.z<14 && p.z>12))
                {
                    goalAt=Time.time; PaintedStage.Burst(gold,p+V.up*1.2f,70); stage.sound.Play("goal",Mathf.Clamp01(14/(p-player).magnitude)); t.still=0; t.body.linearVelocity*=.2f;
                }
                if(lost || t.still>25 && (p-player).sqrMagnitude>400 && (p-t.home).sqrMagnitude>4 || t.foot && Time.time>goalAt+2.2f && Time.time<goalAt+2.4f && Mathf.Abs(p.z-30)>15.5f)
                { t.body.linearVelocity=t.body.angularVelocity=V.zero; t.body.position=t.home; t.body.transform.position=t.home; t.still=0; }
            }
        }

        // ---------------------------------------------------------------- 魚、雲、鞦韆、紙飛機
        Transform Bit(string fbx,string part,float size)
        {
            foreach(var f in Resources.Load<GameObject>(fbx).GetComponentsInChildren<MeshFilter>()) if(f.name==part)
            {
                var pivot=stage.Group(part,V.zero,stage.world); var g=new GameObject("Paper",typeof(MeshFilter),typeof(MeshRenderer)).transform; g.SetParent(pivot,false); g.localRotation=Q.Euler(0,180,0)*f.transform.rotation; g.localScale=V.one*size;
                g.GetComponent<MeshFilter>().sharedMesh=f.sharedMesh; g.GetComponent<MeshRenderer>().sharedMaterials=f.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>stage.Paper(m.name)).ToArray(); return pivot;
            }
            return stage.Group(part,V.zero,stage.world);
        }
        void Pond()
        {
            float y=stage.plan.At(ZoneId.Garden).y+.02f;
            for(int i=0;i<7;i++) koi.Add((Bit("GardenBits","Koi",.9f),1.0f+.42f*i,(i%2==0?1:-1)*.38f,i*2.1f,new V(i%2==0?-19.6f:-11.2f,y,91)));
            for(int i=0;i<9;i++) { var l=Bit("GardenBits",i%3==0?"LotusFlower":"LotusLeaf",i%3==0?.9f:.42f); float a=i*.72f+.3f; l.position=new V(-15.8f+Mathf.Cos(a)*6.6f,y+.03f,91+Mathf.Sin(a)*2.6f); l.rotation=Q.Euler(0,i*77,0); }
        }
        void Sky()
        {
            for(int i=0;i<18;i++)
            {
                if(!stage.parts.TryGetValue("Cloud"+i%6,out var src)) break;
                var pivot=stage.Group("Drift",V.zero,stage.world); var g=Instantiate(src.gameObject,pivot).transform; g.localPosition=V.zero; g.localRotation=src.rotation; clouds.Add((pivot,i*20+Random.Range(-7,7f),Random.Range(205,290f),Random.Range(44,104f))); pivot.localScale=V.one*Random.Range(1.1f,2.4f);
            }
            for(int i=0;i<6;i++) if(stage.parts.TryGetValue("Cloud"+i,out var c)) c.gameObject.SetActive(false);
            stage.parts.TryGetValue("Rainbow",out rainbow);
        }
        void Swings()
        {
            float x=20,z=68.6f,y=stage.plan.Height(x,z);
            var wood=stage.Paper("LibWood"); var cube=GameObject.CreatePrimitive(PrimitiveType.Cube); var box=cube.GetComponent<MeshFilter>().sharedMesh; cube.SetActive(false); Destroy(cube);
            for(int i=0;i<2;i++)
            {
                seats[i]=stage.Group("Swing",new V(x-1.2f+2.4f*i,y+2.95f,z),stage.world);
                void Part(V p,V s) { var g=stage.Card("Bar",box,wood,seats[i]).transform; g.localPosition=p; g.localScale=s; g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; }
                Part(new V(0,-2.35f,0),new V(.85f,.07f,.34f)); Part(new V(-.38f,-1.17f,0),new V(.035f,2.35f,.035f)); Part(new V(.38f,-1.17f,0),new V(.035f,2.35f,.035f));
            }
        }
        void Mist()
        {
            var card=stage.Square(1); var paint=stage.Film(1,new Color(.40f,.20f,.70f,.62f)); paint.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibSoft"));
            foreach(var f in zones.fronts)
                for(int i=0;i<5;i++)
                {
                    float r=f.id is ZoneId.Side or ZoneId.Stop?6:9; var p=f.at+f.right*Random.Range(-r,r)+f.outward*Random.Range(.5f,5.5f); p.y=stage.plan.Height(p.x,p.z)+Random.Range(.6f,1.7f); var g=stage.Card("Mist",card,paint,stage.world).transform; g.position=p; g.localScale=V.one*Random.Range(3.4f,6.2f);
                }
        }

        void Update()
        {
            if(!stage.Awake_) return;
            float dt=Time.deltaTime,time=Time.time; var player=PlayerContext.Root?PlayerContext.Root.position:V.down*99;
            Walk(dt,player); Fly(dt,player); Roll(dt,player);
            foreach(var (t,r,w,p,c) in koi) { float a=time*w+p; t.position=c+new V(Mathf.Cos(a)*r*1.05f,0,Mathf.Sin(a)*r*.62f); t.rotation=Q.Euler(0,-a*Mathf.Rad2Deg+(w>0?180:0)+8*Mathf.Sin(time*6+p),0); }
            foreach(var (t,a,r,h) in clouds) { float b=(a+time*.32f)*Mathf.Deg2Rad; t.position=new V(-12+Mathf.Sin(b)*r,h,60+Mathf.Cos(b)*r); t.rotation=Q.Euler(0,b*Mathf.Rad2Deg,0); }
            for(int i=0;i<2;i++)
            {
                // 走過去撞一下，鞦韆會盪起來
                var s=seats[i].position+V.down*2.35f; if(new Vector2(player.x-s.x,player.z-s.z).magnitude<.75f) push[i]+=dt*Mathf.Sign(s.z-player.z)*260; push[i]-=(swing[i]*9+push[i]*.35f)*dt; swing[i]=Mathf.Clamp(swing[i]+push[i]*dt,-48,48); seats[i].rotation=Q.Euler(-swing[i]-2.5f*Mathf.Sin(time*1.3f+i),0,0);
            }
            if(time>throwAt)
            {
                throwAt=time+Random.Range(2.4f,4.2f); var a=new V(15.4f,1.7f,6.6f); var b=new V(Random.Range(24,31f),.12f,Random.Range(4.4f,10.5f)); planes.Add((Bit("BeastProps","Plane",.32f),a,b,0,2.9f));
            }
            for(int i=planes.Count-1;i>=0;i--)
            {
                var (t,a,b,age,life)=planes[i]; age+=dt; if(age>life+5) { Destroy(t.gameObject); planes.RemoveAt(i); continue; }
                float k=Mathf.Min(1,age/life); V At(float q)=>V.Lerp(a,b,q)+V.up*(2.4f*Mathf.Sin(q*Mathf.PI)*(1-.35f*q))+V.forward*.5f*Mathf.Sin(q*7); var p=At(k); t.position=p; if(k<1) t.rotation=Q.LookRotation(At(Mathf.Min(1,k+.02f))-p)*Q.Euler(0,0,16*Mathf.Sin(age*4)); planes[i]=(t,a,b,age,life);
            }
            bool all=stage.fog.Life>.999f; stage.fog.party=Mathf.MoveTowards(stage.fog.party,all?1:0,dt*.4f); if(rainbow) rainbow.gameObject.SetActive(all);
            if(all && time>bang) { bang=time+Random.Range(.7f,2.0f); var m=sparks.main; m.startColor=Color.HSVToRGB(Random.value,.55f,1); PaintedStage.Burst(sparks,new V(Random.Range(-40,28f),Random.Range(34,48f),Random.Range(60,125f)),46); }
        }
    }

    /// 角色控制器推不動剛體，碰到球時補一腳。
    internal sealed class CampusKick : MonoBehaviour
    {
        internal CampusLife life;
        float last;
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if(!life || !hit.rigidbody || hit.rigidbody.isKinematic || Time.time<last+.18f) return;
            last=Time.time;
            life.Kick(hit.rigidbody,hit.moveDirection.sqrMagnitude>.01f?hit.moveDirection:transform.forward,PlayerContext.IsRunning);
        }
    }
}
