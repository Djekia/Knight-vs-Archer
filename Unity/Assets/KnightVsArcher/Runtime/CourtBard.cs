using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KnightVsArcher
{
    // The seated rig has parallel rest axes, with local Y along each bone.
    internal sealed class CourtBard
    {
        private readonly struct Joint
        {
            internal readonly Transform Node;
            readonly Quaternion rest;
            internal Joint(Transform node){Node=node;rest=node.localRotation;}
            internal void Turn(float x,float y,float z)=>Node.localRotation=rest*Quaternion.Euler(x,y,z);
        }
        internal readonly Transform Root;
        internal readonly Transform Hand;
        readonly Joint sway,head,plume,tap,arm,wrist,shift,fret;
        readonly Joint[] picking=new Joint[5],notes=new Joint[5];
        readonly Transform eyeA,eyeB;
        readonly Vector3 open;
        readonly float sign;
        static readonly int[] phrases={0,2,1,3,2,1,3,0,1,2,3,1,2,0,3,1};

        internal CourtBard(Transform parent,Vector3 seat,List<Material> owned)
        {
            var prefab=Resources.Load<GameObject>("Characters/CourtBard");
            Root=Object.Instantiate(prefab,parent).transform;
            Root.name="Court bard";
            Root.localPosition=seat;
            var joints=new Dictionary<string,Transform>();
            foreach(var t in Root.GetComponentsInChildren<Transform>())joints[t.name]=t;
            Joint J(string name)=>new Joint(joints[name]);
            sway=J("Sway");head=J("Gaze");plume=J("Plume");tap=J("Tap");
            arm=J("Strum");wrist=J("Pick");shift=J("Shift");fret=J("Fret");
            Hand=wrist.Node;
            eyeA=joints["Blink1"];eyeB=joints["Blink-1"];open=eyeA.localScale;
            for(int i=0;i<5;i++){picking[i]=J("Pluck"+(i+1));notes[i]=J("Note"+(i+1));}
            // Use the actual imported playing hand to resolve FBX front and handedness.
            sign=Sign(sway.Node.InverseTransformPoint(Hand.position).z);
            var facing=Quaternion.LookRotation(sway.Node.forward*sign,sway.Node.up);
            Root.rotation=Quaternion.LookRotation(Vector3.left)*Quaternion.Inverse(facing)*Root.rotation;
            var skin=Root.GetComponentInChildren<SkinnedMeshRenderer>();
            var slots=skin.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                string key=slots[i].name;
                uint tint=key switch {
                    "PurpleCloth"=>0x982350,"PurpleDark"=>0x541433,"BlueSleeve"=>0x244873,
                    "LeatherVest"=>0x673722,"WhiteShirt"=>0xe6d5b1,"GoldTrim"=>0xe9b34e,
                    "Skin"=>0xdf9972,"Hair"=>0x49241a,"DarkHose"=>0x30374b,"DarkBoots"=>0x342321,
                    "Feather"=>0xeadaba,"FeatherTip"=>0x8d4434,"LuteTop"=>0xd49650,"LuteBack"=>0x784127,
                    "LuteDark"=>0x3a1d13,"Strings"=>0xf5d99c,"CrateWood"=>0x855232,"Lip"=>0xad594b,
                    "Iris"=>0x30837a,"Ink"=>0x180d12,"Lock"=>0x713d26,_=>0x846446
                };
                slots[i]=DuelMeshes.Material(key,DuelMeshes.Hex(tint),key=="GoldTrim"?.52f:0,.22f);
                owned.Add(slots[i]);
            }
            skin.sharedMaterials=slots;
            // Triggers follow the seat rather than the oversized import scale of the skeleton.
            var target=DuelMeshes.Group("Bard hit areas",parent,seat);
            var torso=target.gameObject.AddComponent<CapsuleCollider>();
            torso.isTrigger=true;torso.radius=.255f;torso.height=.91f;
            torso.center=new Vector3(-.09f,.93f,0);
            Body=torso;
            var knees=target.gameObject.AddComponent<BoxCollider>();
            knees.isTrigger=true;knees.size=new Vector3(.38f,.55f,.63f);
            knees.center=new Vector3(-.33f,.39f,.05f);legs=knees;
            Reset();
        }
        internal const int MaxHealth=50;
        internal int Health {get;private set;}
        internal bool Dead=>Health==0;
        internal Collider Body {get;private set;}
        private Collider legs;
        private float lastHit,fallAt,lastNote;
        internal bool Contains(Collider c)=>!Dead&&(c==Body||c==legs);
        internal bool FallenAt(float time)=>time>=fallAt;
        internal void Reset()
        {
            Health=MaxHealth;lastHit=-10;fallAt=float.PositiveInfinity;
            Body.enabled=legs.enabled=true;
            Pose(0);
        }
        internal int Hurt(int amount,float time,float song)
        {
            if(Dead)return 0;
            int loss=Clamp(amount,1,Health);
            Health-=loss;
            lastHit=time;
            if(Dead){
                fallAt=time;lastNote=song;
                Body.enabled=legs.enabled=false;
            }
            return loss;
        }

        internal void Perform(float song,float time)
        {
            float t=time-fallAt;
            bool fallen=t>=0;
            Pose(fallen?lastNote:song);
            float age=time-lastHit;
            if(age<0||age>1.2f&&!fallen)return;
            float recoil=Sin(PI*Clamp01(age/.27f));
            if(!fallen){
                sway.Turn(-sign*11*recoil,5*recoil,5*recoil);
                head.Turn(-sign*8*recoil,-12,4);
                return;
            }
            var startHead=head.Node.localRotation;
            var startSway=sway.Node.localRotation;
            var startArm=arm.Node.localRotation;
            var startShift=shift.Node.localRotation;
            // The player remains on the crate. His grip slackens before he folds over the lute.
            float release=SmoothStep(0,1,t/.36f);
            float sink=SmoothStep(0,1,(t-.14f)/.64f);
            float settle=SmoothStep(0,1,(t-.77f)/.27f);
            float drop=SmoothStep(0,1,(t-.24f)/.57f);
            sway.Turn(sign*(36*sink-5*settle-11*recoil),-12*sink,sign*21*sink);
            head.Turn(sign*(34*drop-8*settle-9*recoil),-12-13*sink,sign*10*drop);
            plume.Turn(sign*12*(drop-settle),0,8*sink);
            eyeA.localScale=eyeB.localScale=new Vector3(open.x,open.y*Lerp(1,.035f,release),open.z);
            arm.Turn(0,0,sign*46*release);
            wrist.Turn(sign*26*drop,0,sign*18*drop);
            shift.Turn(-sign*26*release,0,-sign*38*release);
            fret.Turn(sign*37*sink,0,0);
            tap.Turn(-sign*5*release,0,0);
            float ease=SmoothStep(0,1,t/.15f);
            head.Node.localRotation=Quaternion.Slerp(startHead,head.Node.localRotation,ease);
            sway.Node.localRotation=Quaternion.Slerp(startSway,sway.Node.localRotation,ease);
            arm.Node.localRotation=Quaternion.Slerp(startArm,arm.Node.localRotation,ease);
            shift.Node.localRotation=Quaternion.Slerp(startShift,shift.Node.localRotation,ease);
            for(int i=0;i<5;i++){
                picking[i].Turn(0,sign*(6+i)*release,0);
                notes[i].Turn(sign*12*release,0,0);
            }
        }

        internal void Pose(float seconds)
        {
            // Medieval Story has a 600 ms beat. Cross the strings on each eighth note.
            float beat=seconds/.6f,phase=beat*PI*2;
            float accent=.78f+.22f*Cos(phase*.25f);
            // An accented downstroke, a lighter return and a faster flourish every fourth bar.
            float flourish=Pow(Max(0,Cos(phase/16+.39f)),36);
            float stroke=(Sin(phase)+.15f*Sin(2*phase)+.21f*flourish*Sin(3*phase))*accent;
            float breath=Sin(phase*.125f);
            float glance=SmoothStep(0,1,(Cos(phase/16)-.58f)*2.4f);
            sway.Turn(sign*(2*breath+1.2f*Sin(phase-.7f)),3*Sin(phase*.25f),2*Sin(phase*.125f+.8f));
            head.Turn(sign*(4+3*Sin(phase-.42f)-14*glance),-11+17*glance+5*breath,4*Cos(phase*.25f));
            plume.Turn(4*Sin(phase-1.3f),2*breath,3*Cos(phase-.8f));
            float blink=Min(Abs(Repeat(seconds+.08f,4.73f)-2.1f),Abs(Repeat(seconds,7.63f)-5.26f));
            Vector3 scale=open;scale.y*=Lerp(.05f,1,SmoothStep(0,1,blink/.105f));
            eyeA.localScale=eyeB.localScale=scale;
            tap.Turn(sign*6*Pow(.5f-.5f*Cos(phase),2),0,0);
            arm.Turn(-sign*3*stroke,1.6f*Cos(phase),-sign*8*stroke);
            wrist.Turn(sign*5*Cos(phase-.4f),4*Sin(phase-.6f),-sign*9*Sin(phase-.32f));
            float chordTime=beat*.5f;
            int k=FloorToInt(chordTime);
            float change=SmoothStep(0,1,InverseLerp(.78f,1,chordTime-k));
            float position=Lerp(phrases[k%16],phrases[(k+1)%16],change)-1.5f;
            shift.Turn(-sign*3*position,0,sign*4*position);
            fret.Turn(sign*2*position,3*Sin(phase*.5f),-sign*3*position);
            for(int i=0;i<5;i++){
                float curl=Sin(phase*2-i*.62f);
                picking[i].Turn(0,sign*(i==4?-9:14)*curl,3*Cos(phase-i));
                float lift=Max(0,Sin(phase*.5f+i*1.8f+position));
                notes[i].Turn(sign*(i==4?3:17)*lift,0,3*Sin(phase+i));
            }
        }
    }
}
