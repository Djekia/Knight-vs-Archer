
using System.Collections;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelSmoke : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var g=GetComponent<DuelGame>();
            g.Settings.graphics=0;g.Settings.shadows=false;g.Settings.master=0;g.Settings.particles=0;g.Settings.opponent=OpponentChoice.Default;
            if(g.Benchmark){Balance(g);yield break;}
            if(!Check(g.Audio.SongsLoaded,"Both full-length musical recordings loaded"))yield break;
            if(!Check(g.Audio.RecordedImpactsLoaded&&g.Audio.PollaxeLeadIn>.20f&&g.Audio.PollaxeLeadIn<.45f,
                "Both recordings are present, with the pollaxe lead-in trimmed at playback"))yield break;
            foreach(int distance in new[]{5,15,20}){
                g.Settings.distance=distance;g.StartDuel(Side.Spectator,true);
                if(!Check(Mathf.Abs(g.Range-distance)<.001f,"Spawn separation "+distance))yield break;
                if(!Check(g.Left.Model.RigMeshes==2&&g.Left.Model.RigBones>=55,"Gothic armor and cape use the imported skeleton"))yield break;
                yield return null;
            }

            g.Settings.distance=5;g.StartDuel(Side.Spectator,true);
            Fighter k=g.Left,a=g.Right;
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Yaw=0,Move=Vector3.right,Sprint=true};
            yield return new WaitForSeconds(.32f);
            if(!Check(k.Grounded&&k.Sprint&&k.Motion.x>4.4f,"Knight drives a directional sprint through the skinned rig"))yield break;
            float knightGround=k.Position.y;
            g.TestLeft=new Intent{Yaw=0,Move=Vector3.right,Jump=true};
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Yaw=0};
            yield return new WaitForSeconds(.23f);
            if(!Check(!k.Grounded&&k.Position.y-knightGround>.45f,"Knight enters a loaded airborne stance"))yield break;
            for(int ticks=0;ticks<84&&!k.Grounded;ticks++)yield return new WaitForFixedUpdate();
            if(!Check(k.Grounded&&k.Land>.12f,"Knight blends into landing compression"))yield break;
            var stable=new Vector3(.81f,0,0);
            DuelGait.Solve(Vector3.zero,stable,Vector3.right,.42f,.42f,out var joint,out var end);
            if(!Check(Mathf.Abs(joint.magnitude-.42f)<.001f&&Mathf.Abs(Vector3.Distance(joint,end)-.42f)<.001f,"Two-bone solve preserves segment length for a parallel pole"))yield break;

            g.StartDuel(Side.Spectator,true);k=g.Left;a=g.Right;
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180,Move=Vector3.back,Sprint=true};
            yield return new WaitForSeconds(.32f);
            if(!Check(a.Grounded&&a.Sprint&&a.Motion.magnitude>4.7f&&a.StepCycle>2,"Archer accelerates into its grounded sprint cycle"))yield break;
            float ground=a.Position.y;
            g.TestRight=new Intent{Yaw=180,Move=Vector3.back,Jump=true};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180,Move=Vector3.back};
            yield return new WaitForSeconds(.24f);
            if(!Check(!a.Grounded&&a.Position.y-ground>.55f,"Archer leaves ground with an airborne pose"))yield break;
            float oldVelocity=a.Body.linearVelocity.y;
            g.TestRight=new Intent{Yaw=180,Jump=true};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            if(!Check(a.Body.linearVelocity.y<oldVelocity+.1f,"Airborne jump press does not apply a second impulse"))yield break;
            for(int i=0;i<84&&!a.Grounded;i++)yield return new WaitForFixedUpdate();
            if(!Check(a.Grounded&&a.Land>.12f&&Mathf.Abs(a.Position.y-ground)<.055f,"Archer lands into the compression pose"))yield break;

            g.StartDuel(Side.Spectator,true);k=g.Left;a=g.Right;
            if(!Check(a.Model.RigMeshes==1&&a.Model.RigBones>=20,"Archer uses the generated skinned rig"))yield break;
            int stock=a.Ammo;
            g.TestRight=new Intent{Yaw=180,Aim=Vector3.back,Draw=true,AimHeld=true};
            yield return new WaitForSeconds(.08f);
            if(!Check(a.Nocking&&a.Draw==0,"Archer reaches for an arrow before drawing"))yield break;
            yield return new WaitForSeconds(.33f);
            if(!Check(a.Drawing&&a.Draw>.16f&&a.AimBlend>.82f,"Archer builds draw power in the aim stance"))yield break;
            g.TestRight=new Intent{Yaw=180,Draw=true,CancelDraw=true};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180,Draw=true};
            yield return new WaitForSeconds(.11f);
            if(!Check(!a.Drawing&&a.Ammo==stock,"Cancel does not fire or restart while attack stays held"))yield break;
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180,Aim=Vector3.back,Draw=true,AimHeld=true};
            yield return new WaitForSeconds(.53f);
            g.TestRight=new Intent{Yaw=180,Aim=Vector3.back,Release=true};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            if(!Check(a.Stats.Fired==1&&a.Ammo==stock-1&&a.Release>.10f,"Releasing the bow fires once and plays follow-through"))yield break;

            g.StartDuel(Side.Spectator,true);k=g.Left;a=g.Right;
            yield return new WaitForFixedUpdate();
            k.Simulate(new Intent{Guard=true,Yaw=0},.19f,g);
            Physics.SyncTransforms();
            k.ShieldPose(out var center,out _);
            a.Aim=(center-a.BowOrigin).normalized;a.Draw=1;
            g.Loose(a);
            float until=Time.time+.28f;
            while(Time.time<until){
                k.Simulate(new Intent{Guard=true,Yaw=0},.035f,g);
                yield return new WaitForFixedUpdate();
            }
            if(!Check(k.Health==k.MaxHealth&&k.Stats.Blocked==1&&k.Shield<k.MaxShield,"Swept arrow meets the physical shield"))yield break;
            if(!Check(!g.Audio.LastMeleeClip,"Blocked arrows keep their separate impact audio"))yield break;

            k.Guard=false;k.GuardBlend=0;
            yield return new WaitForFixedUpdate();
            a.Aim=(k.Position+Vector3.up*1.41f-a.BowOrigin).normalized;a.Draw=1;
            g.Loose(a);
            yield return new WaitForSeconds(.33f);
            if(!Check(k.Health<k.MaxHealth&&a.Stats.Landed==1,"Unguarded projectile damages body"))yield break;

            g.StartDuel(Side.Spectator,true);
            k=g.Left;a=g.Right;
            a.Body.position=k.Position+Vector3.forward*1.33f;
            a.transform.position=a.Body.position;
            yield return new WaitForFixedUpdate();
            k.Simulate(new Intent{Strike=Technique.Horizontal,Yaw=0},.01f,g);
            if(!Check(a.Health==a.MaxHealth,"Wind-up does no damage"))yield break;
            yield return new WaitForSeconds(.58f);
            if(!Check(a.Health<a.MaxHealth&&k.Stats.Hits==1,"Active sword sweep damages once"))yield break;
            if(!Check(g.Audio.LastMeleeClip==Resources.Load<AudioClip>("CombatAudio/SwordMetal"),
                "A confirmed sword hit uses the imported metal recording"))yield break;

            g.StartDuel(Side.Spectator,true);
            yield return new WaitForFixedUpdate();
            if(!Check(g.WorldCast(new Vector3(9,1,3),Vector3.forward*6,.04f,out _)&&
                !g.WorldCast(new Vector3(0,1,3),Vector3.forward*6,.04f,out _),"Flank cover blocks the side lane and leaves centre clear"))yield break;
            k=g.Left;
            k.Simulate(new Intent{Strike=Technique.Horizontal},.01f,g);
            k.AttackTime=DuelRules.Move(k.Side,Technique.Horizontal).Duration-.09f;
            k.Simulate(new Intent{Strike=Technique.Quick},.01f,g);
            yield return new WaitForSeconds(.14f);
            if(!Check(k.Attack==Technique.Quick,"Late recovery accepts a single queued follow-up"))yield break;
            yield return new WaitForSeconds(.56f);
            if(!Check(!k.Attack.HasValue,"The queued strike fires only once"))yield break;

            foreach(int sign in new[]{-1,1}){
                g.StartDuel(Side.Knight,true);
                k=g.Left;a=g.Right;
                a.Body.position=a.transform.position=k.Position+Vector3.forward*1.38f;
                float farthest=0;
                for(int tick=0;tick<124;tick++){
                    float yaw=DuelRules.Yaw(a.Position-k.Position);
                    g.TestLeft=new Intent{Yaw=yaw,Move=DuelRules.Axis(yaw+sign*90),Orbit=true,Sprint=true,
                        Strike=tick==75?Technique.Horizontal:null};
                    yield return new WaitForFixedUpdate();
                    if(tick<75)farthest=Mathf.Max(farthest,g.Range);
                }
                if(!Check(k.Stats.Hits==1&&farthest<1.6f&&g.Contact=="HIT   "+k.Stats.Damage,
                    $"Physical sprint orbit {sign}, peak range {farthest}, hits {k.Stats.Hits}, cue {g.Contact}"))yield break;
            }
            foreach(Side side in new[]{Side.Knight,Side.Mercenary,Side.Archer}){
                g.Settings.opponent=OpponentChoice.Default;
                g.StartDuel(side,true);
                foreach(int sign in new[]{-1,1})foreach(Line line in System.Enum.GetValues(typeof(Line))){
                    if(!Orbit(g,side,line,sign,1.21f,null))yield break;
                    if(!Orbit(g,side,line,sign,.72f,null))yield break;
                }
                if(!Orbit(g,side,Line.Left,1,3.6f,null))yield break;
                yield return null;
            }
            g.Settings.opponent=OpponentChoice.Mercenary;
            g.StartDuel(Side.Knight,true);
            if(!Orbit(g,Side.Knight,Line.Right,1,.74f,Line.Right))yield break;
            if(!Orbit(g,Side.Knight,Line.Right,-1,1.32f,Line.Right))yield break;
            if(!Orbit(g,Side.Knight,Line.Right,-1,1.32f,Line.Down))yield break;
            g.Left.Energy=5;
            g.Left.Simulate(new Intent{Sprint=true,Move=Vector3.forward},.01f,g);
            if(!Check(g.Left.Exhausted&&!g.Left.Sprint,"Exhaustion prevents sprint cycling"))yield break;
            g.Settings.opponent=OpponentChoice.Default;
            g.Settings.distance=15;g.Settings.seconds=4;
            g.StartDuel(Side.Spectator);
            yield return new WaitForSecondsRealtime(4.75f);
            if(!Check(g.Ended&&g.Right.Stats.Fired>0,"Native AI duel reaches result"))yield break;
            yield return new WaitForSecondsRealtime(1.85f);
            if(!Check(g.State==DuelGame.ScreenState.Results&&g.ReplayAvailable,"Results and replay data"))yield break;
            g.Replay();
            yield return null;
            if(!Check(g.Replaying,"Replay mode starts"))yield break;

            g.Settings.distance=5;g.Settings.opponent=OpponentChoice.Knight;
            g.StartDuel(Side.Mercenary,true);
            var merc=g.Controlled;
            var opponent=g.Right;
            if(!Check(merc.Side==Side.Mercenary&&opponent.Side==Side.Knight&&merc.Model.RigMeshes==1&&merc.Model.RigBones>=60,
                "The roster starts a playable, skinned Mercenary versus Knight"))yield break;
            opponent.Body.position=merc.Position+Vector3.forward*1.79f;
            opponent.transform.position=opponent.Body.position;
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Strike=Technique.Thrust,Yaw=0};
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Yaw=0};
            if(!Check(opponent.Health==opponent.MaxHealth&&!g.Audio.LastMeleeClip,"The pollaxe holds its impact sound until the active hit"))yield break;
            yield return new WaitForSeconds(.50f);
            if(!Check(opponent.Health<opponent.MaxHealth&&merc.Stats.Hits==1,"The pollaxe spike hits once at reach"))yield break;
            if(!Check(g.Audio.LastMeleeClip==Resources.Load<AudioClip>("CombatAudio/PollaxeHit"),
                "A confirmed pollaxe hit uses the imported axe recording"))yield break;

            g.StartDuel(Side.Mercenary,true);merc=g.Controlled;opponent=g.Right;
            opponent.Body.position=merc.Position+Vector3.forward*1.26f;
            opponent.transform.position=opponent.Body.position;
            g.TestLeft=new Intent{Guard=true,Yaw=0};
            yield return new WaitForSeconds(.14f);
            g.TestRight=new Intent{Strike=Technique.Horizontal,Yaw=180};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForSeconds(.38f);
            if(!Check(merc.Health==merc.MaxHealth&&merc.Riposte>0&&merc.Energy<merc.MaxEnergy,
                "The Mercenary parries in melee and earns a riposte"))yield break;
            if(!Check(g.Audio.LastMeleeClip==Resources.Load<AudioClip>("CombatAudio/SwordMetal"),
                "A sword parry uses the sword clash recording"))yield break;

            g.TestLeft=new Intent{Guard=true,Strike=Technique.Horizontal};
            yield return new WaitForFixedUpdate();
            if(!Check(merc.Attack==Technique.Counter,"A riposte can start while guard is held"))yield break;
            g.StartDuel(Side.Mercenary,true);
            merc=g.Left;opponent=g.Right;
            opponent.Body.position=merc.Position+Vector3.forward*1.26f;
            opponent.transform.position=opponent.Body.position;
            g.TestRight=new Intent{Strike=Technique.Horizontal,Yaw=180};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            // Schedule the guard on simulation ticks, independent of rendering and loading time.
            for(int i=0;i<22;i++)yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Guard=true,Yaw=0};
            for(int i=0;i<18&&!opponent.AttackSpent;i++)yield return new WaitForFixedUpdate();
            if(!Check(merc.Riposte>.75f&&opponent.Stagger>.35f&&merc.Energy>merc.MaxEnergy-10,
                "Timed guard discounts parry cost and staggers the attacker"))yield break;

            g.Settings.opponent=OpponentChoice.Archer;
            g.StartDuel(Side.Mercenary,true);
            if(!Check(g.Controlled.Side==Side.Mercenary&&g.Right.Side==Side.Archer,"The Mercenary can face the Archer"))yield break;
            g.Settings.opponent=OpponentChoice.Mercenary;
            g.StartDuel(Side.Archer,true);
            if(!Check(g.Controlled.Side==Side.Archer&&g.Left.Side==Side.Mercenary,"The Archer can face a Mercenary opponent"))yield break;
            g.Settings.seconds=3;
            g.StartDuel(Side.Spectator);
            if(!Check(g.Controlled==null&&g.Left.Side==Side.Knight&&g.Right.Side==Side.Mercenary,"Spectator selects the Mercenary matchup"))yield break;
            yield return new WaitForSecondsRealtime(5.24f);
            if(!Check(g.Ended&&g.State==DuelGame.ScreenState.Results&&g.ReplayAvailable,
                "A Mercenary match reaches results and captures replay data"))yield break;

            g.Settings.opponent=OpponentChoice.Default;
            g.Settings.distance=5;
            foreach(Region region in new[]{Region.Head,Region.Torso,Region.Leg,Region.Arm}){
                g.StartDuel(Side.Archer,true);
                k=g.Left;a=g.Right;
                g.TestLeft=new Intent{Yaw=0};g.TestRight=new Intent{Yaw=180};
                yield return new WaitForFixedUpdate();
                Vector3 aim=Vector3.zero;
                foreach(var part in k.HitParts)if(part.Value==region){aim=part.Key.bounds.center;break;}
                a.Draw=1;a.Aim=(aim-a.BowOrigin).normalized;
                a.Aim=(aim-a.BowOrigin).normalized;
                g.Loose(a);
                for(int tick=0;tick<22&&a.Stats.Landed==0;tick++)yield return new WaitForFixedUpdate();
                if(!Check(a.Stats.Landed==1&&g.Contact.StartsWith(region.ToString().ToUpperInvariant()),
                    $"Real projectile hits {region}, feedback {g.Contact}"))yield break;
            }
            foreach(Side fighter in new[]{Side.Knight,Side.Mercenary,Side.Archer}){
                float D(Region r)=>DuelRules.ArrowDamage(53,1,r,fighter);
                if(!Check(D(Region.Head)>1.45f*D(Region.Torso)&&D(Region.Arm)<.75f*D(Region.Torso)&&D(Region.Leg)<.8f*D(Region.Torso),
                    $"Damage ordering on {fighter}, head {D(Region.Head):F1} torso {D(Region.Torso):F1} arm {D(Region.Arm):F1} leg {D(Region.Leg):F1}"))yield break;
            }
            g.StartDuel(Side.Knight,true);k=g.Left;
            g.TestLeft=new Intent{Walk=true,Move=Vector3.forward,Sprint=true};
            for(int i=0;i<40;i++)yield return new WaitForFixedUpdate();
            if(!Check(!k.Sprint&&k.Motion.magnitude>1.4f&&k.Motion.magnitude<1.6f,"Walk modifier sets a measured pace"))yield break;
            g.TestLeft=new Intent{Strike=Technique.Heavy};
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{CancelDraw=true};
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent();
            for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
            if(!Check(!k.Attack.HasValue&&k.Energy<k.MaxEnergy&&k.Stats.Hits==0,"Feint returns to ready, costs stamina and cannot hit"))yield break;
            Vector3 pack=g.Arena.FirstSupply;
            if(!Check(g.Arena.Collect(pack)&&!g.Arena.Collect(pack),"Provisions can only be collected once"))yield break;
            int seed=g.Arena.Seed;
            g.Pause();g.ToggleTarget();
            for(int i=0;i<45;i++)yield return new WaitForFixedUpdate();
            if(!Check(Mathf.Abs(g.Right.Position.x)>.28f,"Moving practice target travels across the lane"))yield break;
            g.StartRun(Side.Knight);
            if(!Check(g.Arena.Seed!=seed&&g.Run.Stage==0,"A fresh Gauntlet starts with new scenery"))yield break;
            for(int stage=0;stage<4;stage++){
                if(!Check(g.Run.Stage==stage&&g.Controlled!=null&&g.Left.Side!=g.Right.Side&&g.Rules.rounds==1,
                    "Gauntlet stage "+stage+" at "+g.Arena.Venue))yield break;
                g.TestLeft=new Intent();g.TestRight=new Intent{Yaw=180};
                g.Controlled.Health=g.Controlled.MaxHealth*.55f;
                g.Right.Health=1;g.Rules.seconds=0;
                yield return new WaitForFixedUpdate();
                if(!Check(g.Run.Cleared==stage+1&&g.Winner==Side.Knight,"Gauntlet records victory "+(stage+1)))yield break;
                if(stage<3){
                    for(int i=0;i<350&&g.State!=DuelGame.ScreenState.Results;i++)yield return new WaitForSecondsRealtime(.02f);
                    bool rest=stage!=0;
                    g.LeaveCamp(rest);
                    if(!Check(g.Run.Stage==stage+1&&g.Run.StaminaBonus==15&&Mathf.Abs(g.Controlled.Health/g.Controlled.MaxHealth-(rest?1:.73f))<.01f,
                        "Camp restores health and carries the upgrade"))yield break;
                }
            }
            if(!Check(g.Run.Finished&&g.Run.Score>4000,"Four stages complete with cumulative score"))yield break;
            g.StartDuel(Side.Knight,true);
            if(!Check(g.Run==null&&g.Controlled.MaxEnergy==g.Settings.knightStamina,"Run upgrades do not leak into training"))yield break;
            foreach(float speed in new[]{1.54f,3.41f,5.56f,6.55f}){
                k=g.Left;k.Motion=Vector3.forward*speed;k.Grounded=true;k.Land=0;k.Yaw=0;
                k.transform.rotation=Quaternion.identity;k.StepCycle=0;
                var start=DuelGait.Sample(k,k.transform);
                Vector3 initial=start.Foot(0);
                float peak=0,slip=0;
                for(int frame=0;frame<=100;frame++){
                    k.StepCycle=frame*.01f*2*Mathf.PI;
                    var pose=DuelGait.Sample(k,k.transform);
                    peak=Mathf.Max(peak,pose.Foot(0).y);
                    if(frame<28)slip=Mathf.Max(slip,Mathf.Abs(pose.Foot(0).z+frame*.01f*DuelGait.CycleLength(speed)-initial.z));
                    k.Model.Pose(k,false,frame*.01f);
                }
                var endPose=DuelGait.Sample(k,k.transform);
                if(!Check(slip<.001f&&Vector3.Distance(initial,endPose.Foot(0))<.001f&&peak>.19f&&
                    start.FreeHand(1).z>start.FreeHand(0).z&&initial.z>start.Foot(1).z,
                    $"Gait {speed} m/s loops with opposing arm swing and stance slip {slip:F4}m"))yield break;
            }
            g.StartDuel(Side.Mercenary,true);merc=g.Controlled;
            merc.Attack=Technique.Heavy;merc.AttackTime=.31f;
            float initialStamina=merc.Energy;
            merc.Hurt(10,g.Right.Position,.32f,false);
            if(!Check(merc.Braced&&merc.Attack.HasValue&&merc.Energy==initialStamina-9&&merc.Health==merc.MaxHealth-10,
                "Mercenary brace costs nine stamina and preserves damage"))yield break;
            merc.Hurt(10,g.Right.Position,.32f,false);
            if(!Check(!merc.Attack.HasValue,"Second hit interrupts the same swing"))yield break;
            g.StartDuel(Side.Archer,true);
            var ranger=g.Controlled;
            g.SampleDraw(true,true,false);
            for(int tick=0;tick<110;tick++)g.StepRound(.01f);
            if(!Check(ranger.Draw>.95f&&ranger.Stats.Fired==0,"Player input stays drawn between render samples"))yield break;
            g.SampleDraw(false,false,true);
            for(int tick=0;tick<55;tick++)g.StepRound(.01f);
            if(!Check(ranger.Stats.Fired==1&&!ranger.Drawing,"Sampled release fires exactly once"))yield break;
            g.SampleDraw(true,true,false);g.SampleDraw(false,false,true);
            for(int tick=0;tick<50;tick++)g.StepRound(.01f);
            if(!Check(ranger.Stats.Fired==2,"Press and release between physics ticks produces one quick shot"))yield break;
            Debug.Log("KVA native smoke: PASS");
            Application.Quit(0);
        }
        private static void Balance(DuelGame g)
        {
            Physics.simulationMode=SimulationMode.Script;
            g.Settings.seconds=55;g.Settings.difficulty=Difficulty.Normal;
            int total=0;
            foreach(var pair in new[]{(Side.Knight,OpponentChoice.Archer),(Side.Mercenary,OpponentChoice.Archer),(Side.Knight,OpponentChoice.Mercenary)}){
                int left=0,right=0,draw=0,timeout=0;float duration=0;
                for(int trial=0;trial<12;trial++){
                    Random.InitState(2048+trial);
                    g.Settings.opponent=pair.Item2;
                    g.Settings.venue=(Venue)(trial%4);
                    g.Settings.distance=new[]{5,15,20}[trial%3];
                    g.StartDuel(pair.Item1);
                    for(int tick=0;tick<5600&&!g.Ended;tick++){
                        g.StepRound(.01f);
                        Physics.Simulate(.01f);
                    }
                    if(!g.Ended){Debug.LogError("Simulation stalled");Application.Quit(3);return;}
                    if(g.Winner==g.Left.Side)left++;else if(g.Winner==g.Right.Side)right++;else draw++;
                    if(g.Clock>=55)timeout++;
                    Debug.Log($"Trial {trial} {g.Left.Side} vs {g.Right.Side} {g.Settings.distance}m {g.Winner} {g.Clock:F1}s, hits {g.Left.Stats.Hits}/{g.Right.Stats.Hits}, arrows {g.Right.Stats.Landed}/{g.Right.Stats.Fired}");
                    duration+=g.Clock;total++;
                }
                Debug.Log($"Balance {pair.Item1} vs {pair.Item2} wins {left}/{right} draws {draw} timeouts {timeout} mean {duration/12:F1}s");
            }
            Debug.Log($"Completed {total} balance matches");
            Application.Quit(0);
        }

        // Drive a known circular trajectory at 100 Hz through the actual combat solver.
        private static bool Orbit(DuelGame g,Side side,Line line,int sign,float radius,Line? guard)
        {
            Fighter unit=g.Controlled,target=unit==g.Left?g.Right:g.Left;
            unit.Bow=false;unit.Yaw=0;unit.Attack=null;unit.Energy=unit.MaxEnergy;
            unit.Riposte=unit.Stagger=target.Stagger=0;
            target.Energy=target.MaxEnergy;target.Health=target.MaxHealth;
            int before=unit.Stats.Hits;
            for(int tick=0;tick<68;tick++){
                float yaw=sign*tick*1.32f;
                unit.Body.position=unit.transform.position=-DuelRules.Axis(yaw)*radius+Vector3.up*.01f;
                target.Body.position=target.transform.position=Vector3.up*.01f;
                var attack=new Intent{Yaw=yaw,Strike=tick==0?DuelRules.Cut(line):null};
                var defend=new Intent{Yaw=yaw+180,Guard=guard.HasValue,GuardLine=guard??Line.Left};
                g.TestLeft=unit==g.Left?attack:defend;g.TestRight=unit==g.Left?defend:attack;
                g.StepRound(.01f);
            }
            bool damaged=unit.Stats.Hits==before+1&&target.Health<target.MaxHealth;
            bool valid=radius>3?unit.Stats.Hits==before&&!unit.AttackSpent:
                guard==line?target.Riposte>0&&unit.Stats.Hits==before:damaged;
            return Check(valid,$"Orbit {side} {line} sign {sign} radius {radius} guard {guard} hits {unit.Stats.Hits-before} {unit.Attack} t={unit.AttackTime} spent={unit.AttackSpent} cue={g.Contact} yaw={unit.Yaw} hp={target.Health} clock={g.Clock}");
        }
        private static bool Check(bool passed,string name)
        {
            if(passed){Debug.Log("KVA native smoke: "+name);return true;}
            Debug.LogError("KVA native smoke FAILED: "+name);
            Application.Quit(3);return false;
        }
    }
}
