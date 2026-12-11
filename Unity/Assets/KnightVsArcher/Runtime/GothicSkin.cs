
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class GothicSkin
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
        public int BoneCount=>bones.Length;
        public int SkinnedParts {get;}
        private struct Chain
        {
            public Transform Top, Joint, End;
            public float Above, Below;
        }

        public static GothicSkin Build(Transform socket,Transform sword,Transform shield)
        {
            var prefab=Resources.Load<GameObject>(BodyResource);
            if(!prefab)return null;
            var asset=Object.Instantiate(prefab,socket,false);
            var transforms=asset.GetComponentsInChildren<Transform>(true);
            if(!transforms.Any(t=>t.name=="Pelvis")||!transforms.Any(t=>t.name=="Forearm_R")){
                Object.Destroy(asset);
                return null;
            }
            try
            {
                var rig=new GothicSkin(asset.transform);
                var animator=asset.GetComponent<Animator>();
                if(animator)animator.enabled=false;
                rig.LoadEquipment(sword,shield);
                return rig;
            }
            catch(System.InvalidOperationException e)
            {
                Debug.LogError("Gothic Knight rig has a missing joint. "+e.Message);
                Object.Destroy(asset);
                return null;
            }
        }
        private GothicSkin(Transform root)
        {
            Root=root;
            Root.name="Gothic Knight • skinned armor";
            Root.localScale=Vector3.one*1.078f;
            bones=Root.GetComponentsInChildren<Transform>(true);
            var skinMeshes=Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedParts=skinMeshes.Length;
            if(SkinnedParts!=2)throw new System.InvalidOperationException("Expected skinned armor and cape.");
            foreach(var skin in skinMeshes)skin.updateWhenOffscreen=true;
            pelvis=Find("Pelvis");spine=Find("Spine");chest=Find("Chest");head=Find("Head");plume=Find("Plume");
            for(int i=0;i<4;i++)cape[i]=Find($"Cape_{i+1:00}");
            var l=Find("UpperArm_L");
            bool reversed=Root.InverseTransformPoint(l.position).x>0;
            for(int i=0;i<2;i++){
                string suffix=(i==0)!=reversed?"_L":"_R";
                arms[i]=Make("UpperArm"+suffix,"Forearm"+suffix,"Hand"+suffix);
                legs[i]=Make("Thigh"+suffix,"Shin"+suffix,"Foot"+suffix);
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
            var asset=Resources.Load<GameObject>(GearResource);
            if(!asset)return;
            var nodes=asset.GetComponentsInChildren<MeshFilter>(true);
            Mount(nodes,"Gothic_LongSword",sword);
            Mount(nodes,"Gothic_HeaterShield",shield);
        }
        private static void Mount(MeshFilter[] nodes,string name,Transform holder)
        {
            var node=nodes.FirstOrDefault(x=>x.name==name);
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
                    material=Material(raw.name+" · arena",Hex(color),metal,gloss);
                    finish.Add(raw.name,material);
                }
                parts[i]=material;
            }
            renderer.sharedMaterials=parts;
        }
        public void Pose(Fighter f,DuelGait gait,Vector3 leftHand,Vector3 rightHand,float clock,bool firstPerson)
        {
            foreach(var renderer in renderers)renderer.enabled=!firstPerson;
            if(firstPerson)return;
            for(int i=1;i<bones.Length;i++)bones[i].localRotation=bind[i];
            Transform figure=Root.parent;
            pelvis.position=figure.TransformPoint(bindPelvis+Vector3.up*gait.Pelvis);
            Add(figure,pelvis,new Vector3(0,-gait.Twist*.47f,gait.Direction.x*gait.Motion*-4));
            float attackTurn=f.Attack.HasValue?Mathf.Sin(Mathf.Clamp01(f.AttackTime/DuelRules.Moves[(int)f.Attack.Value].Duration)*Mathf.PI):0;
            Add(figure,spine,new Vector3(gait.Lean*.37f,gait.Twist*.53f,0));
            Add(figure,chest,new Vector3(gait.Lean*.59f,gait.Twist*.48f+attackTurn*10+f.GuardBlend*8,-f.Recoil*16));
            Add(figure,head,new Vector3(-gait.Lean*.76f-f.Recoil*10,-gait.Twist*.31f,0));
            Add(figure,plume,new Vector3(Mathf.Sin(gait.Phase*2+.4f)*gait.Motion*5,Mathf.Sin(clock*3)*2,0));
            for(int i=0;i<4;i++)
                Add(figure,cape[i],new Vector3(2.7f+gait.Motion*gait.Run*(i==0?11:3)+Mathf.Sin(clock*5.5f-i*.64f)*(1.2f+gait.Motion*2),
                    gait.Twist*.19f+Mathf.Sin(clock*2.9f-i*.56f)*(i+1)*.58f,0));
            for(int i=0;i<2;i++){
                var leg=legs[i];
                var foot=figure.TransformPoint(gait.Foot(i));
                var footRot=leg.End.rotation;
                Drive(leg,foot,figure.forward+figure.right*(i*2-1)*.11f);
                leg.End.rotation=Quaternion.AngleAxis(gait.FootPitch(i),figure.right)*footRot;
                Vector3 hand=i==0?leftHand:rightHand;
                Vector3 wrist=hand+new Vector3((i*2-1)*-.012f,.011f,-.057f);
                Drive(arms[i],figure.TransformPoint(wrist),figure.right*(i*2-1)*.65f-figure.up*.62f-figure.forward*.33f);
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
