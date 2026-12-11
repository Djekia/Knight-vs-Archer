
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
        private static Dictionary<string,Material> finish;
        public Transform Root {get;}
        private readonly Transform[] bones;
        private readonly Quaternion[] bind;
        private readonly Transform pelvis, spine, chest, head, plume;
        private readonly Transform[] cape=new Transform[4];
        private readonly Chain[] arms=new Chain[2], legs=new Chain[2];
        private readonly Vector3 bindPelvis;
        private readonly Renderer[] renderers;
        private readonly bool mercenary;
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
            bool mercenary=side==Side.Mercenary;
            var prefab=Resources.Load<GameObject>(mercenary?"Characters/Mercenary":BodyResource);
            if(!prefab)return null;
            var asset=Object.Instantiate(prefab,socket,false);
            var transforms=asset.GetComponentsInChildren<Transform>(true);
            if(!transforms.Any(t=>t.name=="Pelvis")||!transforms.Any(t=>t.name=="Forearm_R")){
                Object.Destroy(asset);
                return null;
            }
            try
            {
                var rig=new BipedSkin(asset.transform,mercenary);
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
        private BipedSkin(Transform root,bool mercenary)
        {
            Root=root;this.mercenary=mercenary;
            Root.name=mercenary?"Mercenary • skinned armor":"Gothic Knight • skinned armor";
            Root.localScale=Vector3.one*1.078f;
            bones=Root.GetComponentsInChildren<Transform>(true);
            var skinMeshes=Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedParts=skinMeshes.Length;
            if(SkinnedParts!=(mercenary?1:2))throw new System.InvalidOperationException("Unexpected number of skinned meshes.");
            foreach(var skin in skinMeshes)skin.updateWhenOffscreen=true;
            pelvis=Find("Pelvis");spine=Find("Spine");chest=Find("Chest");head=Find("Head");plume=Find("Plume");
            if(!mercenary)for(int i=0;i<4;i++)cape[i]=Find($"Cape_{i+1:00}");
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
            renderers=Root.GetComponentsInChildren<Renderer>(true);
            foreach(var r in renderers)Recolor(r);
        }
        private Transform Find(string name)=>bones.First(t=>t.name==name);
        private Chain Make(string top,string joint,string end)
        {
            Transform a=Find(top),b=Find(joint),c=Find(end);
            return new Chain{Top=a,Joint=b,End=c,Above=Vector3.Distance(a.position,b.position),Below=Vector3.Distance(b.position,c.position)};
        }
        private void LoadEquipment(Transform sword,Transform shield)
        {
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
        private static void Mount(MeshFilter node,string name,Transform holder)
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
        private static void Recolor(Renderer renderer)
        {
            if(finish==null)finish=new Dictionary<string,Material>();
            Material[] parts=renderer.sharedMaterials;
            for(int i=0;i<parts.Length;i++){
                var raw=parts[i];
                if(!raw)continue;
                if(!finish.TryGetValue(raw.name,out var material)){
                    var (color,metal,gloss)=raw.name switch {
                        "Mat_PlateSteel"=>(0x9ba4aau,.83f,.68f),"Mat_BladeSteel"=>(0xc5c7c9u,.91f,.78f),
                        "Mat_DarkSteel"=>(0x4d545du,.74f,.50f),"Mat_Chainmail"=>(0x3a3e45u,.65f,.40f),
                        "Mat_BrassGold"=>(0xc3954eu,.78f,.59f),"Mat_Leather"=>(0x614232u,.03f,.33f),
                        "Mat_LeatherDark"=>(0x36291fu,.03f,.23f),"Mat_FabricCrimson"=>(0x772d34u,0f,.24f),
                        "Mat_VoidDark"=>(0x121114u,0f,.10f),_=>(0x828282u,.1f,.25f)
                    };
                    (color,metal,gloss)=raw.name switch {
                        "Mat_WornSteel"=>(0x87919au,.79f,.55f),"Mat_BrightEdgeSteel"=>(0xbfc8d0u,.90f,.70f),
                        "Mat_DarkIron"=>(0x454750u,.75f,.42f),"Mat_BrassAged"=>(0xa28452u,.69f,.51f),
                        "Mat_FurPelt"=>(0x6e5340u,0f,.16f),"Mat_BrigandineCloth"=>(0x526356u,0f,.19f),
                        "Mat_Gambeson"=>(0x83745bu,0f,.20f),"Mat_Trousers"=>(0x5f5045u,0f,.20f),
                        "Mat_LeatherWorn"=>(0x775537u,.04f,.28f),"Mat_AshWood"=>(0x745438u,.03f,.25f),
                        "Mat_Feather"=>(0x9b4333u,0f,.24f),_=>(color,metal,gloss)
                    };
                    material=Material(raw.name+" · arena",Hex(color),metal,gloss);
                    finish.Add(raw.name,material);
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
            pelvis.position=figure.TransformPoint(bindPelvis+Vector3.up*gait.Pelvis);
            Add(figure,pelvis,new Vector3(0,-gait.Twist*.47f,gait.Direction.x*gait.Motion*-4));
            float attackTurn=f.Attack.HasValue?Mathf.Sin(Mathf.Clamp01(f.AttackTime/DuelRules.Move(f.Side,f.Attack.Value).Duration)*Mathf.PI):0;
            Add(figure,spine,new Vector3(gait.Lean*.37f,gait.Twist*.53f,0));
            Add(figure,chest,new Vector3(gait.Lean*.59f,gait.Twist*.48f+attackTurn*10+f.GuardBlend*8,-f.Recoil*16));
            Add(figure,head,new Vector3(-gait.Lean*.76f-f.Recoil*10,-gait.Twist*.31f,0));
            Add(figure,plume,new Vector3(Mathf.Sin(gait.Phase*2+.4f)*gait.Motion*5,Mathf.Sin(clock*3)*2,0));
            for(int i=0;i<4&&!mercenary;i++)
                Add(figure,cape[i],new Vector3(2.7f+gait.Motion*gait.Run*(i==0?11:3)+Mathf.Sin(clock*5.5f-i*.64f)*(1.2f+gait.Motion*2),
                    gait.Twist*.19f+Mathf.Sin(clock*2.9f-i*.56f)*(i+1)*.58f,0));
            for(int i=0;i<2;i++){
                var leg=legs[i];
                var foot=figure.TransformPoint(gait.Foot(i));
                var footRot=leg.End.rotation;
                Drive(leg,foot,figure.forward+figure.right*(i*2-1)*.11f);
                leg.End.rotation=Quaternion.AngleAxis(gait.FootPitch(i),figure.right)*footRot;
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
