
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
        private const string ArcherResource="Characters/Archer_Rigged";
        private const string ArcherGearResource="Characters/Archer_Equipment";
        private static Dictionary<string,Material> finish;
        private static Material hide,flap,stud,ankle;
        public Transform Root {get;}
        private readonly Transform[] bones;
        private readonly Quaternion[] bind;
        private readonly Transform pelvis, spine, chest, head, plume;
        private readonly Transform[] cape=new Transform[4];
        private readonly Chain[] arms=new Chain[2], legs=new Chain[2];
        private readonly Vector3 bindPelvis;
        private readonly Renderer[] renderers;
        private readonly bool mercenary,archer,knightRig;
        private readonly Vector3 wristOffset;
        private readonly Quaternion gripRotation;
        private readonly Transform[][] supportFingers;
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
            bool mercenary=side==Side.Mercenary,archer=side==Side.Archer;
            var prefab=Resources.Load<GameObject>(mercenary?"Characters/Mercenary":archer?ArcherResource:BodyResource);
            if(!prefab)return null;
            var asset=Object.Instantiate(prefab,socket,false);
            var transforms=asset.GetComponentsInChildren<Transform>(true);
            if(!transforms.Any(t=>t.name=="Pelvis")||!transforms.Any(t=>t.name=="Forearm_R")){
                Object.Destroy(asset);
                return null;
            }
            try
            {
                var rig=new BipedSkin(asset.transform,mercenary,archer);
                var animator=asset.GetComponent<Animator>();
                if(animator)animator.enabled=false;
                rig.LoadEquipment(weapon,shield);
                return rig;
            }
            catch(System.InvalidOperationException e)
            {
                Debug.LogError(side+" rig has a missing joint. "+e.Message);
                Object.Destroy(asset);
                return null;
            }
        }
        private BipedSkin(Transform root,bool mercenary,bool archer)
        {
            Root=root;this.mercenary=mercenary;this.archer=archer;knightRig=!mercenary&&!archer;
            Root.name=mercenary?"Mercenary • skinned armor":archer?"Archer • skinned ranger":"Gothic Knight • skinned armor";
            // Archer FBX is authored at 1.86 m; 1.06 brings pelvis/leg proportions onto the
            // game's gait targets (pelvis ~1.0 m, hood top just under the Knight's helm).
            Root.localScale=Vector3.one*(archer?1.06f:1.078f);
            bones=Root.GetComponentsInChildren<Transform>(true);
            var skinMeshes=Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedParts=skinMeshes.Length;
            if(SkinnedParts!=((mercenary||archer)?1:2))throw new System.InvalidOperationException("Unexpected number of skinned meshes.");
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
            foreach(var r in Root.GetComponentsInChildren<Renderer>(true))Recolor(r);
            AddBeltPurse();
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
                Shape("Ankle leather",cuff,PrimitiveType.Sphere,archer?hide:ankle,Vector3.zero,new Vector3(.119f,.154f,.135f));
                Shape("Ankle binding",cuff,PrimitiveType.Cylinder,archer?flap:ankle,Vector3.up*.023f,new Vector3(.123f,.012f,.141f));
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
            if(archer){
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
                string key=(archer?"ranger/":"armor/")+raw.name;
                if(!finish.TryGetValue(key,out var material)){
                    var (color,metal,gloss)=raw.name switch {
                        "Mat_PlateSteel"=>(0xa7b4c0u,.74f,.54f),"Mat_BladeSteel"=>(0xc5c7c9u,.91f,.78f),
                        "Mat_DarkSteel"=>(0x4d545du,.74f,.50f),"Mat_Chainmail"=>(0x3a3e45u,.65f,.40f),
                        "Mat_BrassGold"=>(0xc3954eu,.78f,.59f),"Mat_Leather"=>(0x614232u,.03f,.33f),
                        "Mat_LeatherDark"=>(0x36291fu,.03f,.23f),"Mat_FabricCrimson"=>(0x962532u,0f,.24f),
                        "Mat_VoidDark"=>(0x121114u,0f,.10f),_=>(0x828282u,.1f,.25f)
                    };
                    (color,metal,gloss)=raw.name switch {
                        "Mat_WornSteel"=>(0x87919au,.79f,.55f),"Mat_BrightEdgeSteel"=>(0xbfc8d0u,.90f,.70f),
                        "Mat_DarkIron"=>(0x454750u,.75f,.42f),"Mat_BrassAged"=>(0xa28452u,.69f,.51f),
                        "Mat_FurPelt"=>(0x6e5340u,0f,.16f),"Mat_BrigandineCloth"=>(0x315657u,0f,.19f),
                        "Mat_Gambeson"=>(0x83745bu,0f,.20f),"Mat_Trousers"=>(0x5f5045u,0f,.20f),
                        "Mat_LeatherWorn"=>(0x775537u,.04f,.28f),"Mat_AshWood"=>(0x745438u,.03f,.25f),
                        "Mat_Feather"=>(0x9b4333u,0f,.24f),_=>(color,metal,gloss)
                    };
                    (color,metal,gloss)=!archer?(color,metal,gloss):raw.name switch {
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
                    finish.Add(key,material);
                }
                parts[i]=material;
            }
            renderer.sharedMaterials=parts;
        }
        public void Pose(Fighter f,DuelGait gait,Vector3 leftHand,Vector3 rightHand,float clock,bool firstPerson,PollaxePose? held=null)
        {
            foreach(var renderer in renderers)renderer.enabled=!firstPerson;
            if(firstPerson)return;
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
                var foot=figure.TransformPoint(gait.Foot(i));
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
                Vector3 wrist=hand+new Vector3((i*2-1)*-.012f,.011f,-.057f);
                Drive(arms[i],figure.TransformPoint(wrist),figure.right*(i*2-1)*.65f-figure.up*.62f-figure.forward*.33f);
            }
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
