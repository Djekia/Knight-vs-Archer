
using System.Collections.Generic;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class Fighter : MonoBehaviour
    {
        public Side Side {get; private set;}
        public Rigidbody Body {get; private set;}
        public FighterModel Model {get; private set;}
        public float Health, MaxHealth, Energy, MaxEnergy, Shield, MaxShield, Yaw, GuardBlend, Draw, Cooldown, Stagger, Riposte, Recoil, Swap, Release, DodgeLeft, DodgeAge, StepCycle, Death;
        public int Ammo;
        public bool Bow, Guard, Drawing, Sprint, Roll;
        public Technique? Attack;
        public float AttackTime, AttackYaw;
        public bool AttackSpent;
        public string TacticalState="Ready";
        public RoundStats Stats;
        public Vector3 Aim;
        public Vector3 Position=>Body.position;
        public Vector3 Velocity=>DuelRules.Flat(Body.linearVelocity);
        public Vector3 Facing=>DuelRules.Axis(Yaw);
        public Vector3 BowOrigin=>Position+Vector3.up*1.53f+Facing*.47f;
        public bool Dead=>Health<=0;
        public readonly Dictionary<Collider,Region> HitParts=new();
        private Vector3 dodgeVector;
        private float restDelay;
        private Collider shieldCollider;
        private readonly List<Transform> upperHitboxes=new();

        public void Bind(Side role,DuelSettings settings,FighterModel model)
        {
            Side=role;Model=model;
            bool knight=role==Side.Knight;
            Health=MaxHealth=knight?settings.knightHealth:settings.archerHealth;
            Energy=MaxEnergy=knight?settings.knightStamina:settings.archerStamina;
            Shield=MaxShield=knight?settings.shield:0;
            Ammo=knight?0:settings.arrows;
            Bow=!knight;
            Yaw=transform.eulerAngles.y;
            Aim=Facing;
            Body=gameObject.AddComponent<Rigidbody>();
            Body.mass=knight?104:75;
            Body.interpolation=RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            Body.constraints=RigidbodyConstraints.FreezeRotation;
            var capsule=gameObject.AddComponent<CapsuleCollider>();
            capsule.center=new Vector3(0,.92f,0);
            capsule.height=1.83f;
            capsule.radius=.36f;
            var smooth=new PhysicsMaterial("Foot contact"){dynamicFriction=.05f,staticFriction=0,frictionCombine=PhysicsMaterialCombine.Minimum};
            capsule.sharedMaterial=smooth;
            Part("Head",new Vector3(0,1.87f,0),.181f,Region.Head);
            Part("Chest",new Vector3(0,1.43f,0),.335f,Region.Torso);
            Part("Waist",new Vector3(0,1.10f,0),.272f,Region.Torso);
            foreach(int side in new[]{-1,1}){
                Part("Upper arm",new Vector3(side*.34f,1.36f,.01f),.171f,Region.Arm);
                Part("Thigh",new Vector3(side*.154f,.69f,0),.211f,Region.Leg);
                Part("Shin",new Vector3(side*.17f,.32f,.029f),.169f,Region.Leg);
            }
            if(knight) {
                var hull=Model.Shield.gameObject.AddComponent<MeshCollider>();
                hull.sharedMesh=model.ShieldHull;
                hull.convex=true;hull.isTrigger=true;
                HitParts.Add(hull,Region.Shield);shieldCollider=hull;
            }
            UpdateHitboxes();
        }

        private void Part(string label,Vector3 center,float radius,Region region)
        {
            var node=new GameObject(label+" hit region");
            node.transform.SetParent(transform,false);
            node.transform.localPosition=center;
            var collider=node.AddComponent<SphereCollider>();
            collider.isTrigger=true;collider.radius=radius;
            HitParts.Add(collider,region);
            if(region!=Region.Leg) upperHitboxes.Add(node.transform);
        }

        public bool Spend(float cost)
        {
            if(Energy<cost) return false;
            Energy-=cost;restDelay=.62f;return true;
        }
        public void CancelDraw() { Drawing=false; Draw=0; }
        public void Nudge(Vector3 direction,float amount)=>Body.AddForce(DuelRules.Flat(direction).normalized*amount,ForceMode.VelocityChange);

        public void Simulate(Intent intent,float dt,DuelGame match)
        {
            if(Dead) {Death+=dt;return;}
            Cooldown=Mathf.Max(0,Cooldown-dt); Stagger=Mathf.Max(0,Stagger-dt); Riposte=Mathf.Max(0,Riposte-dt);
            Recoil=Mathf.Max(0,Recoil-dt); Swap=Mathf.Max(0,Swap-dt); Release=Mathf.Max(0,Release-dt);
            DodgeLeft=Mathf.Max(0,DodgeLeft-dt);restDelay=Mathf.Max(0,restDelay-dt);
            bool canMove=Stagger==0&&DodgeLeft==0;
            if(canMove&&!Attack.HasValue) Yaw=Mathf.MoveTowardsAngle(Yaw,intent.Yaw,dt*560);
            Body.MoveRotation(Quaternion.Euler(0,Yaw,0));
            if(intent.Aim.sqrMagnitude>.1f) Aim=intent.Aim.normalized;
            if(canMove&&intent.Swap&&Side==Side.Archer&&!Attack.HasValue&&Swap==0) {
                Bow=!Bow;CancelDraw();Swap=.28f;Cooldown=Mathf.Max(Cooldown,.23f);match.Audio.Play("equip");
            }
            Guard=canMove&&!Attack.HasValue&&intent.Guard&&Energy>3&&(Side==Side.Knight?Shield>0:!Bow);
            if(canMove&&!Attack.HasValue&&intent.Dodge&&Spend(intent.Sprint?24:Side==Side.Knight?19:15)){
                Roll=intent.Sprint;
                DodgeLeft=Roll?.43f:.32f;DodgeAge=0;
                dodgeVector=intent.Move.sqrMagnitude>.04f?intent.Move.normalized:-Facing;
                Guard=false;CancelDraw();
                match.Fx(Position+Vector3.up*.07f,false,10);match.Audio.Play("step");
            }
            GuardBlend=Mathf.Lerp(GuardBlend,Guard?1:0,1-Mathf.Exp(-dt*20));
            Sprint=canMove&&DodgeLeft==0&&!Attack.HasValue&&!Guard&&intent.Sprint&&!Drawing&&intent.Move.sqrMagnitude>.05f&&Energy>10;
            if(canMove&&DodgeLeft==0&&!Attack.HasValue&&Swap==0) {
                if(Bow) {
                    if(intent.Draw&&Cooldown==0&&Ammo>0&&Energy>3){Drawing=true;Draw=Mathf.Min(1,Draw+dt/(Energy<20?1.45f:1.06f));}
                    else if(Drawing)
                    {
                        if(intent.Release&&Draw>.104f){
                            match.Loose(this);
                            Ammo--;Stats.Fired++;Cooldown=.43f;Release=.27f;Spend(Mathf.Min(4,Energy));
                        }
                        CancelDraw();
                    }
                } else if(intent.Strike is Technique attempt&&(!Guard||attempt==Technique.Bash)) BeginStrike(attempt,match);
            }
            if(Sprint) Spend(dt*(Side==Side.Knight?14.5f:13));
            if(restDelay==0&&!Guard&&!Drawing)
                Energy=Mathf.Min(MaxEnergy,Energy+dt*(intent.Move.sqrMagnitude>.05f?11:19)*match.Rules.recovery);
            float max=Side==Side.Knight?Sprint?5.56f:3.41f:Sprint?6.55f:4.36f;
            if(Energy<14)max*=.76f;
            if(Attack.HasValue)max*=Attack==Technique.Running?.80f:.28f;
            if(Guard)max*=.54f;
            if(Drawing)max*=.53f;
            if(Swap>0)max*=.7f;
            if(Side==Side.Archer&&Bow)max*=1-.26f*Mathf.Max(0,-Vector3.Dot(Facing,intent.Move));
            Vector3 desired=Stagger>0?Vector3.zero:intent.Move*max;
            if(DodgeLeft>0){DodgeAge+=dt;desired=dodgeVector*(Roll?7.85f:6.45f)*(.68f+DodgeLeft*1.1f);}
            Vector3 v=Body.linearVelocity;
            Vector3 next=Vector3.Lerp(DuelRules.Flat(v),desired,1-Mathf.Exp(-dt*(Stagger>0?4:DodgeLeft>0?21:9.5f)));
            Body.linearVelocity=new Vector3(next.x,v.y,next.z);
            StepCycle+=next.magnitude*dt*3.8f;
            UpdateHitboxes();
        }

        private void BeginStrike(Technique requested,DuelGame match)
        {
            if(requested==Technique.Bash&&(Side!=Side.Knight||Shield<=0))return;
            Technique technique=requested;
            if(technique==Technique.Horizontal) {
                if(Riposte>0)technique=Technique.Counter;
                else if(Sprint)technique=Technique.Running;
            }
            if(technique==Technique.Heavy&&Side==Side.Archer)technique=Technique.Diagonal;
            if(!Spend(DuelRules.Moves[(int)technique].Cost))return;
            Attack=technique;AttackTime=0;AttackYaw=Yaw;AttackSpent=false;Guard=false;Riposte=0;
            if(technique==Technique.Running)Nudge(Facing,2.4f);
            match.Audio.Play("swing");
        }

        public void ShieldPose(out Vector3 center,out float yaw)
        {
            Vector3 right=Quaternion.Euler(0,Yaw,0)*Vector3.right;
            center=Position+right*Mathf.Lerp(-.46f,-.11f,GuardBlend)+Facing*Mathf.Lerp(.08f,.58f,GuardBlend);
            center.y+=Mathf.Lerp(1.03f,1.21f,GuardBlend);
            yaw=Yaw+Mathf.Lerp(-32,0,GuardBlend);
        }

        public void BladePose(float time,out Vector3 hand,out Vector3 tip)
        {
            float yaw=Attack.HasValue?AttackYaw:Yaw;
            Vector3 face=DuelRules.Axis(yaw), right=Vector3.Cross(Vector3.up,face);
            hand=Position+right*.36f+face*.26f+Vector3.up*(Guard?.95f:1.11f);
            tip=hand+face*.64f+right*.26f+Vector3.up*(Guard?.50f:-.34f);
            if(!(Attack is Technique technique))return;
            Strike a=DuelRules.Moves[(int)technique];
            float phase=Mathf.Clamp01((time-a.Wind)/a.Active);
            float blend=Mathf.Min(Mathf.SmoothStep(0,1,time/a.Wind),1-Mathf.SmoothStep(0,1,(time-a.Wind-a.Active)/a.Recovery));
            float range=(a.Poke?Mathf.Lerp(.83f,a.Reach,Mathf.Sin(phase*Mathf.PI*.85f)):a.Reach)*(Side==Side.Archer?.79f:1);
            float height=Mathf.Lerp(a.StartY,a.EndY,phase);
            Vector3 sweep=DuelRules.Axis(yaw+Mathf.Lerp(a.StartAngle,a.EndAngle,phase));
            float handHeight=Mathf.Clamp(Mathf.Lerp(1.10f,height,.59f),.74f,1.80f);
            hand=Vector3.Lerp(hand,Position+sweep*(technique==Technique.Bash?.47f:.64f)+right*(a.Poke?.08f:.16f)+Vector3.up*handHeight,blend);
            tip=Vector3.Lerp(tip,Position+sweep*range+Vector3.up*height,blend);
        }

        private void UpdateHitboxes()
        {
            float dip=Roll&&DodgeLeft>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(DodgeAge/.43f))*.37f:0;
            for(int i=0;i<upperHitboxes.Count;i++){
                var t=upperHitboxes[i];
                var p=t.localPosition;p.y=(i==0?1.87f:i==1?1.43f:i==2?1.10f:1.36f)-dip;
                t.localPosition=p;
            }
            if(shieldCollider){
                ShieldPose(out var center,out float orientation);
                Model.Shield.SetPositionAndRotation(center,Quaternion.Euler(0,orientation,0));
                shieldCollider.enabled=Shield>0&&GuardBlend>.49f&&!Dead;
            }
        }
        public void Block(float power,Vector3 from)
        {
            Shield=Mathf.Max(0,Shield-power);Energy=Mathf.Max(0,Energy-power*.89f);
            Riposte=.68f;restDelay=.69f;Recoil=.23f;
            if(Shield==0||Energy<4){Guard=false;Stagger=.43f;}
            Nudge(Position-from,.45f);
        }
        public int Hurt(float amount,Vector3 from,float force,bool friendly)
        {
            int dealt=Mathf.RoundToInt(Mathf.Min(Health,Mathf.Max(1,amount)));
            Health-=dealt;
            if(Health<=0&&friendly)Health=MaxHealth;
            Recoil=.26f;Stagger=Mathf.Max(Stagger,force>.65f?.36f:.18f);Attack=null;CancelDraw();
            Nudge(Position-from,force*3.8f);
            if(Dead){ Death=.001f; if(shieldCollider)shieldCollider.enabled=false; }
            return dealt;
        }
    }
}
