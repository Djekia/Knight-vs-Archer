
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
        // Shield bearers swing the shield outward while a cut starts on the sword's far side.
        public float ShieldOpen {get;internal set;}
        public int Ammo;
        public bool Bow, Guard, Drawing, Sprint, Roll;
        public bool Grounded=true, Aiming, Nocking;
        public float AirVelocity, Land, AimBlend, Nock, LastDraw, TravelYaw;
        public Vector3 Motion;
        public Technique? Attack;
        public float AttackTime, AttackYaw;
        public bool AttackSpent,Feinting;
        // Increments on every real swing (not feints) so the defender AI can react once per wind-up.
        public int Swings {get;private set;}
        public bool Braced {get;private set;}
        public Line GuardLine;
        // Blend poses in simulation time, so a direction change during a held
        // block follows the same path at all frame rates and in replay.
        internal Vector4 GuardPose;
        // Smoothed weights of the currently selected cut line, and how far the
        // resting weapon is canted toward it.
        internal Vector4 ReadyPose;
        public float Stance {get;internal set;}
        internal float ParryPulse;
        internal static Vector4 GuardWeights(Line line)=>line switch {
            Line.Left=>new Vector4(1,0,0,0),Line.Up=>new Vector4(0,1,0,0),
            Line.Right=>new Vector4(0,0,1,0),_=>new Vector4(0,0,0,1)
        };
        internal Vector3 LastNear,LastFar,LastTarget;
        private float startYaw;
        public bool Exhausted {get;private set;}
        public float LowEnergyUntil {get;private set;}
        public string TacticalState="Ready";
        public RoundStats Stats;
        public Vector3 Aim;
        public Vector3 Position=>Body.position;
        public Vector3 Velocity=>DuelRules.Flat(Body.linearVelocity);
        public Vector3 Facing=>DuelRules.Axis(Yaw);
        public Vector3 BowOrigin=>BowGrip+(Side==Side.Crossbowman?.47f:.19f)*Aim+Vector3.up*.045f;
        public Vector3 BowGrip{
            get{
                // The crossbow is shouldered and held on the trigger, not out to the bow-hand side.
                bool crossbow=Side==Side.Crossbowman;
                return Position+Vector3.up*Mathf.Lerp(crossbow?1.26f:1.24f,crossbow?1.40f:1.49f,AimBlend)
                    +Facing*Mathf.Lerp(crossbow?.27f:.29f,crossbow?.33f:.54f,AimBlend)
                    -Vector3.Cross(Vector3.up,Facing)*Mathf.Lerp(crossbow?.06f:.286f,crossbow?.07f:.198f,AimBlend);
            }
        }
        public bool Dead=>Health<=0;
        public readonly Dictionary<Collider,Region> HitParts=new();
        private Vector3 dodgeVector;
        private float restDelay, jumpBuffer, ledgeGrace;
        private bool suppressDraw,quickRelease;
        private Technique? bufferedStrike;
        private float bufferRemaining, guardAge;
        public bool TimedGuard=>Guard&&guardAge<=.18f;
        public void Deflect(Fighter attacker)
        {
            Riposte=.80f;
            attacker.Stagger=Mathf.Max(attacker.Stagger,.38f);
            attacker.Recoil=.24f;
            attacker.Nudge(attacker.Position-Position,.87f);
            guardAge=1;
        }
        private readonly RaycastHit[] groundProbe=new RaycastHit[8];
        private Collider shieldCollider;
        private readonly List<Transform> upperHitboxes=new(),legs=new();

        public void Bind(Side role,DuelSettings settings,FighterModel model)
        {
            Side=role;Model=model;
            Health=MaxHealth=role switch {
                Side.Elmin=>settings.elminHealth,Side.Lion=>settings.lionHealth,Side.Knight=>settings.knightHealth,Side.Mercenary=>settings.mercenaryHealth,Side.Axeman=>settings.axemanHealth,
                Side.Huscarl=>settings.huscarlHealth,Side.Swordsman=>settings.swordsmanHealth,Side.Crossbowman=>settings.crossbowmanHealth,_=>settings.archerHealth};
            Energy=MaxEnergy=role switch {
                Side.Elmin=>settings.elminStamina,Side.Lion=>settings.lionStamina,Side.Knight=>settings.knightStamina,Side.Mercenary=>settings.mercenaryStamina,Side.Axeman=>settings.axemanStamina,
                Side.Huscarl=>settings.huscarlStamina,Side.Swordsman=>settings.swordsmanStamina,Side.Crossbowman=>settings.crossbowmanStamina,_=>settings.archerStamina};
            Shield=MaxShield=role==Side.Lion?settings.shield*.9f:role==Side.Knight?settings.shield:role==Side.Axeman?settings.shield*.8f:0;
            Ammo=role switch {Side.Archer=>settings.arrows,Side.Crossbowman=>settings.bolts,_=>0};
            Bow=DuelRules.Ranged(role);
            Yaw=transform.eulerAngles.y;
            Aim=Facing;
            ReadyPose=GuardWeights(Line.Left);
            Body=gameObject.AddComponent<Rigidbody>();
            Body.mass=role switch {Side.Elmin=>133,Side.Knight=>104,Side.Axeman=>97,Side.Lion=>96,Side.Mercenary=>91,Side.Huscarl=>86,Side.Crossbowman=>80,Side.Swordsman=>78,_=>75};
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
            if(DuelRules.Shielded(role)) {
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
            if(region!=Region.Leg)upperHitboxes.Add(node.transform);else legs.Add(node.transform);
        }

        public int Momentum {get;private set;}
        private float chainTime;
        private int lastHand;
        internal bool ConnectPunch(Technique move)
        {
            if(move==Technique.Bash)return false;
            int hand=Boxing.Lead(move);
            bool finish=Momentum==2 && move is Technique.Heavy or Technique.Rising;
            if(finish){
                Energy=Mathf.Min(MaxEnergy,Energy+10);
                Momentum=0;chainTime=0;
            }else{
                Momentum=hand==lastHand?1:Mathf.Min(2,Momentum+1);
                lastHand=hand;chainTime=1.85f;
            }
            return finish;
        }
        public bool Spend(float cost)
        {
            if(Energy<cost){LowEnergyUntil=Time.unscaledTime+.55f;return false;}
            Energy-=cost;restDelay=.62f;return true;
        }
        public void CancelDraw() { Drawing=Nocking=quickRelease=false; Draw=Nock=0; }
        public void Nudge(Vector3 direction,float amount)=>Body.AddForce(DuelRules.Flat(direction).normalized*amount,ForceMode.VelocityChange);

        internal void AnimateGuard(float dt)
        {
            if(Side is Side.Huscarl or Side.Swordsman or Side.Elmin){
                Vector4 goal=GuardWeights(GuardLine);
                GuardPose=GuardBlend<.02f?goal:Vector4.Lerp(GuardPose,goal,1-Mathf.Exp(-dt*15));
                ParryPulse=Mathf.Max(0,ParryPulse-dt*4.8f);
                GuardBlend=Mathf.MoveTowards(GuardBlend,Guard?1:0,dt*(Guard?6.8f:5.4f));
            }else GuardBlend=Mathf.Lerp(GuardBlend,Guard?1:0,1-Mathf.Exp(-dt*20));
        }

        public void Simulate(Intent intent,float dt,DuelGame match)
        {
            if(Dead) {Death+=dt;return;}
            if(chainTime>0&&(chainTime-=dt)<=0)Momentum=0;
            Cooldown=Mathf.Max(0,Cooldown-dt); Stagger=Mathf.Max(0,Stagger-dt); Riposte=Mathf.Max(0,Riposte-dt);
            Recoil=Mathf.Max(0,Recoil-dt); Swap=Mathf.Max(0,Swap-dt); Release=Mathf.Max(0,Release-dt);
            DodgeLeft=Mathf.Max(0,DodgeLeft-dt);restDelay=Mathf.Max(0,restDelay-dt);
            Vector3 v=Body.linearVelocity;
            bool contact=v.y<.33f&&CheckGround();
            if(contact&&!Grounded&&AirVelocity < -1.15f){
                Land=Mathf.Clamp01(-AirVelocity/5.2f);
                match.Audio.SurfaceImpact("land",Position);
                match.Fx(Position+Vector3.up*.03f,false,Mathf.RoundToInt(6*Land));
            }
            Grounded=contact;
            AirVelocity=v.y;
            Land=Mathf.MoveTowards(Land,0,dt*4.4f);
            ledgeGrace=contact?.085f:Mathf.Max(0,ledgeGrace-dt);
            jumpBuffer=intent.Jump?.13f:Mathf.Max(0,jumpBuffer-dt);
            bool canMove=Stagger==0&&DodgeLeft==0;
            GuardLine=intent.GuardLine;
            if(Energy<9)Exhausted=true;
            else if(Energy>=26)Exhausted=false;
            if(canMove){
                if(Attack is Technique active){
                    Strike attack=DuelRules.Move(Side,active);
                    // Track the opponent during preparation, then commit to the swing.
                    if(AttackTime<attack.Wind+attack.Active){
                        bool clinch=intent.Orbit&&match.Range<1.10f;
                        float limit=clinch?115:active==Technique.Running?104:73;
                        float goal=startYaw+Mathf.Clamp(Mathf.DeltaAngle(startYaw,intent.Yaw),-limit,limit);
                        float speed=AttackTime<attack.Wind?(clinch?435:325):(clinch?175:105);
                        Yaw=AttackYaw=Mathf.MoveTowardsAngle(AttackYaw,goal,dt*speed);
                    }else Yaw=Mathf.MoveTowardsAngle(Yaw,intent.Yaw,dt*415);
                }else Yaw=Mathf.MoveTowardsAngle(Yaw,intent.Yaw,dt*560);
            }
            Body.MoveRotation(Quaternion.Euler(0,Yaw,0));
            if(intent.Aim.sqrMagnitude>.1f) Aim=intent.Aim.normalized;
            if(suppressDraw&&!intent.Draw)suppressDraw=false;
            if(intent.CancelDraw){
                CancelDraw();suppressDraw=true;Nocking=false;Nock=0;
                if(!Bow&&Attack is Technique move&&!Feinting&&move!=Technique.Counter&&move!=Technique.Running){
                    var wind=DuelRules.Move(Side,move);
                    if(AttackTime<wind.Wind*.78f){
                        Feinting=AttackSpent=true;bufferedStrike=null;
                        Energy=Mathf.Min(MaxEnergy,Energy+wind.Cost*.42f);
                        match.Audio.SurfaceImpact("cloth",Position+Vector3.up);
                        if(match.Controlled==this)match.ShowToast("Feint",.45f);
                    }
                }
            }
            if(canMove&&intent.Swap&&DuelRules.Ranged(Side)&&!Attack.HasValue&&Swap==0) {
                Bow=!Bow;CancelDraw();Nocking=false;Nock=0;Swap=.34f;Cooldown=Mathf.Max(Cooldown,.29f);match.Audio.Play("equip");
            }
            // One press near the end of recovery queues one follow-up, never a chain.
            bufferRemaining-=dt;
            if(bufferRemaining<=0||Stagger>0||intent.Dodge||intent.Swap||Bow)bufferedStrike=null;
            if(!Bow&&Attack is Technique current&&intent.Strike.HasValue&&
                DuelRules.Move(Side,current).Duration-AttackTime<=.16f&&Stagger==0){
                bufferedStrike=intent.Strike;bufferRemaining=.19f;
            }
            guardAge=intent.Guard?guardAge+dt:0;
            Guard=canMove&&!Attack.HasValue&&intent.Guard&&Energy>3&&(DuelRules.Shielded(Side)?Shield>0:!Bow);
            if(canMove&&!Attack.HasValue&&Grounded&&intent.Dodge&&Spend(intent.Sprint?24:Side switch {Side.Elmin=>18,Side.Lion=>17,Side.Knight=>19,Side.Axeman=>18,Side.Mercenary=>17,Side.Swordsman=>14,_=>15})){
                Roll=intent.Sprint;
                DodgeLeft=Roll?.43f:.32f;DodgeAge=0;
                dodgeVector=intent.Move.sqrMagnitude>.04f?intent.Move.normalized:-Facing;
                Guard=false;CancelDraw();Nock=0;Nocking=false;
                match.Fx(Position+Vector3.up*.07f,false,10);match.Audio.Play("step");
            }
            AnimateGuard(dt);
            bool opens=Attack is Technique opening&&DuelRules.Direction(opening)==Line.Left;
            ShieldOpen=Mathf.MoveTowards(ShieldOpen,opens?1:0,dt*(opens?9f:6f));
            ReadyPose=Vector4.Lerp(ReadyPose,GuardWeights(GuardLine),1-Mathf.Exp(-dt*16));
            bool ready=canMove&&!Attack.HasValue&&DodgeLeft==0&&Swap==0&&!Bow;
            Stance=Mathf.MoveTowards(Stance,ready?1:0,dt*(ready?4.8f:10f));
            Sprint=!intent.Walk&&canMove&&Grounded&&DodgeLeft==0&&!Attack.HasValue&&!Guard&&intent.Sprint&&!Drawing&&!intent.AimHeld&&intent.Move.sqrMagnitude>.05f&&Energy>10&&!Exhausted;
            if(jumpBuffer>0&&ledgeGrace>0&&canMove&&DodgeLeft==0&&!Attack.HasValue&&Spend(Side switch {Side.Knight=>12,Side.Axeman or Side.Lion=>11,Side.Mercenary=>10,_=>8})){
                v.y=Side switch {Side.Elmin=>4.12f,Side.Knight=>4.05f,Side.Axeman or Side.Lion=>4.20f,Side.Mercenary=>4.41f,Side.Swordsman=>4.70f,_=>4.72f};
                match.Audio.SurfaceImpact("cloth",Position);
                Grounded=false;AirVelocity=v.y;ledgeGrace=0;jumpBuffer=0;Land=0;
                if(DuelRules.Shielded(Side)){Guard=false;GuardBlend=Mathf.Min(.6f,GuardBlend);}
            }
            Aiming=Bow&&canMove&&intent.AimHeld;
            AimBlend=Mathf.Lerp(AimBlend,Bow&&(Aiming||Drawing||Release>.035f)?1:0,1-Mathf.Exp(-dt*(Release>0?6:13)));
            if(canMove&&DodgeLeft==0&&!Attack.HasValue&&Swap==0) {
                if(Bow) {
                    bool crossbow=Side==Side.Crossbowman;
                    // An early release finishes nocking for one low-power shot.
                    if(match.Controlled==this&&intent.Release&&!suppressDraw&&(Drawing||intent.Draw))
                        quickRelease=true;
                    bool holding=(intent.Draw||quickRelease)&&!suppressDraw&&Cooldown==0&&Ammo>0&&Energy>3;
                    if(holding){
                        Drawing=true;Nock=Mathf.Min(1,Nock+dt*(crossbow?4.2f:5.6f));Nocking=Nock<.999f;
                        if(!Nocking&&Draw>=1&&Energy>4)Spend(Mathf.Min(Energy-4,dt*(crossbow?3:5)));
                        if(!Nocking)Draw=Mathf.Min(1,Draw+dt/(crossbow?1.0f:Energy<20?1.36f:.85f));
                    }
                    bool loose=(quickRelease||intent.Release)&&Draw>.104f;
                    if(!holding||loose){
                        if(loose&&Drawing&&Ammo>0&&Cooldown==0){
                            LastDraw=Draw;
                            match.Loose(this);
                            Ammo--;Stats.Fired++;Cooldown=crossbow?.80f:.43f;Release=crossbow?.32f:.27f;Spend(Mathf.Min(crossbow?6:8,Energy));
                        }
                        CancelDraw();
                    }
                } else if((intent.Strike??bufferedStrike) is Technique attempt){
                    bufferedStrike=null;
                    if(!Guard||attempt==Technique.Bash||(Riposte>0&&attempt==Technique.Horizontal))BeginStrike(attempt);
                }
            }
            if(Sprint&&!Attack.HasValue) Spend(dt*(Side switch {Side.Knight=>13f,Side.Axeman or Side.Lion=>13.5f,Side.Swordsman=>12f,Side.Huscarl=>12.5f,Side.Crossbowman=>13f,_=>13.5f}));
            if(restDelay==0&&!Drawing&&!Attack.HasValue&&Stagger==0&&Grounded&&DodgeLeft==0)
                Energy=Mathf.Min(MaxEnergy,Energy+dt*(Guard?3:intent.Move.sqrMagnitude>.05f?14:22)*match.Rules.recovery);
            // Top speeds (sprint / run). The archer is quickest; the shielded heavyweights are slowest.
            float max=Side switch {
                Side.Elmin=>Sprint?6.20f:3.90f,Side.Lion=>Sprint?5.90f:3.74f,Side.Knight=>Sprint?5.74f:3.52f,Side.Axeman=>Sprint?5.90f:3.62f,Side.Mercenary=>Sprint?6.00f:3.82f,
                Side.Huscarl=>Sprint?6.10f:3.95f,Side.Swordsman=>Sprint?6.40f:4.20f,Side.Crossbowman=>Sprint?6.30f:4.12f,_=>Sprint?6.55f:4.36f};
            if(intent.Walk)max=Mathf.Min(max,1.54f);
            if(Exhausted)max*=.82f;
            if(Attack.HasValue)max*=Attack==Technique.Running?.80f:.28f;
            if(Guard)max*=.54f;
            if(Drawing)max*=.64f;
            else if(Aiming)max*=.77f;
            if(Swap>0)max*=.7f;
            if(DuelRules.Ranged(Side))max*=1-(Bow?.26f:.15f)*Mathf.Max(0,-Vector3.Dot(Facing,intent.Move));
            Vector3 desired=Stagger>0?Vector3.zero:intent.Move*max;
            if(DodgeLeft>0){DodgeAge+=dt;desired=dodgeVector*(Roll?7.85f:6.45f)*(.68f+DodgeLeft*1.1f);}
            if(!Grounded&&Stagger==0)desired=Vector3.Lerp(DuelRules.Flat(v),desired,intent.Move.sqrMagnitude>.01f?.50f:.055f);
            Vector3 next=Vector3.Lerp(DuelRules.Flat(v),desired,1-Mathf.Exp(-dt*(Stagger>0?4:DodgeLeft>0?21:Grounded?10.8f:6.7f)));
            // Turn existing momentum with a locked strafe. Preserve knockback and
            // forward/back input, and never pull the fighter toward a retreating rival.
            if(intent.Orbit&&Grounded&&canMove&&DodgeLeft==0&&intent.Move.sqrMagnitude>.1f){
                Vector3 radial=DuelRules.Axis(intent.Yaw);
                if(Mathf.Abs(Vector3.Dot(intent.Move,radial))<.05f){
                    float outward=Vector3.Dot(next,radial);
                    float radius=match.Range;
                    if(radius>.5f){
                        float centripetal=.5f*next.sqrMagnitude*dt/radius;
                        next+=radial*Mathf.Clamp(centripetal-outward,-dt*26,dt*26);
                    }
                }
            }
            Body.linearVelocity=new Vector3(next.x,v.y,next.z);
            Motion=next;
            if(next.sqrMagnitude>.06f)TravelYaw=DuelRules.Yaw(next);
            if(Grounded&&DodgeLeft<=0){
                Vector3 actual=DuelRules.Flat(v);
                float side=Vector3.Dot(actual.normalized,Vector3.Cross(Vector3.up,Facing));
                StepCycle+=actual.magnitude*dt*Mathf.PI*2/DuelGait.CycleLength(actual.magnitude,side);
            }
            UpdateHitboxes();
        }

        private bool CheckGround()
        {
            int count=Physics.SphereCastNonAlloc(Position+Vector3.up*.28f,.193f,Vector3.down,groundProbe,.139f,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(!groundProbe[i].rigidbody&&groundProbe[i].normal.y>.53f)return true;
            return false;
        }

        private void BeginStrike(Technique requested)
        {
            if(requested==Technique.Bash&&(!DuelRules.CanBash(Side)||DuelRules.Shielded(Side)&&Shield<=0))return;
            Technique technique=requested;
            if(technique==Technique.Horizontal) {
                if(Riposte>0)technique=Technique.Counter;
                else if(Sprint&&Vector3.Dot(Motion,Facing)>2.1f)technique=Technique.Running;
            }
            if(technique==Technique.Heavy&&DuelRules.Ranged(Side))technique=Technique.Diagonal;
            if(!Spend(DuelRules.Move(Side,technique).Cost))return;
            if(technique!=Technique.Running)Sprint=false;
            Braced=false;Feinting=false;Attack=technique;AttackTime=0;startYaw=AttackYaw=Yaw;AttackSpent=false;Guard=false;Riposte=0;Swings++;
            if(technique==Technique.Running)Nudge(Facing,2.4f);
        }

        public void ShieldPose(out Vector3 center,out float yaw)
        {
            Vector3 right=Quaternion.Euler(0,Yaw,0)*Vector3.right;
            bool viking=Side==Side.Axeman;
            if(viking){
                // A round shield is carried in front of the left shoulder with a bent
                // elbow, then squared up across the body to guard.
                center=Position+right*Mathf.Lerp(-.38f,-.11f,GuardBlend)+Facing*Mathf.Lerp(.25f,.58f,GuardBlend);
                center.y+=Mathf.Lerp(1.11f,1.22f,GuardBlend);
            } else {
                center=Position+right*Mathf.Lerp(-.46f,-.11f,GuardBlend)+Facing*Mathf.Lerp(.08f,.58f,GuardBlend);
                center.y+=Mathf.Lerp(1.03f,1.21f,GuardBlend);
            }
            center+=GuardBlend*(GuardLine switch {
                Line.Up=>Vector3.up*.21f,Line.Down=>Vector3.down*.21f,
                Line.Right=>right*.18f,_=>-right*.045f
            });
            yaw=Yaw+(viking?Mathf.Lerp(-20f,0,GuardBlend):Mathf.Lerp(-32f,0,GuardBlend));
            if(ShieldOpen>.001f){
                // Swing the shield out and back so the sword arm can cross the body cleanly.
                float k=ShieldOpen*(1-GuardBlend);
                center+=right*(-.16f*k)-Facing*(.06f*k)+Vector3.up*(.04f*k);
                yaw-=30f*k;
            }
        }

        // Active sweep pose for one sweep angle. Shield bearers keep the sword hand in
        // front of the shield when the cut passes their left side instead of threading
        // the arm through the boards.
        private void SweepPose(Technique technique,Strike a,float angle,float range,float height,out Vector3 hand,out Vector3 tip)
        {
            Vector3 right=Vector3.Cross(Vector3.up,DuelRules.Axis(AttackYaw));
            Vector3 sweep=DuelRules.Axis(AttackYaw+angle);
            float shield=DuelRules.Shielded(Side)&&technique!=Technique.Bash?Mathf.Clamp01(-Vector3.Dot(sweep,right))*.30f:0;
            hand=Position+sweep*(technique==Technique.Bash?.47f:.64f)+right*(a.Poke?.08f:.10f)
                +Vector3.up*Mathf.Clamp(Mathf.Lerp(1.10f,height,.59f),.74f,1.80f)
                +DuelRules.Axis(AttackYaw)*shield;
            tip=Position+sweep*range+Vector3.up*height;
        }
        // Wind-up telegraph: hold the weapon toward the guard line the cut will use
        // (right, left, up or down), then settle into the unchanged start of the active
        // sweep so reach, timing and hit direction stay exact.
        internal void CuePose(Technique technique,float time,out Vector3 hand,out Vector3 tip,float settleFrom=.52f)
        {
            Strike a=DuelRules.Move(Side,technique);
            Line line=DuelRules.Direction(technique);
            float ranged=DuelRules.Ranged(Side)?.79f:1;
            HoldPose(DuelRules.SwordWindup(line,DuelRules.Shielded(Side),Side==Side.Knight),a.Reach,out var holdHand,out var holdTip);
            SweepPose(technique,a,a.StartAngle,(a.Poke?.83f:a.Reach)*ranged,a.StartY,out var startHand,out var startTip);
            float settle=Mathf.SmoothStep(0,1,(time-a.Wind*settleFrom)/(a.Wind*(1-settleFrom)));
            hand=Vector3.Lerp(holdHand,startHand,settle);
            tip=Vector3.Lerp(holdTip,startTip,settle);
        }
        // Resting stance for a selected cut line: the weapon stays aimed toward the
        // direction the next attack will use, so the choice reads before the wind-up.
        internal void StanceTarget(Line line,out Vector3 hand,out Vector3 tip)
        {
            Strike a=DuelRules.Move(Side,DuelRules.Cut(line));
            HoldPose(DuelRules.SwordStance(line,DuelRules.Shielded(Side),Side==Side.Knight),a.Reach,out hand,out tip);
        }
        private void HoldPose(DuelRules.Hold hold,float reach,out Vector3 hand,out Vector3 tip)
        {
            Vector3 face=DuelRules.Axis(Yaw),right=Vector3.Cross(Vector3.up,face);
            hand=Position+right*hold.Grip.x+Vector3.up*hold.Grip.y+face*hold.Grip.z;
            float yaw=hold.Yaw*Mathf.Deg2Rad,lift=hold.Lift*Mathf.Deg2Rad;
            Vector3 direction=right*(Mathf.Sin(yaw)*Mathf.Cos(lift))+Vector3.up*Mathf.Sin(lift)+face*(Mathf.Cos(yaw)*Mathf.Cos(lift));
            tip=hand+direction*(reach*hold.Length);
        }
        internal void StanceBlend(out Vector3 hand,out Vector3 tip)
        {
            hand=tip=Vector3.zero;
            Vector4 w=ReadyPose;
            for(int i=0;i<4;i++){
                float k=i==0?w.x:i==1?w.y:i==2?w.z:w.w;
                if(k<.001f)continue;
                StanceTarget((Line)i,out var h,out var t);
                hand+=h*k;tip+=t*k;
            }
        }
        public void BladePose(float time,out Vector3 hand,out Vector3 tip)
        {
            if(Side==Side.Mercenary){
                PollaxePose.Sample(this,time).Edge(Attack,out hand,out tip);
                return;
            }
            if(Side==Side.Elmin){
                var move=Attack??Technique.Horizontal;
                var q=Quaternion.Euler(0,Attack.HasValue?AttackYaw:Yaw,0);
                tip=Position+q*Boxing.Hand(this,Boxing.Lead(move),time,0);
                hand=tip-q*Vector3.forward*.14f;
                return;
            }
            float yaw=Attack.HasValue?AttackYaw:Yaw;
            Vector3 face=DuelRules.Axis(yaw), right=Vector3.Cross(Vector3.up,face);
            hand=Position+right*.36f+face*.26f+Vector3.up*(Guard?.95f:1.11f);
            tip=hand+face*.64f+right*.26f+Vector3.up*(Guard?.50f:-.34f);
            if(!DuelRules.Shielded(Side)&&GuardBlend>.01f&&!(Attack is Technique)){
                hand+=Vector3.up*.22f*GuardBlend;
                Vector3 guard=GuardLine switch {Line.Up=>Vector3.up*.63f-right*.32f,Line.Down=>-Vector3.up*.51f-right*.49f,
                    Line.Right=>right*.34f+Vector3.up*.59f,_=>-right*.62f+Vector3.up*.28f};
                tip=Vector3.Lerp(tip,hand+guard+face*.28f,GuardBlend);
            }
            // Resting stance is part of the idle base, so a swing starts from the held pose.
            if(Stance>.001f){
                StanceBlend(out var rest,out var restTip);
                float k=Stance*(1-GuardBlend);
                hand=Vector3.Lerp(hand,rest,k);
                tip=Vector3.Lerp(tip,restTip,k);
            }
            if(!(Attack is Technique technique))return;
            Strike a=DuelRules.Move(Side,technique);
            if(time<a.Wind){
                CuePose(technique,time,out var hold,out var point);
                float rise=Mathf.SmoothStep(0,1,time/(a.Wind*.42f));
                hand=Vector3.Lerp(hand,hold,rise);
                tip=Vector3.Lerp(tip,point,rise);
                return;
            }
            float phase=Mathf.Clamp01((time-a.Wind)/a.Active);
            float blend=Mathf.Min(Mathf.SmoothStep(0,1,time/a.Wind),1-Mathf.SmoothStep(0,1,(time-a.Wind-a.Active)/a.Recovery));
            float range=(a.Poke?Mathf.Lerp(.83f,a.Reach,Mathf.Sin(phase*Mathf.PI*.85f)):a.Reach)*(DuelRules.Ranged(Side)?.79f:1);
            float height=Mathf.Lerp(a.StartY,a.EndY,phase);
            float arc=a.Poke?phase:Mathf.SmoothStep(0,1,phase);
            float angle=Mathf.Lerp(a.StartAngle,a.EndAngle,arc);
            SweepPose(technique,a,angle,range,height,out var sweepHand,out var sweepTip);
            hand=Vector3.Lerp(hand,sweepHand,blend);
            tip=Vector3.Lerp(tip,sweepTip,blend);
        }

        private void UpdateHitboxes()
        {
            float dip=Roll&&DodgeLeft>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(DodgeAge/.43f))*.37f:0;
            DuelGait gait=DuelGait.Sample(this,transform);
            for(int leg=0;leg<2;leg++){
                float side=leg*2-1;
                Vector3 hip=new(side*.144f+gait.Sway,.97f+gait.Pelvis,0);
                DuelGait.Solve(hip,gait.Foot(leg),new Vector3(side*.11f,0,1),.44f,.44f,out var knee,out var ankle);
                legs[leg*2].localPosition=Vector3.Lerp(hip,knee,.58f);
                legs[leg*2+1].localPosition=Vector3.Lerp(knee,ankle,.53f);
            }
            for(int i=0;i<upperHitboxes.Count;i++){
                var t=upperHitboxes[i];
                var p=t.localPosition;p.y=(i==0?1.87f:i==1?1.43f:i==2?1.10f:1.36f)-dip+gait.Pelvis;
                p.x=gait.Sway+(i<3?0:i==3?-.34f:.34f);
                p.z=(i==0?.78f:i==2?.10f:.38f)*Mathf.Sin(gait.Lean*Mathf.Deg2Rad);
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
            if(Shield==0||Energy<4){Guard=false;Riposte=0;Stagger=.43f;}
            Nudge(Position-from,.45f);
        }
        public int Hurt(float amount,Vector3 from,float force,bool friendly)
        {
            int dealt=Mathf.RoundToInt(Mathf.Min(Health,Mathf.Max(1,amount)));
            Health-=dealt;Momentum=0;chainTime=0;
            if(Health<=0&&friendly)Health=MaxHealth;
            // A committed Mercenary can absorb one light interruption per swing.
            // Damage still applies and the brace consumes stamina.
            if(!Dead&&Side==Side.Mercenary&&Attack is Technique move&&!AttackSpent&&!Braced&&
                force<=.65f&&AttackTime>=DuelRules.Move(Side,move).Wind*.45f&&Energy>=9){
                Braced=true;Spend(9);Recoil=.095f;Nudge(Position-from,force);
                return dealt;
            }
            Feinting=false;bufferedStrike=null;Riposte=0;Recoil=.26f;Stagger=Mathf.Max(Stagger,force>.65f?.36f:.18f);Attack=null;CancelDraw();Nock=0;Nocking=false;suppressDraw=true;
            Nudge(Position-from,force*3.8f);
            if(Dead){ Death=.001f; if(shieldCollider)shieldCollider.enabled=false; }
            return dealt;
        }
    }
}
