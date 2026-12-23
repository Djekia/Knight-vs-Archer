
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class DuelArena
    {
        public Transform Root {get;}
        public float Limit {get;}
        public Venue Venue {get;}
        private readonly Dictionary<Material,List<CombineInstance>> batches=new();
        private readonly List<Transform> banners=new();
        private readonly List<Material> ownedMaterials=new();
        private readonly List<Mesh> ownedMeshes=new();
        private readonly List<Texture2D> textures=new();
        private readonly System.Random random;
        private readonly Mesh cube,sphere,log,crown,boulder;
        private readonly Material timber,iron,cloth,trim,grass;
        private readonly Material[] stones=new Material[7],leaves=new Material[5];
        private ParticleSystem precipitation;
        private Material sky,stoneFloor;
        private readonly List<Transform> supplies=new();
        internal Vector3 FirstSupply=>supplies[0].position;
        public int Seed {get;}
        private bool wooded=>Venue==Venue.PinewoodClearing;

        public DuelArena(Transform parent,DuelSettings rules,int seed)
        {
            Seed=seed;Venue=rules.venue;
            random=new System.Random(seed);
            Limit=Venue switch {Venue.PinewoodClearing=>21,Venue.TournamentGrounds=>19,Venue.AshenRuins=>22,_=>20};
            Root=Group(DuelRules.Venues[(int)Venue],parent);
            cube=Primitive(PrimitiveType.Cube);sphere=Primitive(PrimitiveType.Sphere);
            log=NewMesh(Lathe("Timber log",new (float,float)[]{(.9f,-.5f),(.83f,-.48f),(.67f,.49f),(0,.50f)},1,8));
            crown=NewMesh(Lathe("Irregular fir skirt",new (float,float)[]{(.69f,-.49f),(.99f,-.37f),(.79f,-.23f),(.61f,-.075f),(.37f,.15f),(.06f,.46f),(0,.53f)},.94f,9));
            boulder=NewMesh(Lathe("Broken granite",new (float,float)[]{(.55f,-.38f),(.86f,-.09f),(.77f,.2f),(.46f,.47f),(.04f,.58f)},.83f,7));
            timber=Own("Oak",0x6b513d,.16f);iron=Own("Blacksmith iron",0x3e4441,.30f,.71f);
            cloth=Own("Weathered tournament canvas",0x7d3332,.05f);
            trim=Own("Ornament brass",0xc19b57,.41f,.5f);grass=Own("Autumn grass",wooded?0x646b44u:0x7e7650u,.06f);
            uint[] stoneColors={0x858681,0x75786f,0x8a8273,0x928e80,0x6d706a,0x847c70,0x9a968d};
            uint[] greens={0x344033,0x405042,0x414b37,0x48553e,0x465444};
            var stoneNoise=Grain("Quarried stone",64,146,49);
            for(int i=0;i<stones.Length;i++){stones[i]=Own("Stone variation "+i,stoneColors[i],.13f);stones[i].mainTexture=stoneNoise;}
            for(int i=0;i<leaves.Length;i++)leaves[i]=Own("Fir canopy "+i,greens[i],.10f);
            if(Venue==Venue.CastleCourtyard||Venue==Venue.AshenRuins){
                var ambience=Group("Stone reflections",Root).gameObject.AddComponent<AudioReverbZone>();
                ambience.minDistance=32;ambience.maxDistance=40;
                ambience.reverbPreset=Venue==Venue.CastleCourtyard?AudioReverbPreset.Arena:AudioReverbPreset.Alley;
            }
            Lighting(rules);
            AddGround(rules);
            for(int side=0;side<4;side++){
                ColliderBox("Arena boundary",Site(side,0,1.5f,Limit+.32f),new Vector3(Limit*2+.8f,3.1f,.66f),side*90);
                if(Venue==Venue.CastleCourtyard||Venue==Venue.AshenRuins){
                    Wall(side,Venue==Venue.AshenRuins);
                    // Each wall only receives the local pair of point lights.
                    FinishBatches();
                }
                else Fence(side,Venue==Venue.TournamentGrounds);
            }
            if(Venue==Venue.CastleCourtyard||Venue==Venue.AshenRuins)
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Tower(x*Limit,z*Limit,Venue==Venue.AshenRuins);
            Forestry();
            Ridgeline();
            Scatter();
            if(Venue==Venue.TournamentGrounds||Venue==Venue.AshenRuins)Wagons();
            if(Venue==Venue.CastleCourtyard||Venue==Venue.TournamentGrounds)Lists();
            FlankCover();
            Encampment();
            BardStand();
            FinishBatches();
            if(rules.weather==Weather.Rain||Venue==Venue.AshenRuins) Air(rules);
        }
        private Material Own(string name,uint rgb,float gloss,float metal=0)
        {
            var m=Material(name,Hex(rgb),metal,gloss);ownedMaterials.Add(m);return m;
        }
        private Mesh NewMesh(Mesh value){ownedMeshes.Add(value);return value;}
        private static Mesh Primitive(PrimitiveType type) {
            var o=GameObject.CreatePrimitive(type);o.SetActive(false);
            var mesh=o.GetComponent<MeshFilter>().sharedMesh;Object.Destroy(o);return mesh;
        }
        private float Ran(float a=0,float b=1)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        private Vector3 Site(int side,float x,float y,float z)=>Quaternion.Euler(0,side*90,0)*new Vector3(x,y,z);
        private void Put(Mesh mesh,Material mat,Vector3 p,Vector3 s,float yaw=0,float pitch=0,float roll=0)
        {
            if(!batches.TryGetValue(mat,out var list))batches[mat]=list=new List<CombineInstance>();
            list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,Quaternion.Euler(pitch,yaw,roll),s)});
        }
        private Collider ColliderBox(string name,Vector3 p,Vector3 size,float yaw=0)
        {
            var t=Group(name,Root,p);t.localEulerAngles=new Vector3(0,yaw,0);
            var c=t.gameObject.AddComponent<BoxCollider>();c.size=size;return c;
        }

        private void Lighting(DuelSettings settings)
        {
            bool night=settings.daylight==Daylight.Night, dusk=settings.daylight==Daylight.Dusk;
            var ambient=night?Hex(0x8999c9):Hex(0xbac8ce);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=ambient;
            RenderSettings.ambientEquatorColor=night?Hex(0x384463):Hex(0x746d61);
            RenderSettings.ambientGroundColor=night?Hex(0x14202c):Hex(0x40382d);
            RenderSettings.ambientIntensity=1.10f;
            RenderSettings.fog=settings.fog;
            RenderSettings.fogColor=night?Hex(0x394764):dusk?Hex(0x847477):wooded?Hex(0x899c97):Hex(0x9baaae);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=settings.weather==Weather.Fog?.043f:settings.weather==Weather.Rain?.027f:.014f;
            var baseSky=Resources.Load<Material>("DuelSky");
            if(baseSky){
                sky=new Material(baseSky);ownedMaterials.Add(sky);
                sky.SetColor("_SkyTint",night?Hex(0x414e70):dusk?Hex(0x8e7b8b):Hex(0x8d9da9));
                sky.SetColor("_GroundColor",night?Hex(0x242c42):Hex(0x686459));
                sky.SetFloat("_AtmosphereThickness",dusk?1.45f:night?.71f:.97f);
                sky.SetFloat("_Exposure",night?.28f:settings.weather==Weather.Sunny?1.2f:.76f);
                RenderSettings.skybox=sky;
            }
            var sun=Group("Arena sun",Root).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;sun.color=night?Hex(0xb2c4ff):dusk?Hex(0xffc08a):Hex(0xffe4c5);
            sun.transform.localEulerAngles=new Vector3(dusk?23:41,-48,0);
            sun.intensity=night?.65f:settings.weather==Weather.Sunny?1.36f:1.08f;
            sun.shadows=settings.shadows?LightShadows.Soft:LightShadows.None;
            sun.shadowStrength=.85f;sun.shadowBias=.052f;sun.shadowNormalBias=.27f;
            RenderSettings.sun=sun;
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)DynamicGI.UpdateEnvironment();
        }

        private void AddGround(DuelSettings rules)
        {
            bool paving=Venue==Venue.CastleCourtyard;
            stoneFloor=Own("Arena floor",paving?0x8c8577u:wooded?0x706752u:Venue==Venue.AshenRuins?0x665b53u:0xb99a6bu,
                rules.weather==Weather.Rain?.51f:.2f);
            var texture=FloorTexture(paving,new[]{64,96,192,256}[Mathf.Clamp(rules.textureQuality,0,3)]);
            stoneFloor.mainTexture=texture;
            stoneFloor.mainTextureScale=new Vector2(paving?39:12,paving?39:12);
            var ground=Group("Ground contact",Root,new Vector3(0,-.15f,0));
            var collider=ground.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(Limit*5,.3f,Limit*5);
            Put(cube,stoneFloor,new Vector3(0,-.16f,0),new Vector3(Limit*5,.3f,Limit*5));
            if(paving) {
                for(int i=0;i<130;i++){
                    float x=Ran(-Limit,Limit),z=Ran(-Limit,Limit);
                    if(Mathf.Abs(x)<Limit*.72f&&Mathf.Abs(z)<Limit*.72f&&Ran()<.77f)continue;
                    Put(boulder,stones[i%stones.Length],new Vector3(x,.015f,z),new Vector3(Ran(.08f,.22f),Ran(.022f,.05f),Ran(.07f,.26f)),Ran(0,360));
                }
            }
        }
        private Texture2D FloorTexture(bool paving,int n)
        {
            var t=new Texture2D(n,n,TextureFormat.RGB24,true){name=paving?"Hand-cut sett paving":"Weathered arena earth"};
            var colors=new Color32[n*n];
            // Blend the four corners of a noise patch for a seamless terrain tile.
            float Noise(float u,float v,float f){
                float x=u*f+42,y=v*f+41;
                float a=Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-f,y),u);
                float b=Mathf.Lerp(Mathf.PerlinNoise(x,y-f),Mathf.PerlinNoise(x-f,y-f),u);
                return Mathf.Lerp(a,b,v)-.5f;
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=x/(float)n,v=y/(float)n;
                float py=v*4,px=u*3+(int)py%2*.5f;
                float a=px-Mathf.Floor(px),b=py-Mathf.Floor(py);
                float seam=Mathf.Min(a,1-a,b,1-b);
                float broad=Mathf.Sin(u*18+Mathf.Sin(v*31)*2)+Mathf.Cos(v*22)-Mathf.Sin(u*51+v*38)*.4f;
                int floor=paving?seam<.019f?119:seam<.035f?146:177+(int)(broad*12):164+(int)(Noise(u,v,5)*83+Noise(u,v,22)*46);
                byte value=(byte)Mathf.Clamp(floor+Ran(-21,21),48,247);
                colors[x+y*n]=new Color32(value,(byte)Mathf.Max(0,value-2),(byte)Mathf.Max(0,value-6),255);
            }
            t.SetPixels32(colors);t.Apply();t.wrapMode=TextureWrapMode.Repeat;t.anisoLevel=7;
            textures.Add(t);return t;
        }
        private Texture2D Grain(string name,int n,int brightness,int noise)
        {
            var t=new Texture2D(n,n,TextureFormat.RGB24,true){name=name,wrapMode=TextureWrapMode.Repeat};
            var p=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                byte c=(byte)Mathf.Clamp(brightness+Ran(-noise,noise)+Mathf.Sin(y*.33f+Mathf.Cos(x*.23f))*12,0,255);
                p[x+y*n]=new Color32(c,c,c,255);
            }
            t.SetPixels32(p);t.Apply();textures.Add(t);return t;
        }

        // Concentric stone bands give the centre court a visible distance scale.
        private void Lists()
        {
            var slate=Own("Blue slate",0x343d47,.25f);
            var chalk=Own("Limestone inlay",0xc8b58a,.26f);
            var red=Own("Terracotta",0x893e30,.14f);
            void Band(float radius,float width,Material mat,int count=128){
                for(int i=0;i<count;i++){
                    float angle=i*360f/count;
                    Put(cube,mat,DuelRules.Axis(angle)*radius+Vector3.down*.008f,
                        new Vector3(2*Mathf.PI*radius/count*.996f,.021f,width),angle);
                }
            }
            Band(1.1f,.11f,chalk,64);Band(1.24f,.14f,slate,64);
            Band(4.76f,.08f,chalk);Band(4.98f,.33f,red);Band(5.2f,.08f,chalk);
            Band(8.8f,.18f,slate,192);Band(8.96f,.09f,chalk,192);
            for(int i=0;i<48;i++){
                float angle=i*7.5f;
                Put(cube,i%3==0?chalk:slate,DuelRules.Axis(angle)*4.98f,
                    new Vector3(.18f,.028f,.18f),angle+45);
            }
            for(int i=0;i<8;i++){
                float angle=i*45;
                float span=i%2==0?3.06f:1.89f;
                for(int j=0;j<20;j++){
                    float k=(j+.5f)/20;
                    Put(cube,i%2==0?slate:red,DuelRules.Axis(angle)*(1.44f+k*span),
                        new Vector3(.48f*(1-k),.024f,span/20),angle);
                }
                Put(cube,chalk,DuelRules.Axis(angle)*.53f,new Vector3(.105f,.023f,.84f),angle);
            }
            // Timber viewing galleries rise beyond the two long sides.
            foreach(int side in new[]{1,3}){
                float y=Venue==Venue.CastleCourtyard?5.5f:1.9f;
                void Beam(Material m,float x,float h,float depth,float w,float height,float d,float roll=0,float pitch=0)
                    =>Put(cube,m,Site(side,x,y+h,Limit+depth),new Vector3(w,height,d),side*90,pitch,roll);
                Beam(timber,0,0,1.6f,18,.35f,3.7f);
                Beam(timber,0,2.94f,1.7f,18,.32f,4);
                Beam(slate,0,3.66f,.57f,19,.23f,3.14f,0,-29);
                Beam(slate,0,3.66f,3.2f,19,.23f,3.14f,0,29);
                Beam(trim,0,3,-.79f,19,.1f,.14f);
                for(int i=-4;i<=4;i++){
                    float x=i*2.15f;
                    Beam(timber,x,1.46f,.12f,.21f,3,.26f);
                    Beam(timber,x,1.5f,3.04f,.22f,3,.24f);
                    if(i==4)break;
                    Beam(timber,x+1.08f,.95f,.1f,2.15f,.13f,.19f);
                    Beam(i%2==0?cloth:slate,x+1.08f,.19f,-.19f,1.92f,1.54f,.05f);
                    Beam(trim,x+1.08f,-.44f,-.23f,1.91f,.07f,.04f);
                    Beam(trim,x+1.08f,.25f,-.24f,.39f,.39f,.06f,45);
                    foreach(int sign in new[]{-1,1})Beam(timber,x+1.08f+sign*.72f,2.48f,.13f,.13f,1.11f,.16f,sign*-45);
                }
            }
        }

        internal CourtBard Bard {get;private set;}
        private void BardStand()
        {
            // East wall, opposite the seeded camps. The platform meets the boundary.
            var p=new Vector3(Limit-.89f,0,5.35f);
            ColliderBox("Bard platform",p+new Vector3(.07f,.17f,0),new Vector3(1.66f,.36f,2.12f));
            ColliderBox("Bard seat",p+new Vector3(.06f,.59f,0),new Vector3(.54f,.44f,.67f));
            Put(cube,timber,p+new Vector3(.07f,.14f,0),new Vector3(1.64f,.30f,2.1f));
            for(int i=-4;i<=4;i++)
                Put(cube,timber,p+new Vector3(.07f,.31f,i*.234f),new Vector3(1.65f,.08f,.228f));
            Put(cube,cloth,p+new Vector3(.02f,.358f,0),new Vector3(1.46f,.016f,1.38f));
            foreach(int side in new[]{-1,1}){
                Put(cube,trim,p+new Vector3(.02f,.368f,.62f*side),new Vector3(1.46f,.008f,.025f));
                Put(cube,iron,p+new Vector3(-.76f,.145f,.89f*side),new Vector3(.035f,.29f,.105f));
            }
            // A hooded lantern keeps the player's view of the hands readable at dusk.
            var lamp=p+new Vector3(-.54f,.58f,-.84f);
            var glow=Own("Lantern glass",0xffcc71,.25f);
            glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",Hex(0xffad4d)*1.9f);
            Put(cube,glow,lamp,new Vector3(.135f,.26f,.135f));
            foreach(int i in new[]{-1,1}){
                Put(cube,iron,lamp+Vector3.up*(.158f*i),new Vector3(.21f,.08f,.21f));
                foreach(int j in new[]{-1,1})
                    Put(cube,trim,lamp+new Vector3(.071f*i,0,.071f*j),new Vector3(.022f,.26f,.022f));
            }
            var light=Group("Stage light",Root,lamp+new Vector3(-.23f,.31f,.21f)).gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.renderMode=LightRenderMode.ForcePixel;light.range=3.6f;light.intensity=1.3f;light.color=Hex(0xffc488);
            Bard=new CourtBard(Root,p+Vector3.up*.37f,ownedMaterials);
        }

        private void Encampment()
        {
            var canvas=Own("Flax canvas",0xc7ad81,.08f);
            var blue=Own("Woad dyed cloth",0x294656,.13f);
            var cask=NewMesh(Lathe("Staved barrel",new (float,float)[]{
                (0,-.48f),(.31f,-.48f),(.37f,-.04f),(.37f,.04f),(.31f,.48f),(0,.48f)},1,14));
            // Mirror the same structures on opposite sides for equal routes.
            for(int axis=0;axis<2;axis++){
                float shift=Ran(8,12),depth=Limit-Ran(3.2f,4.7f);
                bool tent=random.Next(2)==0;
                for(int side=axis;side<4;side+=2){
                    float yaw=side*90;
                    Vector3 At(float x,float y,float z)=>Site(side,shift+x,y,depth+z);
                    if(tent){
                        var dye=side<2?cloth:blue;
                        ColliderBox("Pavilion",At(0,1.09f,0),new Vector3(3.1f,2.18f,2.72f),yaw);
                        for(int i=-4;i<=4;i++){
                            var color=i%2==0?dye:canvas;
                            Put(cube,color,At(i*.35f,1.03f,0),new Vector3(.35f,2.06f,2.74f),yaw);
                            foreach(int face in new[]{-1,1})
                                Put(cube,color,At(i*.35f,2.53f,face*.77f),new Vector3(.355f,.1f,1.91f),yaw,face*35);
                        }
                        Put(cube,timber,At(0,3.08f,0),new Vector3(3.46f,.12f,.15f),yaw);
                        Put(cube,iron,At(0,.92f,-1.38f),new Vector3(.99f,1.84f,.04f),yaw);
                        foreach(int sign in new[]{-1,1})
                            Put(cube,trim,At(sign*1.49f,1.08f,-1.41f),new Vector3(.09f,2.16f,.09f),yaw);
                    }else{
                        for(int i=-1;i<=1;i++){
                            float x=i*.84f;
                            ColliderBox("Supply barrel",At(x,.48f,0),new Vector3(.71f,.96f,.71f),yaw);
                            Put(cask,timber,At(x,.48f,0),Vector3.one,yaw);
                            foreach(float h in new[]{.12f,.48f,.84f})
                                Put(cask,iron,At(x,h,0),new Vector3(h==.48f?1.05f:.97f,.064f,h==.48f?1.05f:.97f),yaw);
                        }
                    }
                }
            }
            var beacon=Own("Gilded provisions",0xffbf51,.31f);
            beacon.EnableKeyword("_EMISSION");beacon.SetColor("_EmissionColor",Hex(0xff9c29)*1.55f);
            float flank=Ran(6.4f,8.1f);
            foreach(int sign in new[]{-1,1}){
                Transform box=Group("Field provisions",Root,new Vector3(sign*flank,0,0));
                supplies.Add(box);
                Shape("Chest",box,PrimitiveType.Cube,timber,new Vector3(0,.19f,0),new Vector3(.65f,.38f,.44f));
                Shape("Lid",box,PrimitiveType.Cube,cloth,new Vector3(0,.385f,0),new Vector3(.69f,.1f,.46f));
                foreach(int i in new[]{-1,1})
                    Shape("Strap",box,PrimitiveType.Cube,trim,new Vector3(i*.21f,.23f,0),new Vector3(.065f,.43f,.48f));
                Shape("Marker",box,PrimitiveType.Cube,beacon,new Vector3(0,.73f,0),Vector3.one*.13f);
            }
        }
        public void ResetSupplies(){foreach(var box in supplies)box.gameObject.SetActive(true);}
        public bool Collect(Vector3 position)
        {
            foreach(var box in supplies){
                if(!box.gameObject.activeSelf||(position-box.position).sqrMagnitude>1.21f)continue;
                box.gameObject.SetActive(false);
                return true;
            }
            return false;
        }
        private void FlankCover()
        {
            foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                Vector3 p=new(sx*9,0,sz*6);
                bool wood=wooded||Venue==Venue.TournamentGrounds;
                ColliderBox("Flank cover",p+Vector3.up*.78f,new Vector3(1.84f,1.56f,1.52f));
                if(wood){
                    for(int row=0;row<8;row++)
                        Put(cube,timber,p+Vector3.up*(.1f+row*.195f),new Vector3(1.84f,.181f,1.52f));
                    foreach(int side in new[]{-1,1})
                        Put(cube,iron,p+new Vector3(side*.68f,.78f,0),new Vector3(.091f,1.59f,1.55f));
                }else{
                    for(int row=0;row<4;row++)for(int i=0;i<2;i++)
                        Put(cube,stones[(i+row*2)%7],p+new Vector3(i*.91f-.455f,.17f+row*.34f,0),
                            new Vector3(.896f,.333f,1.49f),row%2==0?1:-1);
                    Put(cube,stones[2],p+Vector3.up*1.46f,new Vector3(1.92f,.2f,1.6f));
                    foreach(int sign in new[]{-1,1}){
                        Put(cube,cloth,p+new Vector3(0,.95f,sign*.78f),new Vector3(.68f,.89f,.04f));
                        Put(cube,trim,p+new Vector3(0,.97f,sign*.81f),new Vector3(.23f,.23f,.04f),0,0,45);
                    }
                }
            }
        }

        private void Wall(int side,bool ruined)
        {
            float yaw=side*90;
            int max=ruined?5:10;
            if(!ruined)Put(cube,stones[4],Site(side,0,2.49f,Limit+.78f),new Vector3(Limit*2,5,.62f),yaw);
            for(int row=0;row<max;row++)for(int col=-19;col<=19;col++){
                float x=(col+row%2*.5f)*Limit/18.8f;
                if(!ruined&&(side==0||side==2)&&Mathf.Abs(x)<(row<6?2.06f:row==6?1.17f:row==7?.46f:0))continue;
                if(ruined){
                    int courses=1+Mathf.FloorToInt(6*Mathf.PerlinNoise(35+col*.38f,side*4.3f));
                    if(row>=courses&&Mathf.Abs(x)>4)continue;
                }
                Put(cube,stones[random.Next(stones.Length)],Site(side,x,.245f+row*.505f,Limit+.38f+Ran(-.046f,.063f)),
                    new Vector3(Limit/18.8f-.022f,.476f+Ran(-.014f,.014f),.78f+Ran(.07f,.23f)),yaw,Ran(-1.2f,1.2f),Ran(-1.5f,1.5f));
            }
            if(!ruined) {
                Put(cube,stones[5],Site(side,0,5.13f,Limit+.44f),new Vector3(Limit*2.03f,.24f,1.08f),yaw);
                for(float x=-Limit+.5f;x<Limit;x+=1.62f)Put(cube,stones[random.Next(stones.Length)],Site(side,x,5.57f,Limit+.42f),new Vector3(.88f,.67f,.96f),yaw);
                if(side==0||side==2)Gate(side);
                foreach(float x in new[]{-8f,8f}) Flag(side,x,3.66f,Limit-.14f,2.13f);
            }
            for(int i=0;i<2;i++){
                float x=i==0?-3.1f:3.1f;
                Vector3 p=Site(side,x,2.1f,Limit-.58f);
                // Floor-standing brazier: a stone foot carries the shaft from the ground up to the bowl.
                Put(boulder,stones[4],p-Vector3.up*2.02f,new Vector3(.36f,.18f,.32f),yaw);
                Put(log,iron,p-Vector3.up*1.04f,new Vector3(.078f,2.02f,.078f),yaw,0,3);
                Put(boulder,iron,p,new Vector3(.29f,.16f,.24f),yaw);
                var ember=Own("Ember",0xff9935,.08f);
                ember.EnableKeyword("_EMISSION");ember.SetColor("_EmissionColor",Hex(0xff7e2e)*1.25f);
                Put(sphere,ember,p+Vector3.up*.09f,new Vector3(.14f,.25f,.14f));
                var fire=Group("Brazier light",Root,p+Vector3.up*.14f).gameObject.AddComponent<Light>();
                fire.type=LightType.Point;fire.renderMode=LightRenderMode.ForcePixel;
                fire.range=4.5f;fire.intensity=1.65f;fire.color=Hex(0xffa356);
            }
        }
        private void Gate(int side)
        {
            float a=side*90;
            for(float x=-1.96f;x<2.10f;x+=.22f) {
                float h=2.14f+Mathf.Sqrt(Mathf.Max(0,1-(x/2.13f)*(x/2.13f)))*1.78f;
                Put(cube,timber,Site(side,x,h*.5f,Limit+.025f),new Vector3(.206f,h,.24f),a);
            }
            foreach(float y in new[]{.67f,1.68f,2.51f}) {
                Put(cube,iron,Site(side,0,y,Limit-.13f),new Vector3(4.17f,.119f,.067f),a);
                for(float x=-1.86f;x<2;x+=.30f)Put(sphere,trim,Site(side,x,y,Limit-.174f),Vector3.one*.055f);
            }
            for(int i=0;i<18;i++){
                float arc=i/17f*Mathf.PI;
                var world=Site(side,Mathf.Cos(arc)*2.10f,2.22f+Mathf.Sin(arc)*1.78f,Limit-.032f);
                Put(cube,stones[i%stones.Length],world,new Vector3(.36f,.42f,.51f),a,0,arc*Mathf.Rad2Deg-90);
            }
        }
        private void Tower(float x,float z,bool ruined)
        {
            float h=ruined?Ran(3.1f,4.6f):8.67f, radius=2.58f;
            // Enclose the staggered stone corners and give both actors a smooth sliding surface.
            float outer=radius+.24f;
            var hull=Group("Tower masonry",Root,new Vector3(x,0,z)).gameObject.AddComponent<MeshCollider>();
            hull.sharedMesh=NewMesh(Lathe("Tower collision",new (float,float)[]{(outer,-.1f),(outer,h)},1,40));
            hull.convex=true;
            Put(log,stones[4],new Vector3(x,h/2,z),new Vector3(radius,h,radius));
            for(float y=.25f;y<h;y+=.492f)for(int j=0;j<17;j++){
                float a=(j+(Mathf.FloorToInt(y/.49f)%2)*.5f)*360/17;
                Vector3 p=new Vector3(x,y,z)+DuelRules.Axis(a)*(radius+Ran(-.05f,.02f));
                Put(cube,stones[random.Next(stones.Length)],p,new Vector3(.97f,.463f,.31f),a);
            }
            if(ruined)return;
            for(int i=0;i<15;i++){
                float a=i*24f;
                Put(cube,stones[i%stones.Length],new Vector3(x,h+.11f,z)+DuelRules.Axis(a)*radius,new Vector3(1.08f,.23f,.61f),a);
                if(i%3!=1)Put(cube,stones[i%stones.Length],new Vector3(x,h+.49f,z)+DuelRules.Axis(a)*radius,new Vector3(.71f,.72f,.57f),a);
            }
        }
        private void Fence(int side,bool stands)
        {
            float a=side*90;
            for(float x=-Limit;x<Limit;x+=2.13f){
                Put(cube,timber,Site(side,x,.65f,Limit),new Vector3(.21f,1.37f,.21f),a,0,Ran(-2.3f,2.3f));
                foreach(float y in new[]{.42f,.92f})Put(cube,timber,Site(side,x+1.04f,y,Limit+.08f),new Vector3(2.1f,.115f,.16f),a,0,Ran(-1.1f,1.1f));
            }
            if(stands){
                foreach(float x in new[]{-10f,0,10f}){
                    for(int i=0;i<5;i++)Put(cube,i%2==0?timber:stones[2],Site(side,x,.27f+i*.27f,Limit+1.2f+i*.70f),new Vector3(8.85f,.27f+i*.11f,.73f),a);
                    Flag(side,x+4.1f,2.29f,Limit+.35f,1.65f);
                }
            } else if(side%2==0)Flag(side,5.4f,1.68f,Limit+.18f,1.42f);
        }
        private void Flag(int side,float x,float y,float depth,float height)
        {
            var t=Group("Tournament standard",Root,Site(side,x,y,depth));
            t.localEulerAngles=new Vector3(0,side*90+180,0);banners.Add(t);
            var outline=new[]{new Vector2(-.43f,height*.5f),new Vector2(.43f,height*.5f),new Vector2(.43f,-height*.28f),
                new Vector2(0,-height*.52f),new Vector2(-.43f,-height*.28f)};
            Skin("Draped heraldry",t,NewMesh(Plate("Flag canvas",outline,.033f)),cloth);
            Shape("Flag bar",t,PrimitiveType.Cube,trim,new Vector3(0,height*.51f,.012f),new Vector3(1.02f,.048f,.057f));
            Shape("Standard upright",t,PrimitiveType.Cube,timber,new Vector3(0,(height*.55f-y)*.5f,-.07f),new Vector3(.055f,y+height*.55f,.07f));
            Shape("Heraldry vertical",t,PrimitiveType.Cube,trim,new Vector3(0,.08f,.041f),new Vector3(.045f,height*.37f,.015f));
            Shape("Heraldry horizontal",t,PrimitiveType.Cube,trim,new Vector3(0,.08f,.041f),new Vector3(.41f,.042f,.015f));
            for(int i=-1;i<=1;i+=2)
                Shape("Heraldry blade",t,PrimitiveType.Cube,trim,new Vector3(0,.08f,.043f),new Vector3(.31f,.022f,.015f)).localEulerAngles=new Vector3(0,0,i*46);
        }
        private void Ridgeline()
        {
            var mountain=NewMesh(Lathe("Crags",new (float,float)[]{(1,0),(.72f,.32f),(.36f,.64f),(.19f,.86f),(.02f,1)},.79f,8));
            var distant=Own("Distant peaks",0x59677a,.05f);
            var near=Own("Foothills",wooded?0x344835u:0x474c45u,.06f);
            for(int i=0;i<52;i++){
                bool far=i%2==0;
                float radius=far?88:60;
                float h=far?Ran(17,38):Ran(7,16);
                Vector3 p=DuelRules.Axis(i*360f/52)*radius-Vector3.up*2;
                Put(mountain,far?distant:near,p,new Vector3(Ran(21,31),h,Ran(21,29)),Ran(0,360),Ran(-12,12),Ran(-10,10));
            }
        }
        private void Forestry()
        {
            int count=wooded?325:154;
            for(int i=0;i<count;i++){
                Vector3 p=Site(i%4,Ran(-Limit-15,Limit+15),0,Limit+Ran(wooded?1.4f:Venue==Venue.TournamentGrounds?6:2.4f,wooded?23:36));
                float h=Ran(5.1f,15.3f),w=Ran(.25f,.47f);
                Put(log,timber,p+Vector3.up*h*.36f,new Vector3(w,h*.74f,w*.86f),Ran(0,360),Ran(-4,4));
                for(int layer=0;layer<5;layer++){
                    float s=(1-layer*.145f)*Ran(1.55f,2.23f);
                    Vector3 center=p+new Vector3(Ran(-.19f,.19f),h*(.33f+layer*.113f)+1.0f,Ran(-.19f,.19f));
                    Put(crown,leaves[random.Next(leaves.Length)],center,new Vector3(s,h*.39f,s*Ran(.89f,1.06f)),Ran(0,360),Ran(-4,4),Ran(-4,4));
                }
            }
        }
        private void Scatter()
        {
            var blades=NewMesh(Plate("Grass tuft",new[]{new Vector2(-.18f,0),new Vector2(-.01f,.28f),new Vector2(.02f,.06f),new Vector2(.19f,.22f),new Vector2(.10f,0)},.004f));
            for(int i=0;i<(wooded?1100:570);i++){
                var p=new Vector3(Ran(-Limit-8,Limit+8),.008f,Ran(-Limit-8,Limit+8));
                if(Venue==Venue.CastleCourtyard&&p.magnitude<17)continue;
                if(!wooded&&Mathf.Abs(p.x)<Limit*.76f&&Mathf.Abs(p.z)<Limit*.76f&&Ran()<.89f)continue;
                if(wooded&&Mathf.Abs(p.x)<2.2f&&Ran()<.7f)continue;
                float s=Ran(.33f,1.26f);
                Put(blades,grass,p,new Vector3(s,Ran(.35f,.93f),s),Ran(0,360));
            }
            for(int i=0;i<125;i++){
                Vector3 p=Site(i%4,Ran(-Limit-7,Limit+7),.05f,Limit-Ran(-9,.2f));
                float s=Ran(.15f,.73f);Put(boulder,stones[i%stones.Length],p,new Vector3(s,s*.50f,s*.78f),Ran(0,360),Ran(-12,16));
            }
        }
        private void Wagons()
        {
            foreach(var p in new[]{new Vector3(-Limit+1.23f,.28f,-Limit+1.12f),new Vector3(Limit-1.3f,.28f,Limit-1.08f)}){
                ColliderBox("Broken cart",p,new Vector3(1.31f,.64f,1.38f));
                for(int i=0;i<6;i++)Put(cube,timber,p+new Vector3(i*.19f-.52f,.17f,0),new Vector3(.165f,.095f,1.22f),12,5,0);
                foreach(int sign in new[]{-1,1}){
                    var center=p+new Vector3(sign*.64f,.04f,.02f);
                    Put(log,iron,center,new Vector3(.45f,.072f,.45f),0,0,90);
                    for(int j=0;j<6;j++)Put(cube,timber,center+Vector3.right*sign*.048f,new Vector3(.054f,.084f,.78f),0,j*30);
                }
                Put(cube,iron,p+new Vector3(-.48f,-.22f,.8f),new Vector3(.088f,.042f,.77f),48);
                Put(boulder,cloth,p+new Vector3(.52f,-.22f,.73f),new Vector3(.31f,.17f,.29f),15);
            }
        }

        private void FinishBatches()
        {
            foreach(var e in batches){
                var mesh=NewMesh(new Mesh{name=e.Key.name+" geometry",indexFormat=IndexFormat.UInt32});
                mesh.CombineMeshes(e.Value.ToArray(),true,true);
                Skin(e.Key.name,Root,mesh,e.Key);
            }
            batches.Clear();
        }
        private void Air(DuelSettings s)
        {
            bool rain=s.weather==Weather.Rain;
            var obj=Group(rain?"Rain":"Windblown ash",Root,new Vector3(0,rain?12:4,0));
            precipitation=obj.gameObject.AddComponent<ParticleSystem>();
            precipitation.Stop();
            var main=precipitation.main;
            main.startLifetime=rain?new ParticleSystem.MinMaxCurve(1.05f,1.38f):new ParticleSystem.MinMaxCurve(4.6f,7.8f);
            main.startSpeed=rain?new ParticleSystem.MinMaxCurve(11.5f,13.2f):new ParticleSystem.MinMaxCurve(.55f,1.75f);
            main.startSize=rain?new ParticleSystem.MinMaxCurve(.024f,.042f):new ParticleSystem.MinMaxCurve(.06f,.135f);
            main.startColor=rain?new Color(.62f,.76f,.8f,.46f):new Color(.68f,.55f,.45f,.52f);
            if(!rain)main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=rain?950:720;
            var emission=precipitation.emission;emission.rateOverTime=(rain?420:42)*s.particles;
            var shape=precipitation.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(Limit*2,1,Limit*2);
            obj.localRotation=Quaternion.Euler(101,0,0);
            var fade=precipitation.colorOverLifetime;fade.enabled=true;
            var keys=new Gradient();
            keys.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.16f),new GradientAlphaKey(.9f,.76f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(keys);
            var spin=precipitation.rotationOverLifetime;spin.enabled=!rain;
            if(!rain)spin.z=new ParticleSystem.MinMaxCurve(-1.1f,1.1f);
            var swirl=precipitation.noise;swirl.enabled=true;swirl.strength=rain?.15f:.62f;swirl.frequency=.24f;swirl.scrollSpeed=.32f;swirl.damping=true;swirl.quality=ParticleSystemNoiseQuality.Low;
            var renderer=obj.GetComponent<ParticleSystemRenderer>();
            var particle=DuelFx.Material??Resources.Load<Material>("DuelParticles");
            if(particle)renderer.sharedMaterial=particle;
            renderer.renderMode=rain?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;renderer.lengthScale=rain?6:1;
            precipitation.Play();
            if(!rain)precipitation.Simulate(5.5f,true,false);
        }
        public void Tick(float time)
        {
            foreach(var box in supplies){
                var glow=box.GetChild(box.childCount-1);
                glow.localRotation=Quaternion.Euler(45,time*63,45);
                glow.localPosition=Vector3.up*(.74f+Mathf.Sin(time*3)*.05f);
            }
            for(int i=0;i<banners.Count;i++){
                Transform b=banners[i];Vector3 e=b.localEulerAngles;e.x=Mathf.Sin(time*1.75f+i)*4.2f;b.localEulerAngles=e;
            }
        }
        public void Dispose()
        {
            Root.gameObject.SetActive(false);Object.Destroy(Root.gameObject);
            foreach(var material in ownedMaterials)Object.Destroy(material);
            foreach(var mesh in ownedMeshes)Object.Destroy(mesh);
            foreach(var texture in textures)Object.Destroy(texture);
        }
    }
}
