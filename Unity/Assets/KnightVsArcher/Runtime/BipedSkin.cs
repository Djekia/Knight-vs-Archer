
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class BipedSkin
    {
        private const string BodyResource="Characters/Gothic_Knight";
        private const string GearResource="Characters/Gothic_Equipment";
        private const string ArcherGearResource="Characters/Archer_Equipment";
        private static Dictionary<string,Material> finish;
        private static Material hide,flap,stud,ankle;
        private static Texture2D detailNormal,detailGloss;
        // Tileable forged-steel surface: hammered dents and brushed streaks that
        // modulate normals and smoothness on every metal finish.
        private static void DetailMaps()
        {
            if(detailNormal)return;
            const int n=256;
            detailNormal=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Forged steel detail",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            detailGloss=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Forged steel gloss",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            var heights=new float[n*n];var streaks=new float[n*n];
            var rnd=new System.Random(7319);
            for(int k=0;k<20;k++){
                int fx=rnd.Next(-11,12),fy=rnd.Next(-11,12);
                if(fx==0&&fy==0)fx=5;
                float amp=(float)(.4+rnd.NextDouble()*.6)/Mathf.Sqrt(fx*fx+fy*fy);
                float phase=(float)(rnd.NextDouble()*Mathf.PI*2);
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    heights[x+y*n]+=amp*Mathf.Sin(((x*fx+y*fy)/(float)n)*Mathf.PI*2+phase);
            }
            for(int k=0;k<9;k++){
                int fx=rnd.Next(-3,4),fy=rnd.Next(9,29);
                float amp=(float)(.4+rnd.NextDouble()*.6);
                float phase=(float)(rnd.NextDouble()*Mathf.PI*2);
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    streaks[x+y*n]+=amp*Mathf.Sin(((x*fx+y*fy)/(float)n)*Mathf.PI*2+phase);
            }
            var pixels=new Color32[n*n];var gloss=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float l=heights[((x+n-1)%n)+y*n],r=heights[((x+1)%n)+y*n];
                float d=heights[x+((y+n-1)%n)*n],u=heights[x+((y+1)%n)*n];
                var normal=new Vector3((l-r)*1.25f,(d-u)*1.25f,1).normalized;
                pixels[x+y*n]=new Color32((byte)((normal.x*.5f+.5f)*255),(byte)((normal.y*.5f+.5f)*255),(byte)((normal.z*.5f+.5f)*255),255);
                float smooth=Mathf.Clamp01(.90f+streaks[x+y*n]*.04f);
                gloss[x+y*n]=new Color32(255,255,255,(byte)(smooth*255));
            }
            detailNormal.SetPixels32(pixels);detailNormal.Apply();
            detailGloss.SetPixels32(gloss);detailGloss.Apply();
        }
        public Transform Root {get;}
        private readonly Transform[] bones;
        private readonly Quaternion[] bind;
        private readonly Transform pelvis, spine, chest, head, plume;
        private readonly Transform[] cape=new Transform[4];
        private readonly Chain[] arms=new Chain[2], legs=new Chain[2];
        private readonly Vector3 bindPelvis;
        private readonly Renderer[] renderers;
        private readonly bool mercenary,company,knightRig;
        private readonly Vector3 wristOffset;
        private readonly Quaternion gripRotation;
        private readonly Quaternion palmBind;
        // Gothic Knight sword hand: palm point, grip axis and back-of-hand direction in Hand_R space.
        private readonly Vector3 knightPalm, knightGrip, knightFlat;
        public const float SwordTip=.949f, GripCentre=-.005f;
        internal bool KnightRig=>knightRig;
        internal Vector3 KnightPalm=>arms[1].End.TransformPoint(knightPalm);
        internal Vector3 KnightGrip=>arms[1].End.rotation*knightGrip;
        internal Vector3 KnightFlat=>arms[1].End.rotation*knightFlat;
        // Matches the Swordsman glove in company.py. The shaft crosses the
        // palm diagonally, leaving the wrist free to follow the forearm.
        internal static readonly Vector3 GloveSpan=Quaternion.AngleAxis(35,Vector3.right)*Vector3.up;
        internal Quaternion WristFrame=>arms[1].End.rotation*Quaternion.Inverse(palmBind);
        internal Vector3 ForearmAxis=>arms[1].End.position-arms[1].Joint.position;
        internal Vector3 SwordPalm=>arms[1].End.position+arms[1].End.rotation*
            (Quaternion.Inverse(palmBind)*Vector3.forward)*(.075f*1.06f);
        private readonly Transform[][] supportFingers;
        // Elmin: bind-time palm direction in each hand's local space, so the fists can
        // keep their knuckles and palm oriented independently of the forearm twist.
        private readonly Vector3[] palmAxis=new Vector3[2];
        public int BoneCount=>bones.Length;
        public int SkinnedParts {get;}
        public int PrimaryHand {get;}
        private struct Chain
        {
            public Transform Top, Joint, End;
            public float Above, Below;
        }

        public static BipedSkin Build(Transform socket,Transform weapon,Transform shield,Side side)
        {
            bool mercenary=side==Side.Mercenary,company=side!=Side.Knight&&!mercenary;
            var prefab=Resources.Load<GameObject>(mercenary?"Characters/Mercenary":company?"Characters/"+side+"_Company":BodyResource);
            if(!prefab)return null;
            var asset=Object.Instantiate(prefab,socket,false);
            var transforms=asset.GetComponentsInChildren<Transform>(true);
            if(!transforms.Any(t=>t.name=="Pelvis")||!transforms.Any(t=>t.name=="Forearm_R")){
                Object.Destroy(asset);
                return null;
            }
            try
            {
                var rig=new BipedSkin(asset.transform,mercenary,company,side);
                var animator=asset.GetComponent<Animator>();
                if(animator)animator.enabled=false;
                if(!company||side==Side.Archer)rig.LoadEquipment(weapon,shield);
                if(company)rig.Root.name=side+" • skinned";
                return rig;
            }
            catch(System.InvalidOperationException e)
            {
                Debug.LogError(side+" rig has a missing joint. "+e.Message);
                Object.Destroy(asset);
                return null;
            }
        }
        private BipedSkin(Transform root,bool mercenary,bool company,Side side)
        {
            Root=root;this.mercenary=mercenary;this.company=company;knightRig=!mercenary&&!company;
            Root.name=mercenary?"Mercenary • skinned armor":company?"Archer • skinned ranger":"Gothic Knight • skinned armor";
            // Archer FBX is authored at 1.86 m; 1.06 brings pelvis/leg proportions onto the
            // game's gait targets (pelvis ~1.0 m, hood top just under the Knight's helm).
            Root.localScale=Vector3.one*(company?1.06f:1.078f);
            bones=Root.GetComponentsInChildren<Transform>(true);
            var skinMeshes=Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedParts=skinMeshes.Length;
            if(SkinnedParts!=((mercenary||company)?1:2))throw new System.InvalidOperationException("Unexpected number of skinned meshes.");
            foreach(var skin in skinMeshes)skin.updateWhenOffscreen=true;
            pelvis=Find("Pelvis");spine=Find("Spine");chest=Find("Chest");head=Find("Head");plume=Find("Plume");
            if(knightRig)for(int i=0;i<4;i++)cape[i]=Find($"Cape_{i+1:00}");
            var l=Find("UpperArm_L");
            bool reversed=Root.InverseTransformPoint(l.position).x>0;
            for(int i=0;i<2;i++){
                string suffix=(i==0)!=reversed?"_L":"_R";
                arms[i]=Make("UpperArm"+suffix,"Forearm"+suffix,"Hand"+suffix);
                legs[i]=Make("Thigh"+suffix,"Shin"+suffix,"Foot"+suffix);
            }
            if(company){
                var arm=arms[1];
                var axis=arm.End.position-arm.Joint.position;
                palmBind=Quaternion.Inverse(Quaternion.LookRotation(axis,Root.parent.forward))*arm.End.rotation;
            }
            if(side==Side.Elmin){
                // The bare fists hang with the palms facing the body: inward is +x on the
                // left arm (at -x) and -x on the right arm.
                var figure=Root.parent;
                for(int i=0;i<2;i++){
                    Vector3 palm=figure.TransformDirection(new Vector3(-(i*2-1),0,0));
                    palmAxis[i]=Quaternion.Inverse(arms[i].End.rotation)*palm;
                }
            }
            if(knightRig){
                // rig_knight.py places the palm .093 m along the hand bone and the curled
                // fingers around an axis parallel to the figure's forward.
                var hand=arms[1].End;var figure=Root.parent;
                float length=.093f*Root.localScale.x;
                knightPalm=hand.InverseTransformPoint(hand.position+hand.up*length-figure.right*(.009f*Root.localScale.x));
                knightGrip=hand.InverseTransformDirection(figure.forward).normalized;
                knightFlat=hand.InverseTransformDirection(figure.right).normalized;
            }
            if(mercenary){
                var figure=Root.parent;
                Vector3 grip=Find("Pollaxe_Pivot").position;
                Vector3 axis=figure.InverseTransformDirection(Find("Lead_Grip").position-grip).normalized;
                Quaternion rest=Quaternion.LookRotation(axis,Vector3.forward);
                PrimaryHand=Vector3.Distance(arms[0].End.position,grip)<Vector3.Distance(arms[1].End.position,grip)?0:1;
                Transform wrist=arms[PrimaryHand].End;
                wristOffset=Quaternion.Inverse(rest)*figure.InverseTransformVector(wrist.position-grip);
                gripRotation=Quaternion.Inverse(rest)*Quaternion.Inverse(figure.rotation)*wrist.rotation;
                string supportSuffix=arms[1-PrimaryHand].End.name.Substring(4);
                supportFingers=new[]{"Index","Middle","Ring","Little","Thumb"}.Select(name=>
                    new[]{Find(name+"01"+supportSuffix),Find(name+"02"+supportSuffix),Find(name+"03"+supportSuffix)}).ToArray();
            }
            // An FBX imported into Unity can have a parent axis conversion on the root.
            // All target positions below use the actor's figure axes.
            bind=new Quaternion[bones.Length];
            for(int i=0;i<bones.Length;i++)bind[i]=bones[i].localRotation;
            bindPelvis=Root.parent.InverseTransformPoint(pelvis.position);
            foreach(var r in Root.GetComponentsInChildren<Renderer>(true))
                if(side==Side.Lion)r.sharedMaterial=Resources.Load<Material>("Characters/LionPlate");
                else if(side==Side.Huscarl)r.sharedMaterials=r.sharedMaterials.Select(m=>Resources.Load<Material>("Characters/Huscarl/"+m.name)).ToArray();
                else if(side==Side.Elmin)Boxing.Dress(r);else Recolor(r);
            if(side is Side.Lion or Side.Huscarl){
                if(arms[1].End.name!="Hand_R")Debug.LogError("Unexpected sword hand mapping "+arms[1].End.name);
                LionKit.Glove(arms[1].End,palmBind);
            }
            if(!company)AddBeltPurse();
            renderers=Root.GetComponentsInChildren<Renderer>(true);
        }
        public void AttachGear(Transform quiver,Transform scabbard)
        {
            quiver.SetParent(chest,true);
            scabbard.SetParent(pelvis,true);
        }
        private void AddBeltPurse()
        {
            if(!hide){
                ankle=Material("Articulated ankle plate",Hex(0x78828e),.65f,.44f);
                hide=Material("Oiled hide",Hex(0x39211a),0,.32f);
                flap=Material("Saddle leather",Hex(0x72432a),0,.32f);
                stud=Material("Belt rivets",Hex(0xd8a457),.62f,.49f);
            }
            var pouch=Group("Belt purse",Root.parent,new Vector3(.18f,1.015f,.156f));
            pouch.localRotation=Quaternion.Euler(3,36,-7);
            Shape("Gusset",pouch,PrimitiveType.Sphere,hide,Vector3.zero,new Vector3(.185f,.185f,.101f));
            Shape("Flap",pouch,PrimitiveType.Sphere,flap,new Vector3(0,.036f,.025f),new Vector3(.176f,.116f,.079f));
            Shape("Clasp",pouch,PrimitiveType.Cube,hide,new Vector3(0,-.004f,.059f),new Vector3(.03f,.072f,.014f));
            Shape("Catch",pouch,PrimitiveType.Sphere,stud,new Vector3(0,-.015f,.068f),Vector3.one*.022f);
            for(int i=-2;i<=2;i++)
                Shape("Stud",pouch,PrimitiveType.Sphere,stud,new Vector3(.031f*i,.056f,.062f-i*i*.0028f),Vector3.one*.009f);
            pouch.SetParent(pelvis,true);
            if(mercenary)return;
            foreach(var leg in legs){
                var cuff=Group("Boot cuff",Root.parent);
                cuff.position=leg.End.position+Root.parent.up*.042f;
                Shape("Ankle leather",cuff,PrimitiveType.Sphere,company?hide:ankle,Vector3.zero,new Vector3(.119f,.154f,.135f));
                Shape("Ankle binding",cuff,PrimitiveType.Cylinder,company?flap:ankle,Vector3.up*.023f,new Vector3(.123f,.012f,.141f));
                cuff.SetParent(leg.End,true);
            }
        }
        private Transform Find(string name)=>bones.First(t=>t.name==name);
        private Chain Make(string top,string joint,string end)
        {
            Transform a=Find(top),b=Find(joint),c=Find(end);
            return new Chain{Top=a,Joint=b,End=c,Above=Vector3.Distance(a.position,b.position),Below=Vector3.Distance(b.position,c.position)};
        }
        private void LoadEquipment(Transform sword,Transform shield)
        {
            if(company){
                // `sword` carries the bow holder for the Archer: mount the generated bow
                // there WITHOUT disabling sibling renderers (the procedural string
                // LineRenderer and nock arrow living on the holder must stay live).
                var gear=Resources.Load<GameObject>(ArcherGearResource);
                if(!gear)throw new System.InvalidOperationException("Missing Archer equipment FBX.");
                var bowNodes=gear.GetComponentsInChildren<MeshFilter>(true);
                var bowNode=bowNodes.FirstOrDefault(x=>x.name.Contains("Bow"))??(bowNodes.Length==1?bowNodes[0]:null);
                if(!bowNode)throw new System.InvalidOperationException("Archer equipment FBX has no bow mesh.");
                var mount=Group("Archer_Bow",sword);
                mount.localRotation=bowNode.transform.rotation;
                mount.localScale=bowNode.transform.lossyScale;
                mount.gameObject.AddComponent<MeshFilter>().sharedMesh=bowNode.sharedMesh;
                var bowRenderer=mount.gameObject.AddComponent<MeshRenderer>();
                bowRenderer.sharedMaterials=bowNode.GetComponent<MeshRenderer>().sharedMaterials;
                Recolor(bowRenderer);
                return;
            }
            var asset=Resources.Load<GameObject>(mercenary?"Characters/Mercenary_Pollaxe":GearResource);
            if(!asset){
                if(mercenary)throw new System.InvalidOperationException("Missing Pollaxe FBX.");
                return;
            }
            var nodes=asset.GetComponentsInChildren<MeshFilter>(true);
            if(mercenary)Mount(nodes.Single(),"Mercenary_Pollaxe",sword);
            else {
                Mount(nodes.FirstOrDefault(x=>x.name=="Gothic_LongSword"),"Gothic_LongSword",sword);
                Mount(nodes.FirstOrDefault(x=>x.name=="Gothic_HeaterShield"),"Gothic_HeaterShield",shield);
            }
        }
        private void Mount(MeshFilter node,string name,Transform holder)
        {
            if(!node)return;
            foreach(var r in holder.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            var t=DuelMeshes.Group(name,holder);
            t.localRotation=node.transform.rotation;
            t.localScale=node.transform.lossyScale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=node.sharedMesh;
            var model=t.gameObject.AddComponent<MeshRenderer>();
            model.sharedMaterials=node.GetComponent<MeshRenderer>().sharedMaterials;
            Recolor(model);
        }
        private void Recolor(Renderer renderer)
        {
            if(finish==null)finish=new Dictionary<string,Material>();
            Material[] parts=renderer.sharedMaterials;
            for(int i=0;i<parts.Length;i++){
                var raw=parts[i];
                if(!raw)continue;
                string key=(company?"ranger/":"armor/")+raw.name;
                if(!finish.TryGetValue(key,out var material)){
                    var (color,metal,gloss)=raw.name switch {
                        "Mat_PlateSteel"=>(0xb2bfcbu, .82f,.66f),"Mat_BladeSteel"=>(0xd0d3d6u,.93f,.82f),
                        "Mat_DarkSteel"=>(0x555d67u,.80f,.58f),"Mat_Chainmail"=>(0x40454du,.70f,.46f),
                        "Mat_BrassGold"=>(0xd2a455u,.84f,.70f),"Mat_Leather"=>(0x6a4937u,.03f,.38f),
                        "Mat_LeatherDark"=>(0x3b2d22u,.03f,.28f),"Mat_FabricCrimson"=>(0xa12a37u,0f,.27f),
                        "Mat_VoidDark"=>(0x121114u,0f,.10f),_=>(0x828282u,.1f,.25f)
                    };
                    (color,metal,gloss)=raw.name switch {
                        "Mat_WornSteel"=>(0x939ea8u,.85f,.66f),"Mat_BrightEdgeSteel"=>(0xcbd3dau,.92f,.80f),
                        "Mat_DarkIron"=>(0x4d4f59u,.80f,.52f),"Mat_BrassAged"=>(0xb5945cu,.78f,.64f),
                        "Mat_FurPelt"=>(0x6e5340u,0f,.16f),"Mat_BrigandineCloth"=>(0x315657u,0f,.24f),
                        "Mat_Gambeson"=>(0x83745bu,0f,.24f),"Mat_Trousers"=>(0x5f5045u,0f,.24f),
                        "Mat_LeatherWorn"=>(0x775537u,.04f,.33f),"Mat_AshWood"=>(0x745438u,.03f,.30f),
                        "Mat_Feather"=>(0x9b4333u,0f,.24f),_=>(color,metal,gloss)
                    };
                    (color,metal,gloss)=!company?(color,metal,gloss):raw.name switch {
                        "Linen" => (0xd1b991u,0f,.23f),
                        "Fur" => (0x674332u,0f,.23f),
                        "Tip" => (0x99704cu,0f,.23f),
                        "Ash" => (0x473128u,0f,.23f),
                        "Copper" => (0x813c21u,0f,.23f),
                        "Flax" => (0xb9602au,0f,.23f),
                        "Skin" => (0xbf8262u,0f,.23f),
                        "Warm" => (0x945442u,0f,.23f),
                        "Lip" => (0x803f38u,0f,.23f),
                        "Iris" => (0x427064u,0f,.23f),
                        "Ink" => (0x17232bu,0f,.23f),
                        "Piping" => (0xe6b860u,0f,.23f),
                        "ForestHose" => (0x506043u,0f,.12f),"IndigoHose" => (0x445471u,0f,.14f),
                        "Pitch" => (0x29262bu,.04f,.41f),"Russet" => (0x794128u,0f,.28f),
                        "Sea" => (0x265455u,0f,.17f),
                        "Seam" => (0x17383bu,0f,.12f),
                        "Madder" => (0x982f33u,0f,.23f),
                        "Woad" => (0x294668u,0f,.23f),
                        "Weld" => (0xc28a31u,0f,.23f),
                        // Generated Archer palette (sRGB display values from the Blender generator).
                        "Mat_RangerGreen"=>(0x28533bu,0f,.12f),"Mat_TunicCloth"=>(0x665737u,0f,.11f),
                        "Mat_MaskCloth"=>(0x262e29u,0f,.10f),"Mat_Trousers"=>(0x36302bu,0f,.12f),
                        "Mat_LeatherTan"=>(0x765421u,0f,.42f),"Mat_LeatherDark"=>(0x3d2413u,0f,.36f),
                        "Mat_SkinShadow"=>(0x9c6e4fu,0f,.28f),"Mat_EyeDark"=>(0x170f0bu,0f,.65f),
                        "Mat_EyeWhite"=>(0xebe6d6u,0f,.72f),"Mat_IrisBrown"=>(0x422216u,0f,.70f),
                        "Mat_HairDark"=>(0x2b1d14u,0f,.18f),"Mat_Steel"=>(0x9ea6b0u,.94f,.74f),
                        "Mat_Brass"=>(0xd99e40u,.92f,.69f),"Mat_YewWood"=>(0x8c5226u,0f,.52f),
                        "Mat_ArrowWood"=>(0xa88052u,0f,.42f),"Mat_BoneHorn"=>(0xe0d4b8u,0f,.62f),
                        "Mat_Bowstring"=>(0xccc7a6u,0f,.22f),"Mat_Fletching"=>(0xe6dbc7u,0f,.25f),
                        "Mat_FletchingRed"=>(0xad291fu,0f,.25f),_=>(color,metal,gloss)
                    };
                    material=Material(raw.name+" · arena",Hex(color),metal,gloss);
                    if(metal>=.6f){
                        DetailMaps();
                        bool blade=raw.name is "Mat_BladeSteel" or "Mat_BrightEdgeSteel";
                        material.SetTexture("_BumpMap",detailNormal);material.SetFloat("_BumpScale",blade?.025f:.08f);
                        material.SetTexture("_MetallicGlossMap",detailGloss);material.SetFloat("_GlossMapScale",1f);
                        material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICGLOSSMAP");
                    }
                    finish.Add(key,material);
                }
                parts[i]=material;
            }
            renderer.sharedMaterials=parts;
        }
        public void Pose(Fighter f,DuelGait gait,Vector3 leftHand,Vector3 rightHand,float clock,bool firstPerson,PollaxePose? held=null,Transform heldItem=null,Vector3? swordAim=null)
        {
            if(f.Side==Side.Elmin){
                head.localScale=Vector3.one*(firstPerson?.001f:1f);
                firstPerson=false;
            }
            foreach(var renderer in renderers)renderer.enabled=!firstPerson;
            // Keep hidden bones current for embedded projectiles and camera changes.
            for(int i=1;i<bones.Length;i++)bones[i].localRotation=bind[i];
            Transform figure=Root.parent;
            pelvis.position=figure.TransformPoint(bindPelvis+Vector3.up*gait.Pelvis+Vector3.right*gait.Sway);
            Add(figure,pelvis,new Vector3(0,-gait.Twist*.47f,gait.Direction.x*gait.Motion*-4+gait.Roll));
            float twist=0,drive=0,bank=-gait.Direction.x*gait.Motion*(3+gait.Run*5);
            if(f.Attack is Technique move){
                Strike strike=DuelRules.Move(f.Side,move);
                float t=f.AttackTime;
                float wind=Mathf.SmoothStep(0,1,t/strike.Wind);
                float swing=Mathf.SmoothStep(0,1,(t-strike.Wind)/strike.Active);
                float weight=wind*(1-Mathf.SmoothStep(0,1,(t-strike.Wind-strike.Active)/strike.Recovery));
                twist=Mathf.Lerp(strike.StartAngle,strike.EndAngle,swing)*.27f*weight;
                drive=(move==Technique.Rising?Mathf.Lerp(14,-4,swing):
                    Mathf.Lerp(-6,strike.Poke?14:move==Technique.Vertical?17:9,swing))*weight;
                bank+=Mathf.Lerp(strike.StartAngle,strike.EndAngle,swing)*.094f*weight;
            }
            if(f.Side is Side.Swordsman or Side.Huscarl){
                var w=f.GuardPose;
                twist+=f.GuardBlend*(w.x*-24+w.z*14-w.y*12-w.w*11);
                drive+=f.GuardBlend*(w.w*12-w.y*8);
                bank+=f.GuardBlend*(w.x*5-w.z*6);
                drive-=Mathf.Sin(f.ParryPulse*Mathf.PI)*f.ParryPulse*11;
            }
            if(f.Side==Side.Elmin)Boxing.Body(f,ref twist,ref drive,ref bank);
            float breath=Mathf.Sin(clock*2.1f+(int)f.Side)*1.25f*(1-gait.Motion);
            float recoil=Mathf.Sin(Mathf.Clamp01(f.Recoil/.26f)*Mathf.PI);
            Add(figure,spine,new Vector3(gait.Lean*.37f+drive*.45f,gait.Twist*.53f+twist*.39f,0));
            Add(figure,chest,new Vector3(gait.Lean*.59f+drive*.55f+breath-recoil*9,gait.Twist*.48f+twist*.61f+f.GuardBlend*8,bank-recoil*6-gait.Roll*.8f));
            Add(figure,head,new Vector3(-gait.Lean*.76f-drive*.56f-breath-recoil*4,-gait.Twist*.31f-twist*.7f,0));
            Add(figure,plume,new Vector3(Mathf.Sin(gait.Phase*2+.4f)*gait.Motion*5,Mathf.Sin(clock*3)*2,0));
            for(int i=0;i<4&&knightRig;i++)
                Add(figure,cape[i],new Vector3(2.7f+gait.Motion*gait.Run*(i==0?11:3)+Mathf.Sin(clock*5.5f-i*.64f)*(1.2f+gait.Motion*2),
                    gait.Twist*.19f+Mathf.Sin(clock*2.9f-i*.56f)*(i+1)*.58f,0));
            for(int i=0;i<2;i++){
                var leg=legs[i];
                var foot=figure.TransformPoint(gait.Foot(i)+(f.Side==Side.Elmin?new Vector3(.055f,0,-.065f)*(i*2-1)*(1-gait.Motion):Vector3.zero));
                float pitch=gait.FootPitch(i);
                // Roll over the toe or heel without pushing the sole into the ground.
                foot+=figure.up*(Mathf.Sin(Mathf.Abs(pitch)*Mathf.Deg2Rad)*(pitch>0?.135f:.065f));
                var footRot=leg.End.rotation;
                Drive(leg,foot,figure.forward+figure.right*(i*2-1)*.11f);
                leg.End.rotation=Quaternion.AngleAxis(pitch,figure.right)*footRot;
                if(held is PollaxePose frame){
                    DriveMercenaryArm(figure,arms[i],i,frame);
                    continue;
                }
                Vector3 hand=i==0?leftHand:rightHand;
                if(f.Side==Side.Elmin){
                    var chain=arms[i];
                    var target=figure.TransformPoint(hand);
                    int sign=i*2-1;
                    Vector3 poleDir=figure.TransformDirection(new Vector3(sign*.68f,-.85f,-.22f));
                    DuelGait.Solve(chain.Top.position,target,poleDir,chain.Above,chain.Below+.105f,out var bend,out _);
                    Drive(chain,target-(target-bend).normalized*.105f,poleDir);
                    var axis=chain.End.position-chain.Joint.position;
                    chain.End.rotation=Quaternion.FromToRotation(axis,target-chain.End.position)*chain.End.rotation;
                    // Keep the palm turned inward toward the guard line instead of rolling
                    // with the forearm, so a fist held out left or right stays a clean fist.
                    Vector3 dir=target-chain.End.position;
                    if(dir.sqrMagnitude>.0004f){
                        dir.Normalize();
                        Vector3 want=figure.TransformDirection(new Vector3(-sign*.90f,-.34f,-.22f));
                        Vector3 have=chain.End.rotation*palmAxis[i];
                        Vector3 from=Vector3.ProjectOnPlane(have,dir),to=Vector3.ProjectOnPlane(want,dir);
                        if(from.sqrMagnitude>.0004f&&to.sqrMagnitude>.0004f){
                            float turn=Vector3.SignedAngle(from,to,dir);
                            chain.End.rotation=Quaternion.AngleAxis(Mathf.Clamp(turn,-110f,110f),dir)*chain.End.rotation;
                        }
                    }
                    continue;
                }
                if(heldItem&&i==1){
                    if(f.Side is Side.Huscarl or Side.Swordsman or Side.Lion)PoseFalchion(figure,figure.TransformPoint(hand),heldItem,f);
                    else PoseToolArm(figure,figure.TransformPoint(hand),heldItem);
                    continue;
                }
                if(company){
                    var arm=arms[i];
                    Vector3 grip=figure.TransformPoint(hand);
                    Vector3 pole=figure.right*(i*2-1)*.65f-figure.up*.62f-figure.forward*.33f;
                    // Use the forearm direction from a provisional solve to locate the palm.
                    DuelGait.Solve(arm.Top.position,grip,pole,arm.Above,arm.Below+.083f,out var elbow,out _);
                    Drive(arm,grip-(grip-elbow).normalized*.083f,pole);
                    Vector3 along=arm.End.position-arm.Joint.position;
                    arm.End.rotation=Quaternion.FromToRotation(along,grip-arm.End.position)*arm.End.rotation;
                    continue;
                }
                Vector3 wrist=hand+new Vector3((i*2-1)*-.012f,.011f,-.057f);
                Drive(arms[i],figure.TransformPoint(wrist),figure.right*(i*2-1)*.65f-figure.up*.62f-figure.forward*.33f);
            }
            if(knightRig&&swordAim is Vector3 aim){
                // Turn the gauntlet so the hilt runs through the curled fingers.
                var hand=arms[1].End;
                Quaternion natural=hand.rotation;
                Quaternion full=Quaternion.FromToRotation(natural*knightGrip,aim)*natural;
                float angle=Quaternion.Angle(natural,full);
                if(angle>85f)full=Quaternion.Slerp(natural,full,85f/angle);
                hand.rotation=full;
            }
        }
        private void PoseFalchion(Transform figure,Vector3 target,Transform item,Fighter f)
        {
            var arm=arms[1];
            const float reach=.075f*1.06f;
            var w=f.GuardPose;
            float guard=f.Side==Side.Lion?0:f.GuardBlend;
            Vector3 pole=figure.right*(.32f+guard*(.36f*w.y+.24f*w.x))
                -figure.up*(.80f-guard*w.y*.42f)-figure.forward*(.40f+guard*w.z*.23f);
            Vector3 axis=item.forward;
            // Keep some elbow flexion, including when a swing travels beyond reach.
            Vector3 shoulder=arm.Top.position;
            target=shoulder+Vector3.ClampMagnitude(target-shoulder,arm.Above+arm.Below+reach-.07f);
            // Transport a palm reference along the sword axis. Unlike projecting
            // the forearm onto that axis, this stays defined in a straight lunge.
            Quaternion transport=Quaternion.FromToRotation(figure.forward,axis);
            float work=0;
            if(f.Attack is Technique move){
                var a=DuelRules.Move(f.Side,move);
                work=Mathf.SmoothStep(0,1,f.AttackTime/a.Wind)*
                     (1-Mathf.SmoothStep(0,1,(f.AttackTime-a.Wind-a.Active)/a.Recovery));
            }
            float guardRoll=w.x*124+w.y*85+w.z*200+w.w*77;
            float side=Vector3.Dot(axis,figure.right);
            float roll=Mathf.Lerp(Mathf.Lerp(183f,guardRoll,guard),180+side*88f,work);
            Vector3 reference=transport*(Quaternion.AngleAxis(-roll,figure.forward)*figure.up);
            DuelGait.Solve(shoulder,target,pole,arm.Above,arm.Below+reach,out var elbow,out _);
            Vector3 along=(target-elbow).normalized;
            Vector3 tangent=Vector3.Cross(axis,reference);
            float adjustment=Mathf.Atan2(Vector3.Dot(along,tangent),.66f+Mathf.Abs(Vector3.Dot(along,reference)));
            Vector3 normal=reference*Mathf.Cos(adjustment)+tangent*Mathf.Sin(adjustment);
            Vector3 palm=normal.normalized*GloveSpan.y+axis*GloveSpan.z;
            Vector3 span=axis*GloveSpan.y-normal.normalized*GloveSpan.z;
            // Let the elbow share a turn before the wrist reaches its limit.
            Vector3 wristGoal=target-palm*reach;
            Vector3 elbowGuide=Vector3.ProjectOnPlane(-palm,wristGoal-shoulder);
            Drive(arm,wristGoal,pole-elbowGuide.magnitude*palm*.95f);
            var forearm=arm.End.position-arm.Joint.position;
            var limited=Vector3.RotateTowards(forearm.normalized,palm,42f*Mathf.Deg2Rad,0);
            var correction=Quaternion.FromToRotation(palm,limited);
            arm.End.rotation=correction*Quaternion.LookRotation(palm,span)*palmBind;
            item.rotation=correction*item.rotation;
            item.position=arm.End.position+limited*reach-item.forward*.055f;
        }
        private void PoseToolArm(Transform figure,Vector3 target,Transform blade)
        {
            var arm=arms[1];
            const float reach=.075f*1.06f;
            Vector3 pole=figure.right*.36f-figure.up*.87f-figure.forward*.18f;
            // Re-solve for the offset of the palm from the wrist. Stop at full
            // arm extension instead of stretching the held mesh to reach the tip.
            DuelGait.Solve(arm.Top.position,target,pole,arm.Above,arm.Below+reach,out var elbow,out _);
            Vector3 palm=(target-elbow).normalized;
            Vector3 axis=blade.forward;
            for(int pass=0;pass<3;pass++){
                DuelGait.Solve(arm.Top.position,target-palm*reach,pole,arm.Above,arm.Below,out elbow,out var wrist);
                Vector3 along=(wrist-elbow).normalized;
                Vector3 across=Vector3.ProjectOnPlane(along,axis);
                if(across.sqrMagnitude<.002f)across=Vector3.ProjectOnPlane(-pole,axis);
                palm=Vector3.RotateTowards(along,across.normalized,.92f,0);
            }
            Drive(arm,target-palm*reach,pole);
            Vector3 span=Vector3.ProjectOnPlane(axis,palm);
            if(span.sqrMagnitude<.0001f)span=Vector3.ProjectOnPlane(figure.up,palm);
            arm.End.rotation=Quaternion.LookRotation(palm,span)*palmBind;
            blade.position=arm.End.position+palm*reach-axis*.055f;
        }

        private void DriveMercenaryArm(Transform figure,Chain arm,int index,PollaxePose frame)
        {
            float sign=index*2-1;
            bool primary=index==PrimaryHand;
            Vector3 pole=figure.right*sign*.67f-figure.up*.57f-figure.forward*.23f;
            Vector3 offset=primary?frame.Rotation*wristOffset:
                frame.Axis*(PollaxePose.GripSpacing-.044f)+figure.right*sign*.046f-figure.up*.034f;
            Drive(arm,frame.Grip+offset,pole);
            if(primary){
                arm.End.rotation=frame.Rotation*gripRotation;
                return;
            }
            var palm=arm.End.rotation;
            var desired=frame.Grip+frame.Axis*PollaxePose.GripSpacing-arm.End.position;
            var actual=supportFingers[1][0].position-arm.End.position;
            if(desired.sqrMagnitude>.0001f&&actual.sqrMagnitude>.0001f)
                arm.End.rotation=Quaternion.Slerp(palm,Quaternion.FromToRotation(actual,desired)*palm,.73f);
            foreach(var digit in supportFingers)
                for(int i=0;i<2;i++){
                    var joint=digit[i];var next=digit[i+1];
                    var line=joint.position-frame.Grip;
                    var target=frame.Grip+frame.Axis*Vector3.Dot(line,frame.Axis)-joint.position;
                    if(target.sqrMagnitude<.0001f||Vector3.Distance(frame.Grip,arm.End.position)>.56f)continue;
                    var curl=Quaternion.FromToRotation(next.position-joint.position,target);
                    joint.rotation=Quaternion.RotateTowards(Quaternion.identity,curl,i==0?23:35)*joint.rotation;
                }
        }
        // Blend from the current pose into a stagger, hip contact, then shoulder contact.
        // All stages use the replay clock so scrubbing never integrates a second fall.
        private Quaternion[] transition;
        internal Transform ImpactBone(Region region,Vector3 point)
        {
            if(region==Region.Head)return head;
            if(region==Region.Torso){
                float y=Root.parent.InverseTransformPoint(point).y;
                return y<1.04f?pelvis:y<1.27f?spine:chest;
            }
            // Compare posed bone segments, including crossed arms and moving legs.
            float best=float.PositiveInfinity;
            Transform nearest=chest;
            void Consider(Transform start,Transform end)
            {
                Vector3 delta=end.position-start.position;
                float t=Mathf.Clamp01(Vector3.Dot(point-start.position,delta)/Mathf.Max(.00001f,delta.sqrMagnitude));
                float distance=(point-start.position-t*delta).sqrMagnitude;
                if(distance<best){best=distance;nearest=start;}
            }
            foreach(var chain in region==Region.Leg?legs:arms){
                Consider(chain.Top,chain.Joint);
                Consider(chain.Joint,chain.End);
            }
            return nearest;
        }
        internal Vector3 Hip=>pelvis.position;
        internal Vector3 Crown=>head.position;
        internal void Collapse(Fighter f)
        {
            Transform frame=Root.parent;
            float t=f.Death*(f.Side switch {Side.Knight=>.96f,Side.Mercenary=>.98f,Side.Archer=>1.1f,
                Side.Huscarl=>1.02f,Side.Swordsman=>1.06f,Side.Crossbowman=>1.04f,_=>1f});
            float Ease(float start,float stop)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,stop,t));
            float blend=Ease(0,.21f),buckle=Ease(.06f,.54f),sit=Ease(.30f,.62f);
            float back=Ease(.36f,.82f),rest=Ease(.81f,1f);
            float jolt=Mathf.Sin(Mathf.PI*Ease(0,.24f));
            float bounce=Mathf.Sin(Mathf.PI*Ease(.80f,.99f));
            float side=f.Side is Side.Knight or Side.Swordsman or Side.Crossbowman?-1:1;
            Vector3 live=pelvis.position;
            transition??=new Quaternion[bones.Length];
            for(int i=1;i<bones.Length;i++){
                if(blend<1)transition[i]=bones[i].localRotation;
                bones[i].localRotation=bind[i];
            }
            float y=bindPelvis.y-(bindPelvis.y-.43f)*buckle-(knightRig||mercenary?.291f:.31f)*sit+.023f*bounce;
            var centre=new Vector3(side*(.125f*buckle+.078f*back),y,-.32f*buckle-.19f*sit);
            pelvis.position=frame.TransformPoint(centre);
            // Heavier fighters settle squarely. Lighter fighters twist onto one hip.
            float turn=f.Side switch {Side.Archer=>18,Side.Huscarl=>-17,Side.Swordsman=>21,Side.Crossbowman=>-11,Side.Axeman=>-7,_=>0};
            float pitch=-21*buckle-66*back;
            Add(frame,pelvis,new Vector3(pitch,side*6*buckle,side*6*sit));
            Add(frame,spine,new Vector3(20*buckle-23*back+5*bounce,0,-side*6*buckle+turn*Ease(.43f,.83f)));
            Add(frame,chest,new Vector3(-14*jolt+13*buckle-16*back+4*rest,side*(15*buckle-14*back),-side*4*buckle));
            Add(frame,head,new Vector3(-11*jolt+22*buckle-16*Ease(.66f,.92f),side*(8*buckle+29*rest),-side*6*back));
            if(knightRig){
                Add(frame,plume,new Vector3(19*back,0,-side*19*rest));
                Add(frame,cape[0],new Vector3(-23*buckle+26*back,0,0));
            }
            for(int i=0;i<2;i++){
                float s=i*2-1;
                bool leading=s==side;
                float slide=Ease(leading?.29f:.44f,leading?.74f:.94f);
                Vector3 ankle=new Vector3(s*(.16f+.23f*slide)+side*.11f*sit,
                    .108f+.045f*Mathf.Sin(slide*Mathf.PI),.03f+(leading?.29f:.17f)*slide);
                if(!leading){
                    float fold=f.Side switch{Side.Huscarl=>.16f,Side.Swordsman=>.23f,Side.Archer=>.16f,Side.Knight=>.11f,_=>0};
                    ankle.z-=fold*slide;
                    ankle.x+=s*fold*.47f*slide;
                }
                var leg=legs[i];
                var footRot=leg.End.rotation;
                Drive(leg,frame.TransformPoint(ankle),frame.TransformDirection(new Vector3(s*(.12f+.46f*sit),buckle,1-sit)));
                leg.End.rotation=frame.rotation*Quaternion.Euler(-78*slide,s*19*slide,s*16*slide)*Quaternion.Inverse(frame.rotation)*footRot;
                var arm=arms[i];
                float reach=Ease(.12f,leading?.55f:.71f);
                float loose=Ease(leading?.53f:.66f,leading?.85f:.97f);
                var wrist=new Vector3(s*(.34f+.18f*reach+(leading?.11f:.025f)*loose)+side*.18f*sit,
                    1.07f-.33f*buckle-.59f*reach-.055f*loose,.19f-.29f*buckle-.56f*reach-(leading?.08f:.29f)*loose);
                if(!leading&&f.Side is Side.Archer or Side.Swordsman){
                    // Leave one forearm draped across the lower chest.
                    wrist=Vector3.Lerp(wrist,new Vector3(side*.08f,.39f,-.78f),Ease(.31f,.77f));
                }else if(leading&&f.Side==Side.Axeman)wrist.z-=.46f*loose;
                Vector3 pole=new Vector3(s*.74f,-.55f*(1-reach)+.03f,-.63f);
                Drive(arm,frame.TransformPoint(wrist),frame.TransformDirection(pole));
                Add(frame,arm.End,new Vector3(15*loose,0,s*16*loose));
            }
            if(blend<1){
                pelvis.position=Vector3.Lerp(live,pelvis.position,blend);
                for(int i=1;i<bones.Length;i++)bones[i].localRotation=Quaternion.Slerp(transition[i],bones[i].localRotation,blend);
            }
        }

        private static void Add(Transform figure,Transform node,Vector3 euler)
            =>node.rotation=figure.rotation*Quaternion.Euler(euler)*Quaternion.Inverse(figure.rotation)*node.rotation;

        private static void Drive(Chain chain,Vector3 goal,Vector3 pole)
        {
            DuelGait.Solve(chain.Top.position,goal,pole,chain.Above,chain.Below,out var bend,out var end);
            chain.Top.rotation=Quaternion.FromToRotation(chain.Joint.position-chain.Top.position,bend-chain.Top.position)*chain.Top.rotation;
            chain.Joint.rotation=Quaternion.FromToRotation(chain.End.position-chain.Joint.position,end-chain.Joint.position)*chain.Joint.rotation;
        }
    }
}
