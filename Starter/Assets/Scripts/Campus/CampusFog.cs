using UnityEngine;

namespace MingChuan.CampusCore
{
    /// 一張俯視小圖記著哪裡被紫霧佔著。所有校園著色器都問它，所以淨化時顏色、花、燈、窗會一起從門口往外醒過來。
    internal sealed class CampusFog : MonoBehaviour
    {
        const int W=112,D=184,N=17;
        CampusPlan plan;
        Texture2D map;
        readonly Color[] pixels=new Color[W*D];
        float[] own,cover,far;                                       // 每格屬於各區多少、離門口多遠
        readonly float[] radius=new float[N];                        // 淨化波走到哪裡，負值代表還生病
        readonly bool[] clean=new bool[N];
        bool dirty=true;
        float life,shown;
        internal float party;
        internal float Life => shown;
        const float Edge=62;

        internal void Begin(CampusPlan p)
        {
            plan=p;
            map=new Texture2D(W,D,TextureFormat.RGBAHalf,false,true){name="Campus fog",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            own=new float[W*D*N]; far=new float[W*D*N]; cover=new float[W*D];
            for(int i=0;i<N;i++) radius[i]=-1;
            for(int j=0;j<D;j++) for(int k=0;k<W;k++)
            {
                float x=p.x0+(k+.5f)/W*(p.nx-1),z=p.z0+(j+.5f)/D*(p.nz-1);
                int at=j*W+k; float most=0;
                for(int i=0;i<N;i++)
                {
                    var d=p.doors[i];
                    var q=Quaternion.Euler(0,-d.face,0)*new Vector3(x-d.bx,0,z-d.bz);
                    float b=new Vector2(Mathf.Max(0,Mathf.Abs(q.x)-d.bw/2),Mathf.Max(0,Mathf.Abs(q.z)-d.bd/2)).magnitude,e=Vector2.Distance(new(x,z),new(d.x,d.z));
                    float near=Mathf.Min(b,e*.75f);                    // 離建築的牆、離門口
                    float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(d.reach,1.2f,near));
                    most=Mathf.Max(most,w);
                    own[at*N+i]=Mathf.Exp(-near*near*.09f);
                    far[at*N+i]=e;
                }
                cover[at]=most;
                pixels[at]=new Color(0,0,p.Height(x,z),1);
            }
            Shader.SetGlobalVector("_CampBox",new Vector4(p.x0,p.z0,1f/(p.nx-1),1f/(p.nz-1)));
            Shader.SetGlobalTexture("_CampFog",map);
            Paint();
        }

        /// now=true 直接是結果（讀檔、新遊戲），否則從門口開始擴散。
        internal void Set(ZoneId id,bool isClean,bool now)
        {
            int i=(int)id-1;
            if(clean[i]==isClean && !now) return;
            clean[i]=isClean;
            radius[i]=!isClean?-1:now?Edge:0;
            int n=0;
            foreach(var c in clean) if(c) n++;
            life=n/(float)N;
            if(now) shown=life;
            dirty=true;
        }
        internal bool Clean(ZoneId id) => clean[(int)id-1];
        /// 淨化波是否已經掃過離門口這麼遠的地方。
        internal bool Reached(ZoneId id,float metres) => clean[(int)id-1] && radius[(int)id-1]>=metres;

        internal float Sick(Vector3 p)
        {
            int k=Mathf.Clamp((int)((p.x-plan.x0)/(plan.nx-1)*W),0,W-1),j=Mathf.Clamp((int)((p.z-plan.z0)/(plan.nz-1)*D),0,D-1);
            return pixels[j*W+k].r;
        }

        void Paint()
        {
            for(int at=0;at<W*D;at++)
            {
                if(cover[at]<=0) continue;
                float sum=0,sick=0,flash=0;
                for(int i=0;i<N;i++)
                {
                    float o=own[at*N+i],s=radius[i]<0?1:0;
                    if(radius[i]>=0 && radius[i]<Edge)
                    {
                        float e=far[at*N+i]-radius[i];
                        s=Mathf.Clamp01(e/3+.5f);
                        flash+=o*Mathf.Exp(-e*e*.5f);
                    }
                    sum+=o; sick+=o*s;
                }
                pixels[at].r=sick/Mathf.Max(sum,.0001f)*cover[at];
                pixels[at].g=Mathf.Min(1,flash/Mathf.Max(sum,.0001f)*1.4f)*cover[at];
            }
            map.SetPixelData(pixels32(),0);
            map.Apply(false,false);
            dirty=false;
        }
        ushort[] buffer;
        ushort[] pixels32()
        {
            buffer??=new ushort[W*D*4];
            for(int i=0;i<pixels.Length;i++)
            {
                buffer[i*4]=Mathf.FloatToHalf(pixels[i].r); buffer[i*4+1]=Mathf.FloatToHalf(pixels[i].g);
                buffer[i*4+2]=Mathf.FloatToHalf(pixels[i].b); buffer[i*4+3]=15360;
            }
            return buffer;
        }

        void Update()
        {
            bool moving=false;
            for(int i=0;i<N;i++) if(radius[i]>=0 && radius[i]<Edge) { radius[i]=Mathf.Min(Edge,radius[i]+Time.deltaTime*(9+radius[i]*.55f)); moving=true; }
            if(moving || dirty) Paint();
            shown=Mathf.MoveTowards(shown,life,Time.deltaTime*.05f);
            float wet=WeatherRules.Current.rain?1:WeatherRules.Current.fog?.75f:0;
            Shader.SetGlobalVector("_CampLife",new Vector4(shown,.55f+.45f*Mathf.Max(wet,1-shown),wet,party));
            var p=PlayerContext.Root?PlayerContext.Root.position:Vector3.down*99;
            Shader.SetGlobalVector("_CampWind",new Vector4(wet>.5f?1.7f:1,p.x,p.z,p.y));
        }

        void OnDestroy() { if(map) Destroy(map); }
    }
}
