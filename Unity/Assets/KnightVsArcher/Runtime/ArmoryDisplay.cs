
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class ArmoryDisplay
    {
        private readonly Transform root;
        private readonly Camera camera;
        private readonly DuelSettings rules;
        private readonly Dictionary<Side,Fighter> cast=new();
        private readonly Light hearth;
        private readonly Material[] masonry;
        private readonly Material stone, timber, brass, oxblood, iron, flame;
        private readonly Mesh cube, plinth;
        private readonly Dictionary<Material,List<CombineInstance>> geometry=new();
        private readonly System.Random random=new(13572);

        public ArmoryDisplay(Transform owner,Camera camera,DuelSettings settings)
        {
            this.camera=camera;rules=settings;
            root=Group("The armory • menu scene",owner);
            stone=Material("Dark chancel slate",Hex(0x4d4a43),0,.25f);
            timber=Material("Blackened oak",Hex(0x49362b),0,.37f);
            brass=Material("Antique brass",Hex(0x9a7548),.71f,.37f);
            oxblood=Material("Old scarlet",Hex(0x641e27),0,.16f);
            iron=Material("Blackened iron",Hex(0x33323a),.71f,.48f);
            flame=Material("Burning wick",Hex(0xe78c29));
            flame.EnableKeyword("_EMISSION");flame.SetColor("_EmissionColor",Hex(0xffa144)*2.5f);
            var swatches=new uint[]{0x686056,0x5e5951,0x6f695a,0x565557,0x66625e,0x777365};
            masonry=new Material[swatches.Length];
            for(int i=0;i<masonry.Length;i++)masonry[i]=Material("Cut stone "+i,Hex(swatches[i]),0,.22f);
            var sample=GameObject.CreatePrimitive(PrimitiveType.Cube);sample.SetActive(false);
            cube=sample.GetComponent<MeshFilter>().sharedMesh;Object.Destroy(sample);
            plinth=Lathe("Carved ring",new (float,float)[]{(.92f,-.06f),(1.0f,-.04f),(.995f,-.022f),(.95f,0),(.92f,.017f),(0,.019f)},1,40);
            BuildRoom();

            var stage=new Vector3(1.5f,.021f,0);
            foreach(var entry in new (string,Side,float)[]{("Gothic knight",Side.Knight,162),("Mercenary",Side.Mercenary,181),("Woodland archer",Side.Archer,201),
                ("Shield axeman",Side.Axeman,174),("Falchion swordsman",Side.Swordsman,189),("Crossbowman",Side.Crossbowman,197),("Elmin",Side.Elmin,190),("Lion Knight",Side.Lion,180),("Huscarl",Side.Huscarl,182)})
                cast[entry.Item2]=DisplayFighter(entry.Item1,entry.Item2,stage,entry.Item3,settings);
            hearth=LightAt("Lantern throw",new Vector3(2.70f,1.48f,1.41f),Quaternion.identity,Hex(0xffa55f),1.15f,LightType.Point);
            hearth.range=3.8f;
            LightAt("Upper window",new Vector3(-1,2.6f,-3),Quaternion.Euler(33,32,0),Hex(0xc4d9ff),.57f,LightType.Directional).shadows=LightShadows.Soft;
            var rim=LightAt("Gilded edge",new Vector3(2.96f,3.03f,1.72f),Quaternion.LookRotation(new Vector3(-1.23f,-1.07f,-1.46f)),Hex(0xffd8bd),4.4f,LightType.Spot);
            rim.range=6;rim.spotAngle=77;
        }

        public void Show()
        {
            root.gameObject.SetActive(true);
            RenderSettings.fog=false;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Hex(0x788aa1);
            RenderSettings.ambientEquatorColor=Hex(0x534c4d);
            RenderSettings.ambientGroundColor=Hex(0x271d1a);
            RenderSettings.ambientIntensity=1;
            camera.cullingMask=-1;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Hex(0x22252c);camera.fieldOfView=34;
            QualitySettings.antiAliasing=rules.antialias?4:0;
            Frame();
            camera.allowHDR=true;
        }
        public void Hide()=>root.gameObject.SetActive(false);
        private void Frame()
        {
            float offset=Mathf.Clamp(.51f*camera.aspect,.82f,1.45f);
            camera.transform.SetPositionAndRotation(new Vector3(1.5f-offset,1.22f,-4.34f),
                Quaternion.LookRotation(new Vector3(0,-.13f,4.34f)));
        }
        public void Tick(float time,bool study=false)
        {
            Frame();
            hearth.intensity=1.15f+Mathf.Sin(time*7.8f)*.11f+Mathf.Cos(time*16.7f)*.052f;
            Side role=rules.role==Side.Spectator?Side.Knight:rules.role;
            Fighter hero=cast.TryGetValue(role,out Fighter chosen)?chosen:cast[Side.Knight];
            foreach(var entry in cast)entry.Value.gameObject.SetActive(entry.Value==hero);
            bool ranged=DuelRules.Ranged(role);
            if(!study)hero.GuardBlend=hero.Guard?1:role==Side.Elmin||role==Side.Huscarl||role==Side.Swordsman||role==Side.Axeman?0:.18f+Mathf.Sin(time*1.3f)*.025f;
            hero.Yaw=(ranged?187:role==Side.Knight?178:191)+Mathf.Sin(time*.54f)*6;
            if(study)hero.AttackYaw=hero.Yaw;
            hero.transform.rotation=Quaternion.Euler(0,hero.Yaw,0);
            if(ranged){
                hero.AimBlend=.13f+Mathf.Sin(time*.81f)*.019f;
                hero.Aim=(hero.Facing+Vector3.down*.45f).normalized;
            }
            hero.Model.Pose(hero,false,time);
        }

        private Fighter DisplayFighter(string name,Side side,Vector3 p,float yaw,DuelSettings s)
        {
            var display=Group(name,root,p);
            display.localRotation=Quaternion.Euler(0,yaw,0);
            var fighter=display.gameObject.AddComponent<Fighter>();
            fighter.Bind(side,s,new FighterModel(display,side));
            fighter.Body.collisionDetectionMode=CollisionDetectionMode.Discrete;
            fighter.Body.isKinematic=true;fighter.Body.detectCollisions=false;
            fighter.Body.interpolation=RigidbodyInterpolation.None;
            return fighter;
        }
        private Light LightAt(string label,Vector3 point,Quaternion angle,Color color,float power,LightType type)
        {
            var node=Group(label,root,point);
            node.localRotation=angle;
            var light=node.gameObject.AddComponent<Light>();
            light.color=color;light.intensity=power;light.type=type;return light;
        }
        private void Box(Material mat,Vector3 p,Vector3 dimensions,float yaw=0,float roll=0)
            =>Add(cube,mat,p,dimensions,yaw,roll);
        private void Add(Mesh mesh,Material mat,Vector3 p,Vector3 scale,float yaw=0,float roll=0)
        {
            if(!geometry.TryGetValue(mat,out var list))geometry[mat]=list=new List<CombineInstance>();
            list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,roll),scale)});
        }
        private void BuildRoom()
        {
            Box(stone,new Vector3(0,-.10f,.1f),new Vector3(21,.16f,19));
            for(int x=-12;x<=13;x++)for(int z=-7;z<=9;z++){
                float a=(x+(z%2)*.5f)*.52f,b=z*.45f;
                if(b>2.8f)continue;
                Box(masonry[random.Next(masonry.Length)],new Vector3(a,-.054f,b),new Vector3(.508f,.102f,.437f));
            }
            Box(masonry[3],new Vector3(0,1.78f,3.36f),new Vector3(12,4.35f,.45f));
            for(int row=0;row<18;row++)for(int col=-13;col<=15;col++){
                float x=(col+row%2*.5f)*.438f,y=.13f+row*.233f;
                if(Mathf.Abs(x-1.5f)<.83f&&y<2.06f+Mathf.Sqrt(Mathf.Max(0,.73f-Mathf.Pow(x-1.5f,2))))continue;
                Box(masonry[random.Next(masonry.Length)],new Vector3(x,y,2.93f+(float)random.NextDouble()*.031f),
                    new Vector3(.423f,.219f,.33f));
            }
            for(int i=0;i<14;i++){
                float x=.69f+i*.124f;
                float height=1.91f+Mathf.Sqrt(Mathf.Max(0,.64f-Mathf.Pow(x-1.5f,2)));
                Box(timber,new Vector3(x,height*.5f,2.96f),new Vector3(.117f,height,.18f));
            }
            for(int i=0;i<=20;i++){
                float theta=i*Mathf.PI/20;
                Vector3 pos=new(1.5f+Mathf.Cos(theta)*.89f,1.99f+Mathf.Sin(theta)*.93f,2.71f);
                Box(masonry[i%masonry.Length],pos,new Vector3(.18f,.242f,.31f),0,theta*Mathf.Rad2Deg-90);
            }
            foreach(float x in new[]{.61f,2.39f,-1.11f,3.38f}){
                for(int y=0;y<10;y++){
                    Box(masonry[y%masonry.Length],new Vector3(x,.12f+y*.224f,2.705f),new Vector3(.257f,.214f,.37f));
                }
                Box(masonry[1],new Vector3(x,1.96f,2.62f),new Vector3(.31f,.121f,.49f));
            }
            // A raised sword rack and the two old field standards frame the fighters.
            Box(timber,new Vector3(3.52f,.475f,1.71f),new Vector3(1.41f,.10f,.30f));
            Box(timber,new Vector3(3.52f,1.06f,1.71f),new Vector3(1.41f,.12f,.28f));
            for(int i=0;i<5;i++){
                float x=3.0f+i*.26f;
                Box(iron,new Vector3(x,1.03f,1.61f),new Vector3(.043f,1.19f,.043f),0,10-i*4);
                Box(brass,new Vector3(x-.055f,1.44f,1.577f),new Vector3(.155f,.035f,.047f),0,10-i*4);
            }
            Box(oxblood,new Vector3(.02f,1.96f,2.62f),new Vector3(.48f,1.48f,.06f));
            Box(brass,new Vector3(.02f,2.72f,2.61f),new Vector3(.59f,.05f,.054f));
            Box(brass,new Vector3(.02f,2.07f,2.575f),new Vector3(.041f,.36f,.01f));
            Box(brass,new Vector3(.02f,2.07f,2.575f),new Vector3(.24f,.041f,.01f));
            Box(iron,new Vector3(2.70f,1.19f,1.52f),new Vector3(.105f,.44f,.10f),0,-7);
            Box(brass,new Vector3(2.70f,1.40f,1.50f),new Vector3(.218f,.084f,.19f));
            Box(flame,new Vector3(2.70f,1.48f,1.49f),new Vector3(.08f,.14f,.086f),28,-6);
            Add(plinth,brass,new Vector3(1.5f,-.008f,0),new Vector3(.94f,1,.94f));
            Add(plinth,stone,new Vector3(1.5f,.002f,0),new Vector3(.9f,1,.9f));
            for(int i=0;i<6;i++){
                float x=.17f+i*.093f,h=.14f+(i*13%7)*.036f;
                Box(brass,new Vector3(x,h*.5f,1.5f),new Vector3(.062f,h,.062f));
                Box(flame,new Vector3(x,h+.036f,1.5f),new Vector3(.021f,.067f,.021f),25,i-3);
            }
            LightAt("Votive candles",new Vector3(.44f,.47f,1.32f),Quaternion.identity,Hex(0xff973b),2.7f,LightType.Point).range=2.25f;
            foreach(var entry in geometry){
                var mesh=new Mesh{name=entry.Key.name+" • armory",indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(entry.Value.ToArray(),true,true);Skin(entry.Key.name,root,mesh,entry.Key);
            }
            geometry.Clear();
        }
    }
}
