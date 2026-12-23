
using System.Collections;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelSmoke : MonoBehaviour
    {
        // The editor harness ends a run itself, so only a built player quits.
        internal static event System.Action<bool> Finished;
        private static void Finish(bool passed)
        {
            Finished?.Invoke(passed);
            if(!Application.isEditor)Application.Quit(passed?0:3);
        }
        private static bool FallChecks(DuelGame g)
        {
            if(!Check(DuelAudio.ResultCue(Side.Knight,Side.Archer)=="defeat"&&
                DuelAudio.ResultCue(Side.Archer,Side.Archer)=="victory"&&DuelAudio.ResultCue(Side.Archer,null)=="finish",
                "Distinct loss, victory and draw calls"))return false;
            foreach(var role in new[]{Side.Knight,Side.Archer,Side.Mercenary,Side.Swordsman,Side.Crossbowman,Side.Axeman,Side.Elmin,Side.Lion,Side.Huscarl}){
                g.StartDuel(role,true);
                var f=g.Controlled;
                f.Hurt(999,f.Position+f.Facing,0,false);
                var last=f.Model.Crown;
                float worst=0;
                for(int n=0;n<=115;n++){
                    f.Death=n*.01f;
                    f.Model.Pose(f,false,f.Death);
                    if(n>0)worst=Mathf.Max(worst,Vector3.Distance(last,f.Model.Crown));
                    last=f.Model.Crown;
                }
                if(!Check(worst<.18f&&last.y>.06f&&last.y<.31f&&f.Model.Hip.y<.21f,
                    $"{role} settles on ground, head {last.y:F3}, peak step {worst:F3}"))return false;
            }
            g.StartDuel(Side.Knight,true);
            var bard=g.Arena.Bard;
            var k=g.Controlled;
            void Place(Fighter unit,float range){
                var p=bard.Root.position-Vector3.right*range;p.y=.016f;
                unit.transform.SetPositionAndRotation(p,Quaternion.Euler(0,90,0));
                unit.Body.position=p;unit.Body.rotation=unit.transform.rotation;unit.Yaw=90;
                Physics.SyncTransforms();
            }
            Place(k,1.35f);
            g.TestLeft=new Intent{Yaw=90,Strike=Technique.Horizontal};g.TestRight=new Intent();
            g.StepRound(.01f);g.TestLeft=new Intent{Yaw=90};
            for(int i=0;i<85;i++)g.StepRound(.01f);
            if(!Check(bard.Health<50&&bard.Health>0&&k.Stats.Hits==0,$"Stage contact reduces bard HP once, HP {bard.Health}"))return false;
            g.StartDuel(Side.Archer,true,false,true);
            if(!Check(bard.Health==50&&bard.Body.enabled,"Bard resets on a reused arena"))return false;
            Place(g.Controlled,4.4f);
            g.TestRight=new Intent{Yaw=90};g.TestLeft=new Intent();
            for(int shot=0;shot<2&&!bard.Dead;shot++){
                var a=g.Controlled;a.Aim=Vector3.right;a.Draw=1;
                a.Aim=(bard.Body.bounds.center-a.BowOrigin).normalized;
                g.Loose(a);
                for(int n=0;n<25;n++)g.StepRound(.01f);
            }
            if(!Check(bard.Dead&&!bard.Body.enabled&&!g.Ended&&!g.Audio.BardPlaying&&g.Controlled.Stats.Damage==0,
                $"Projectile reaches bard without ending duel or scoring, HP {bard.Health}"))return false;
            g.StartDuel(Side.Knight,true,false,true);
            return Check(bard.Health==50&&g.Audio.BardPlaying,"Stage music resumes on round reset");
        }

        private static bool WristStudy(Fighter f)
        {
            Transform item=f.Model.DisplayWeapon;
            var previous=Quaternion.identity;
            float maxTurn=0,maxBend=0,maxSlip=0,maxGap=0,turnAt=0;
            string label="";
            bool sampled=false;
            void Begin(string name){
                label=name;
                maxTurn=maxBend=maxSlip=maxGap=turnAt=0;
                sampled=false;
            }
            void Sample(float clock){
                f.Model.Pose(f,false,clock);
                var frame=f.Model.WristFrame;
                if(sampled){
                    float turn=Quaternion.Angle(previous,frame);
                    if(turn>maxTurn){maxTurn=turn;turnAt=clock;}
                }
                previous=frame;sampled=true;
                float delta=Vector3.Angle(frame*Vector3.forward,f.Model.ForearmAxis);
                maxBend=Mathf.Max(maxBend,delta);
                maxSlip=Mathf.Max(maxSlip,Vector3.Angle(f.Model.GripAxis,item.forward));
                maxGap=Mathf.Max(maxGap,f.Model.GripGap);
            }
            bool End(bool locomotion=false){
                bool stable=sampled&&maxTurn<(locomotion?6f:45f)&&maxBend<(locomotion?26f:42.5f);
                return Check(stable&&maxGap<.001f&&maxSlip<.15f,$"Wrist {label} peak turn {maxTurn:F1} at {turnAt:F2} bend {maxBend:F1} slip {maxSlip:F1} gap {maxGap:F5}");
            }
            foreach(Technique move in System.Enum.GetValues(typeof(Technique))){
                Begin(move.ToString());
                f.Attack=move;f.AttackYaw=f.Yaw;
                float duration=DuelRules.Move(f.Side,move).Duration;
                for(float t=0;t<duration;t+=.01f){
                    f.AttackTime=t;
                    Sample(t);
                }
                f.Attack=null;f.AttackTime=0;
                Sample(duration);
                if(!End())return false;
            }
            foreach(Line line in System.Enum.GetValues(typeof(Line))){
                Begin("guard "+line);
                f.GuardLine=line;
                for(int i=0;i<80;i++){
                    f.Guard=i>=4&&i<52;
                    if(i==28)f.ParryPulse=1;
                    f.AnimateGuard(.01f);Sample(.01f*i);
                }
                if(!End())return false;
            }
            Begin("idle");
            for(int i=0;i<=180;i++)Sample(i*.025f);
            if(!End(true))return false;
            Begin("moving");
            f.Motion=f.Facing*5;f.Sprint=true;
            for(int i=0;i<=120;i++){f.StepCycle=i*.115f;Sample(i*.01f);}
            if(!End(true))return false;
            Begin("speed changes");
            for(int i=0;i<=448;i++){
                float speed=Mathf.PingPong(i*.025f,5.6f);
                f.Motion=f.Facing*speed;
                f.Sprint=speed>3.5f;
                f.StepCycle+=speed*.01f*2*Mathf.PI/DuelGait.CycleLength(speed);
                Sample(i*.01f);
            }
            f.Motion=Vector3.zero;f.Sprint=false;f.StepCycle=0;
            return End(true);
        }
        // Run only in a graphical Windows player. Keep headless tests and the editor
        // from resizing windows or changing the user's display preferences.
        private IEnumerator DisplayStudy(DuelGame game)
        {
            var original=Screen.fullScreenMode;
            bool ok=true;
            foreach(var mode in new[]{FullScreenMode.FullScreenWindow,FullScreenMode.ExclusiveFullScreen,FullScreenMode.Windowed,original}){
                game.ApplyDisplay(mode);
                yield return new WaitForSecondsRealtime(.6f);
                Debug.Log($"Display requested {mode}, actual {Screen.fullScreenMode}, {Screen.width} x {Screen.height}");
                ok&=Screen.fullScreenMode==mode;
            }
            var defaults=new DuelSettings();
            game.SetFrameTiming(defaults.vSync,defaults.fpsCap);
            yield return new WaitForSecondsRealtime(.3f);
            float began=Time.realtimeSinceStartup;
            int firstFrame=Time.frameCount;
            yield return new WaitForSecondsRealtime(1);
            Debug.Log($"VSync default {QualitySettings.vSyncCount}, target {Application.targetFrameRate}, refresh {Screen.currentResolution.refreshRateRatio.value:F2}, measured {(Time.frameCount-firstFrame)/(Time.realtimeSinceStartup-began):F1}");
            ok&=QualitySettings.vSyncCount>0&&Application.targetFrameRate==60;
            foreach(int cap in DuelSettings.FrameCaps){
                game.SetFrameTiming(false,cap);
                yield return new WaitForSecondsRealtime(.25f);
                float start=Time.realtimeSinceStartup;
                int frame=Time.frameCount;
                yield return new WaitForSecondsRealtime(1);
                float measured=(Time.frameCount-frame)/(Time.realtimeSinceStartup-start);
                Debug.Log($"FPS cap {cap}, target {Application.targetFrameRate}, VSync {QualitySettings.vSyncCount}, measured {measured:F1}");
                ok&=Application.targetFrameRate==cap&&QualitySettings.vSyncCount==0&&(cap<0||measured<=cap*1.1f+1);
            }
            game.SetFrameTiming(true,game.Settings.fpsCap);
            ok&=QualitySettings.vSyncCount>0&&Application.targetFrameRate==60&&game.Settings.fpsCap==-1;
            Debug.Log($"VSync restored {QualitySettings.vSyncCount}, target {Application.targetFrameRate}");
            Finish(ok);
        }

        private static bool SliderStudy(DuelGame game)
        {
            var ui=game.Interface;
            int id=42,hot=0,focus=0;
            float savedMusic=game.Settings.music;
            void Send(EventType type,float x,float wheel=0,bool over=true)
            {
                var e=new DuelInterface.SliderEvent(type,x/100f,over,new Vector2(0,wheel));
                ui.SliderInput(ui.Fields(3)[1],id,e,ref hot,ref focus);
            }
            Send(EventType.MouseDown,25);
            Send(EventType.MouseDrag,74);
            float dragged=game.Settings.music;
            Send(EventType.MouseDrag,140,over:false);
            Send(EventType.MouseUp,140,over:false);
            if(!Check(Mathf.Approximately(dragged,.74f)&&game.Settings.music==1&&hot==0&&focus==id,$"Music slider drags, clamps and releases outside its track ({dragged}, {game.Settings.music}, capture {hot}, focus {focus})"))return false;
            Send(EventType.ScrollWheel,50,1);
            Send(EventType.ScrollWheel,50,1,over:false);
            if(!Check(Mathf.Approximately(game.Settings.music,.99f),"Wheel adjusts one percent only over the slider"))return false;
            Send(EventType.ScrollWheel,50,-1);
            if(!Check(game.Settings.music==1,"Reverse wheel raises music volume"))return false;
            game.Settings.music=savedMusic;
            game.SettingsChanged();
            return true;
        }

        private static bool Telegraph(DuelGame g)
        {
            // The wind-up holds the weapon toward the guard line, then hands off to the
            // unchanged start of the active swing.
            g.Settings.opponent=OpponentChoice.Default;
            float[] worst={1,1,1,1};
            string[] source={"","","",""};
            void Note(Line line,float score,string who){
                if(score>=worst[(int)line])return;
                worst[(int)line]=score;source[(int)line]=who;
            }
            foreach(var side in new[]{Side.Knight,Side.Swordsman,Side.Huscarl,Side.Lion,Side.Axeman,Side.Mercenary}){
                g.StartDuel(side,true);
                var f=g.Controlled;
                foreach(Line line in System.Enum.GetValues(typeof(Line))){
                    Technique move=DuelRules.Cut(line);
                    var strike=DuelRules.Move(side,move);
                    f.Attack=move;f.AttackYaw=f.Yaw;f.AttackTime=strike.Wind*.58f;
                    f.Model.Pose(f,false,0);
                    Vector3 aim=f.Model.DisplayWeapon.forward;
                    float right=Vector3.Dot(aim,f.transform.right),up=Vector3.Dot(aim,Vector3.up);
                    f.Attack=null;f.AttackTime=0;
                    float score=line switch {Line.Left=>-right,Line.Right=>right,Line.Up=>up,_=>-up};
                    Debug.Log($"KVA telegraph {side} {line}: right {right:F2} up {up:F2}");
                    Note(line,score,side+" "+move);
                }
                foreach(var pair in new[]{(Technique.Heavy,Line.Up),(Technique.Thrust,Line.Down)}){
                    var strike=DuelRules.Move(side,pair.Item1);
                    f.Attack=pair.Item1;f.AttackYaw=f.Yaw;f.AttackTime=strike.Wind*.58f;
                    f.Model.Pose(f,false,0);
                    float up=Vector3.Dot(f.Model.DisplayWeapon.forward,Vector3.up);
                    f.Attack=null;f.AttackTime=0;
                    Debug.Log($"KVA telegraph {side} {pair.Item1}: up {up:F2}");
                    Note(pair.Item2,pair.Item2==Line.Up?up:-up,side+" "+pair.Item1);
                }
                foreach(Technique move in new[]{Technique.Horizontal,Technique.Heavy,Technique.Thrust}){
                    var strike=DuelRules.Move(side,move);
                    f.Attack=move;f.AttackYaw=f.Yaw;f.AttackTime=strike.Wind-.002f;
                    f.ShieldOpen=DuelRules.Direction(move)==Line.Left?1:0;
                    f.Model.Pose(f,false,0);
                    if(DuelRules.Shielded(side)&&move==Technique.Horizontal){
                        // A left cut must cross in front of the boards, never through them.
                        Vector3 local=f.Model.Shield.InverseTransformPoint(f.Model.SwordPalm);
                        if(!Check(local.z<-.10f,$"{side} left cut keeps the sword hand in front of the shield, palm {local.z:F2} m behind the face"))return false;
                    }
                    Vector3 beforeAim=f.Model.DisplayWeapon.forward,beforePos=f.Model.DisplayWeapon.position;
                    f.AttackTime=strike.Wind;
                    f.Model.Pose(f,false,0);
                    float turn=Vector3.Angle(beforeAim,f.Model.DisplayWeapon.forward);
                    float gap=Vector3.Distance(beforePos,f.Model.DisplayWeapon.position);
                    f.Attack=null;f.AttackTime=0;f.ShieldOpen=0;
                    if(!Check(turn<6f&&gap<.07f,$"{side} {move} wind-up hands off to the swing start, turn {turn:F1} gap {gap:F3}"))return false;
                }
            }
            g.StartDuel(Side.Elmin,true);
            var fists=g.Controlled;
            foreach(Line line in System.Enum.GetValues(typeof(Line))){
                Technique move=DuelRules.Cut(line);
                var strike=DuelRules.Move(Side.Elmin,move);
                fists.Attack=move;fists.AttackYaw=fists.Yaw;
                Vector3 local=Boxing.Hand(fists,Boxing.Lead(move),strike.Wind*.58f,0);
                fists.Attack=null;fists.AttackTime=0;
                float score=line switch {Line.Left=>-local.x,Line.Right=>local.x,Line.Up=>local.y-1.5f,_=>1.25f-local.y};
                Debug.Log($"KVA telegraph Elmin {line}: fist ({local.x:F2}, {local.y:F2}, {local.z:F2})");
                Note(line,score,"Elmin "+move);
            }
            for(int i=0;i<4;i++)
                if(!Check(worst[i]>=.25f,$"Wind-up telegraph {(Line)i} weakest {worst[i]:F2} ({source[i]})"))return false;
            g.Settings.opponent=OpponentChoice.Default;
            return true;
        }
        private static bool Stance(DuelGame g)
        {
            // The resting weapon and fist show the selected cut line before any wind-up.
            g.Settings.opponent=OpponentChoice.Default;
            foreach(var side in new[]{Side.Knight,Side.Swordsman,Side.Huscarl,Side.Lion,Side.Axeman,Side.Mercenary}){
                g.StartDuel(side,true);
                var f=g.Controlled;
                float worstReach=0;string worstWhere="";
                foreach(Line line in System.Enum.GetValues(typeof(Line))){
                    for(int tick=0;tick<34;tick++)f.Simulate(new Intent{Yaw=f.Yaw,GuardLine=line},.01f,g);
                    f.Model.Pose(f,false,0);
                    Vector3 aim=f.Model.DisplayWeapon.forward;
                    float right=Vector3.Dot(aim,f.transform.right),up=Vector3.Dot(aim,Vector3.up);
                    float score=line switch {Line.Left=>-right,Line.Right=>right,Line.Up=>up,_=>-up};
                    if(!Check(score>=.25f,$"{side} stance {line} points right {right:F2} up {up:F2}"))return false;
                    float held=Vector3.Distance(DuelRules.Flat(f.Model.DisplayWeapon.position-f.Position),Vector3.zero);
                    if(held>worstReach){worstReach=held;worstWhere=line+" idle";}
                    Technique cut=DuelRules.Cut(line);
                    var strike=DuelRules.Move(side,cut);
                    f.Attack=cut;f.AttackYaw=f.Yaw;f.AttackTime=strike.Wind*.35f;
                    f.Model.Pose(f,false,0);
                    Vector3 windAim=f.Model.DisplayWeapon.forward;
                    float wRight=Vector3.Dot(windAim,f.transform.right),wUp=Vector3.Dot(windAim,Vector3.up);
                    float wScore=line switch {Line.Left=>-wRight,Line.Right=>wRight,Line.Up=>wUp,_=>-wUp};
                    float raised=Vector3.Distance(DuelRules.Flat(f.Model.DisplayWeapon.position-f.Position),Vector3.zero);
                    if(raised>worstReach){worstReach=raised;worstWhere=line+" wind-up";}
                    f.Attack=null;f.AttackTime=0;
                    if(!Check(wScore>=.25f,$"{side} wind-up {line} keeps the blade on the line, right {wRight:F2} up {wUp:F2}"))return false;
                }
                // Sword holds sit near the body with a bent elbow; the polearm keeps its wider sweep cue.
                if(side!=Side.Mercenary&&!Check(worstReach<.52f,$"{side} holds the sword close to the body, worst grip {worstReach:F2} m ({worstWhere})"))return false;
            }
            g.StartDuel(Side.Elmin,true);
            var fists=g.Controlled;
            foreach(Line line in System.Enum.GetValues(typeof(Line))){
                for(int tick=0;tick<34;tick++)fists.Simulate(new Intent{Yaw=fists.Yaw,GuardLine=line},.01f,g);
                int lead=line==Line.Left?-1:1;
                Vector3 local=Boxing.Hand(fists,lead,0,0);
                float score=line switch {Line.Left=>-local.x,Line.Right=>local.x,Line.Up=>local.y-1.55f,_=>1.35f-local.y};
                if(!Check(score>=.2f,$"Elmin stance {line} fist ({local.x:F2}, {local.y:F2}, {local.z:F2})"))return false;
            }
            // The Knight's sword sits in the gauntlet: palm on the grip, blade along the fist.
            g.StartDuel(Side.Knight,true);
            var knight=g.Controlled;
            float worstGap=0,worstTurn=0,worstZ=0;
            foreach(Technique move in new[]{Technique.Horizontal,Technique.Vertical,Technique.Thrust,Technique.Heavy}){
                var strike=DuelRules.Move(Side.Knight,move);
                foreach(float at in new[]{-1f,strike.Wind*.3f,strike.Wind*.58f,strike.Wind+.06f,strike.Wind+strike.Active*.5f}){
                    knight.Attack=at<0?null:move;knight.AttackYaw=knight.Yaw;knight.AttackTime=Mathf.Max(0,at);
                    knight.Model.Pose(knight,false,0);
                    var weapon=knight.Model.DisplayWeapon;
                    Vector3 local=weapon.InverseTransformPoint(knight.Model.SwordPalm);
                    worstGap=Mathf.Max(worstGap,Mathf.Sqrt(local.x*local.x+local.y*local.y));
                    worstZ=Mathf.Max(worstZ,Mathf.Abs(local.z-BipedSkin.GripCentre));
                    knight.BladePose(knight.AttackTime,out var hand,out var tip);
                    worstTurn=Mathf.Max(worstTurn,Vector3.Angle(weapon.forward,(tip-hand).normalized));
                }
            }
            knight.Attack=null;knight.AttackTime=0;
            if(!Check(worstGap<.02f&&worstZ<.02f,$"Knight sword palm sits on the grip, off axis {worstGap:F3} along {worstZ:F3}"))return false;
            if(!Check(worstTurn<35f,$"Knight blade follows the fist through the swing, worst {worstTurn:F1} degrees"))return false;
            return true;
        }
        private static bool TelegraphGuard(DuelGame g)
        {
            // The defender AI takes one reaction beat inside the visible wind-up, so a
            // telegraphed cut can be answered with a matching guard.
            g.Settings.difficulty=Difficulty.Normal;
            g.Settings.opponent=OpponentChoice.Axeman;
            Random.InitState(9182);
            int raised=0,answered=0,trials=0;
            foreach(Technique move in new[]{Technique.Heavy,Technique.Horizontal,Technique.Vertical}){
                Line line=DuelRules.Direction(move);
                float wind=DuelRules.Move(Side.Knight,move).Wind;
                int moveRaised=0;
                for(int trial=0;trial<24;trial++){
                    g.StartDuel(Side.Knight,true);
                    var k=g.Left;var ax=g.Right;
                    k.Body.position=k.transform.position=new Vector3(0,.016f,-.8f);
                    ax.Body.position=ax.transform.position=new Vector3(0,.016f,.8f);
                    ax.Yaw=180;ax.transform.rotation=Quaternion.Euler(0,180,0);
                    // Start the defender on a wrong line so only a successful read matches.
                    Line wrong=line==Line.Left?Line.Right:Line.Left;
                    ax.GuardLine=wrong;
                    Physics.SyncTransforms();
                    var brain=new DuelBrain();
                    g.TestLeft=new Intent{Yaw=0};g.TestRight=new Intent{Yaw=180,GuardLine=wrong};
                    brain.Choose(g,ax,k,false);
                    g.TestLeft=new Intent{Yaw=0,Strike=move};
                    g.StepRound(.01f);
                    g.TestLeft=new Intent{Yaw=0};
                    bool read=false;
                    for(int tick=0;tick<120&&k.Attack.HasValue;tick++){
                        var plan=brain.Choose(g,ax,k,false);
                        if(plan.Guard&&plan.GuardLine==line&&k.AttackTime<wind)read=true;
                        g.TestRight=new Intent{Yaw=plan.Yaw,Guard=plan.Guard,GuardLine=plan.GuardLine,Move=plan.Move};
                        g.StepRound(.01f);
                    }
                    trials++;
                    if(read){raised++;moveRaised++;}
                    if(read&&k.Stats.Hits==0&&ax.Health==ax.MaxHealth&&ax.Shield<ax.MaxShield)answered++;
                }
                Debug.Log($"KVA telegraph guard {move}: raised {moveRaised}/24");
            }
            g.Settings.opponent=OpponentChoice.Default;
            return Check(raised>=trials/3&&answered>=trials/4,
                $"Telegraph read: matching guard raised during wind-up {raised}/{trials}, shield answered {answered}/{trials}");
        }
        private IEnumerator Start()
        {
            var g=GetComponent<DuelGame>();
            g.Settings.graphics=0;g.Settings.shadows=false;g.Settings.master=0;g.Settings.particles=0;g.Settings.opponent=OpponentChoice.Default;
            if(g.Benchmark){Balance(g);yield break;}
            var oldDefaults=DuelSettings.FromSaved("{\"elminHealth\":150}");
            var oldCustom=DuelSettings.FromSaved("{\"elminHealth\":210}");
            var custom=new DuelSettings{elminHealth=150};
            if(!Check(oldDefaults.elminHealth==190&&oldCustom.elminHealth==210&&
                DuelSettings.FromSaved(JsonUtility.ToJson(custom)).elminHealth==150,"Elmin default migration preserves custom health"))yield break;
            custom.RestoreDefaults();
            if(!Check(custom.elminHealth==190&&custom.knightHealth==150,"Reset gives only Elmin 190 HP"))yield break;
            var rebalanced=DuelSettings.FromSaved("{\"knightStamina\":100,\"swordsmanHealth\":105,\"swordsmanStamina\":125,\"huscarlHealth\":115,\"lionHealth\":135,\"lionStamina\":112,\"mercenaryHealth\":125,\"mercenaryStamina\":115,\"archerHealth\":100,\"crossbowmanHealth\":95,\"crossbowmanStamina\":105,\"axemanHealth\":130,\"axemanStamina\":110}");
            var kept=DuelSettings.FromSaved("{\"lionHealth\":155,\"elminStamina\":160}");
            if(!Check(rebalanced.knightStamina==110&&rebalanced.swordsmanHealth==100&&rebalanced.swordsmanStamina==120&&
                rebalanced.huscarlHealth==130&&rebalanced.lionHealth==150&&rebalanced.lionStamina==110&&
                rebalanced.mercenaryHealth==120&&rebalanced.mercenaryStamina==105&&rebalanced.archerHealth==110&&
                rebalanced.crossbowmanHealth==110&&rebalanced.crossbowmanStamina==100&&rebalanced.axemanHealth==150&&rebalanced.axemanStamina==120&&
                kept.lionHealth==155&&kept.elminStamina==160,
                "2.0.0 rebalance migrates saved defaults and keeps custom values"))yield break;
            var healthPass=DuelSettings.FromSaved("{\"healthVersion\":2,\"elminHealth\":180,\"mercenaryHealth\":115,\"huscarlHealth\":125,\"axemanHealth\":140,\"knightHealth\":175}");
            if(!Check(healthPass.elminHealth==190&&healthPass.mercenaryHealth==120&&healthPass.huscarlHealth==130&&healthPass.axemanHealth==150&&healthPass.knightHealth==175,
                "2.0.1 health pass migrates 2.0.0 defaults and keeps custom health"))yield break;
            float spreadLow=2,spreadHigh=0,spreadSum=0;
            for(int i=0;i<4000;i++){float v=DuelRules.Variance();spreadLow=Mathf.Min(spreadLow,v);spreadHigh=Mathf.Max(spreadHigh,v);spreadSum+=v;}
            if(!Check(spreadLow>=.9f&&spreadHigh<=1.1f&&spreadHigh-spreadLow>.185f&&Mathf.Abs(spreadSum/4000-1)<.02f,
                $"Damage varies by ten percent either way (range {spreadLow:F3} to {spreadHigh:F3}, mean {spreadSum/4000:F3})"))yield break;
            g.Settings.elminHealth=custom.elminHealth;
            var changed=new DuelSettings{distance=5,role=Side.Archer,graphics=0,vSync=false,fpsCap=-1,
                displayMode=FullScreenMode.FullScreenWindow,windowWidth=900,music=0,fov=95,sensitivity=2};
            changed.bindings[(int)Button.Attack]=KeyCode.Space;
            var ongoing=changed.Snapshot();
            changed.RestoreDefaults();
            if(!Check(JsonUtility.ToJson(changed)==JsonUtility.ToJson(new DuelSettings()),
                "Reset restores every saved field including bindings, window size and VSync"))yield break;
            if(!Check(ongoing.distance==5&&ongoing.bindings[(int)Button.Attack]==KeyCode.Space,
                "Reset leaves the active round snapshot unchanged"))yield break;
            g.Settings.damage=1;
            if(!FallChecks(g))yield break;
            if(!SliderStudy(g))yield break;
            int sliders=0;
            for(int page=0;page<4;page++){
                foreach(var field in g.Interface.Fields(page)){
                    if(field.Set==null)continue;
                    sliders++;
                    if(!Check(field.FromPosition(-1)==field.Min&&Mathf.Approximately(field.FromPosition(2),field.Max)
                        &&field.Nudge(-1)<=field.Current&&field.Nudge(1)>=field.Current,"Slider limits "+field.Label))yield break;
                }
            }
            if(!Check(sliders>=35,"Numeric settings support dragging and stepping"))yield break;
            if(!Application.isEditor&&!Application.isBatchMode&&System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-kva-display-test")){
                yield return DisplayStudy(g);yield break;
            }
            if(!Check(DuelAudio.BardGain(2)>1.3f&&DuelAudio.BardGain(2)>DuelAudio.BardGain(7)&&
                DuelAudio.BardGain(7)>1&&DuelAudio.BardGain(12)==1,"Bard volume rises smoothly near the stage"))yield break;
            var defaults=new DuelSettings();
            if(!Check(defaults.vSync&&defaults.fpsCap==60&&DuelGame.SyncInterval(59.94)==1&&
                DuelGame.SyncInterval(120)==2&&DuelGame.SyncInterval(240)==4,"VSync defaults to a 60 FPS target"))yield break;
            JsonUtility.FromJsonOverwrite("{\"fpsCap\":120}",defaults);
            if(!Check(defaults.vSync&&defaults.fpsCap==120,"Legacy settings enable VSync and retain the manual cap"))yield break;
            foreach(var mode in DuelSettings.DisplayModes)foreach(int cap in DuelSettings.FrameCaps){
                var copy=new DuelSettings{displayMode=mode,fpsCap=cap,vSync=false}.Snapshot();
                if(!Check(!copy.vSync&&copy.displayMode==mode&&copy.fpsCap==cap,$"Display settings round trip {mode} cap {cap}"))yield break;
            }
            g.StartDuel(Side.Swordsman,true);
            if(!WristStudy(g.Controlled))yield break;
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-kva-wrist")){
                Finish(true);yield break;
            }
            if(!Telegraph(g))yield break;
            if(!Stance(g))yield break;
            if(!TelegraphGuard(g))yield break;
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
            foreach(Side side in new[]{Side.Knight,Side.Mercenary,Side.Archer,Side.Axeman,Side.Swordsman,Side.Crossbowman,Side.Elmin,Side.Lion,Side.Huscarl}){
                g.Settings.opponent=OpponentChoice.Default;
                g.StartDuel(side,true);
                if(!Check(g.Controlled.Model.RigBones>=20&&g.Controlled.Model.RigMeshes>0,side+" has a live skinned body"))yield break;
                foreach(int sign in new[]{-1,1})foreach(Line line in System.Enum.GetValues(typeof(Line))){
                    if(!Orbit(g,side,line,sign,side==Side.Elmin?1.08f:1.21f,null))yield break;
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
            bool mapped=true;
            foreach(Side hero in new[]{Side.Huscarl,Side.Lion,Side.Elmin,Side.Knight,Side.Archer,Side.Mercenary,Side.Axeman,Side.Swordsman,Side.Crossbowman})
                foreach(OpponentChoice choice in System.Enum.GetValues(typeof(OpponentChoice)))
                    if(choice!=OpponentChoice.Default){
                        Side wanted=(Side)System.Enum.Parse(typeof(Side),choice.ToString());
                        if(wanted!=hero)mapped&=DuelRules.GetRival(hero,choice)==wanted;
                    }
            if(!Check(mapped,"Every opponent choice selects its own fighter"))yield break;
            g.Settings.seconds=3;
            g.StartDuel(Side.Spectator);
            if(!Check(g.Controlled==null&&g.Left.Side==Side.Knight&&g.Right.Side==Side.Mercenary,"Spectator selects the Mercenary matchup"))yield break;
            yield return new WaitForSecondsRealtime(5.24f);
            if(!Check(g.Ended&&g.State==DuelGame.ScreenState.Results&&g.ReplayAvailable,
                "A Mercenary match reaches results and captures replay data"))yield break;

            g.Settings.opponent=OpponentChoice.Knight;
            g.StartDuel(Side.Lion,true);
            var lion=g.Controlled;
            var plate=lion.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            if(!Check(lion.Model.RigBones>=23&&lion.Shield>0&&lion.Model.Shield&&lion.Model.DisplayWeapon&&plate,
                $"Lion Knight rig {lion.Model.RigBones} nodes, shield {lion.Shield}, material {plate}"))yield break;
            if(!Check(Resources.Load<Texture2D>("Characters/LionCloth")&&Resources.Load<Texture2D>("Characters/LionRelief")&&
                Resources.Load<Texture2D>("Characters/LionSteel"),"Lion Knight packaged textures"))yield break;
            var shieldSize=lion.Model.ShieldHull.bounds.size;
            if(!Check(shieldSize.x<.6f&&shieldSize.y<.9f&&shieldSize.z<.06f&&Resources.Load<Texture2D>("Characters/LionHeraldry"),
                "Curved lion heater shield and painted crest"))yield break;
            bool GripStudy(Fighter actor)
            {
                foreach(Technique move in System.Enum.GetValues(typeof(Technique))){
                    actor.Attack=move;
                    for(int frame=0;frame<=24;frame++){
                        actor.AttackTime=DuelRules.Move(actor.Side,move).Duration*frame/24f;
                        actor.Model.Pose(actor,false,actor.AttackTime);
                        if(actor.Model.GripGap>.001f||Vector3.Angle(actor.Model.GripAxis,actor.Model.DisplayWeapon.forward)>.1f||
                           !float.IsFinite(actor.Model.DisplayWeapon.position.sqrMagnitude)||actor.Model.ForearmAxis.magnitude<.19f){
                            Check(false,actor.Side+" arm "+move);return false;
                        }
                    }
                }
                return Check(true,actor.Side+" grip across every attack");
            }
            if(!GripStudy(lion))yield break;
            g.StartDuel(Side.Huscarl,true);
            var huscarl=g.Controlled;
            if(!Check(huscarl.Model.RigBones>=23&&huscarl.Model.RigMeshes==1,
                $"Huscarl rig {huscarl.Model.RigBones} nodes, {huscarl.Model.RigMeshes} meshes"))yield break;
            if(!Check(huscarl.Health==130&&huscarl.Energy==115,$"Huscarl HP {huscarl.Health}, stamina {huscarl.Energy}"))yield break;
            if(!Check(Resources.Load<Material>("Characters/Huscarl/wool_olive")&&Resources.Load<Texture2D>("Characters/Huscarl/wool_olive_albedo"),
                "Huscarl packaged wool material and texture")||!GripStudy(huscarl))yield break;
            g.StartDuel(Side.Elmin,true);
            var boxer=g.Controlled;
            if(!Check(boxer.Health==190&&boxer.MaxHealth==190,"Elmin starts with 190 HP"))yield break;
            if(!Check(boxer.Model.RigBones>=53&&boxer.Model.RigMeshes==1&&boxer.Shield==0&&!boxer.Bow&&boxer.Model.DisplayWeapon==null,"Elmin uses one unarmed skinned rig with digits"))yield break;
            boxer.Model.Pose(boxer,true,0);
            var skin=boxer.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!Check(skin.enabled&&skin.bones.Length>=45&&skin.sharedMesh.vertexCount>43000,"First-person fists retain both weighted hands"))yield break;
            boxer.Model.Pose(boxer,false,0);
            foreach(Technique punch in System.Enum.GetValues(typeof(Technique))){
                var move=DuelRules.Move(Side.Elmin,punch);
                boxer.Attack=punch;
                for(int frame=0;frame<=40;frame++){
                    boxer.AttackTime=move.Duration*frame/40f;
                    boxer.Model.Pose(boxer,false,boxer.AttackTime);
                    if(!float.IsFinite(boxer.Model.ForearmAxis.sqrMagnitude)||boxer.Model.ForearmAxis.magnitude<.18f){
                        Check(false,"Invalid forearm "+punch);yield break;
                    }
                }
                g.StartDuel(Side.Elmin,true);boxer=g.Controlled;opponent=g.Right;
                opponent.Body.position=opponent.transform.position=boxer.Position+Vector3.forward*.94f;
                yield return new WaitForFixedUpdate();
                g.TestLeft=new Intent{Strike=punch,Yaw=0};
                yield return new WaitForFixedUpdate();
                g.TestLeft=new Intent{Yaw=0};
                yield return new WaitForSeconds(move.Wind+move.Active+.06f);
                if(!Check(boxer.Stats.Hits==1&&opponent.Health<opponent.MaxHealth,"Elmin lands "+move.Name+" once"))yield break;
            }
            g.StartDuel(Side.Elmin,true);boxer=g.Controlled;
            boxer.Spend(25);
            boxer.ConnectPunch(Technique.Quick);boxer.ConnectPunch(Technique.Quick);
            if(!Check(boxer.Momentum==1,"Repeat jabs cannot build a finisher"))yield break;
            boxer.ConnectPunch(Technique.Thrust);
            if(!Check(boxer.Momentum==2&&boxer.ConnectPunch(Technique.Rising)&&boxer.Momentum==0&&boxer.Energy==boxer.MaxEnergy-15,"Alternating combo spends both points and refunds 10 stamina"))yield break;
            boxer.ConnectPunch(Technique.Quick);boxer.Hurt(5,boxer.Position+boxer.Facing,0,false);
            if(!Check(boxer.Momentum==0,"Taking damage breaks the sequence"))yield break;
            g.StartDuel(Side.Elmin,true);
            boxer=g.Controlled;
            boxer.ConnectPunch(Technique.Quick);
            for(int tick=0;tick<190;tick++)g.StepRound(.01f);
            if(!Check(boxer.Momentum==0,"Momentum expires away from contact"))yield break;
            g.StartDuel(Side.Elmin,true);
            boxer=g.Controlled;opponent=g.Right;
            int hits=0;
            foreach(var punch in new[]{Technique.Quick,Technique.Thrust,Technique.Heavy}){
                opponent.Body.position=opponent.transform.position=boxer.Position+Vector3.forward*.94f;
                opponent.Body.linearVelocity=Vector3.zero;
                yield return new WaitForFixedUpdate();
                g.TestLeft=new Intent{Strike=punch,Yaw=0};
                yield return new WaitForFixedUpdate();
                g.TestLeft=new Intent{Yaw=0};
                yield return new WaitForSeconds(DuelRules.Move(Side.Elmin,punch).Duration+.05f);
                hits++;
                if(!Check(boxer.Stats.Hits==hits&&boxer.Momentum==hits%3,"Live combo step "+punch+" momentum "+boxer.Momentum))yield break;
            }
            if(!Check(g.Audio.LastMeleeClip==g.Audio.Cue("punch"),"A finisher plays the fist impact"))yield break;
            g.Settings.opponent=OpponentChoice.Swordsman;
            g.StartDuel(Side.Elmin,true);
            if(!Orbit(g,Side.Elmin,Line.Left,1,.87f,Line.Left))yield break;
            g.Settings.opponent=OpponentChoice.Knight;
            g.StartDuel(Side.Axeman,true);
            var axe=g.Controlled;opponent=g.Right;
            axe.Model.Pose(axe,false,0);
            bool finite=true;
            foreach(var filter in axe.Model.DisplayWeapon.GetComponentsInChildren<MeshFilter>())
                foreach(Vector3 point in filter.sharedMesh.vertices)
                    finite&=float.IsFinite(point.sqrMagnitude);
            if(!Check(finite,"Axe mesh has finite vertices across both faces"))yield break;
            if(!Check(axe.Model.DisplayWeapon.forward.y>.55f&&axe.Model.GripGap<.001f,"Axe rests at the shoulder and stays in the glove"))yield break;
            if(!Check(axe.Side==Side.Axeman&&opponent.Side==Side.Knight&&axe.Shield>0&&!axe.Bow,"The Axeman starts with an axe and a shield"))yield break;
            opponent.Body.position=opponent.transform.position=axe.Position+Vector3.forward*1.30f;
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Strike=Technique.Horizontal,Yaw=0};
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Yaw=0};
            yield return new WaitForSeconds(.58f);
            if(!Check(opponent.Health<opponent.MaxHealth&&axe.Stats.Hits==1,"The bearded axe cuts once at its own reach"))yield break;
            g.StartDuel(Side.Axeman,true);axe=g.Controlled;opponent=g.Right;
            opponent.Body.position=opponent.transform.position=axe.Position+Vector3.forward*1.30f;
            g.TestLeft=new Intent{Guard=true,Yaw=0};
            yield return new WaitForSeconds(.16f);
            g.TestRight=new Intent{Strike=Technique.Horizontal,Yaw=180};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForSeconds(.40f);
            if(!Check(axe.Health==axe.MaxHealth&&axe.Shield<axe.MaxShield,"The round shield stops a matched cut"))yield break;

            g.StartDuel(Side.Swordsman,true);
            var sword=g.Controlled;opponent=g.Right;
            sword.Model.Pose(sword,false,0);
            var prop=sword.Model.DisplayWeapon;
            Vector3 Palm()=>prop.TransformPoint(Vector3.forward*.055f);
            Vector3 idlePalm=Palm(),last=idlePalm;
            foreach(Line guardLine in System.Enum.GetValues(typeof(Line))){
                var previous=Palm();
                float largestStep=0;
                for(int frame=0;frame<32;frame++){
                    sword.Simulate(new Intent{Guard=true,GuardLine=guardLine,Yaw=0},.01f,g);
                    sword.Model.Pose(sword,false,frame*.01f);
                    largestStep=Mathf.Max(largestStep,Vector3.Distance(last,Palm()));last=Palm();
                }
                if(!Check(Vector3.Distance(previous,last)>.13f&&Vector3.Distance(idlePalm,last)>.15f&&largestStep<.21f&&
                    sword.Model.GripGap<.001f&&prop.localScale==Vector3.one,
                    $"Guard {guardLine} hand travel {Vector3.Distance(previous,last):F3}, max step {largestStep:F3}"))yield break;
            }
            for(int frame=0;frame<28;frame++)sword.Simulate(new Intent{Yaw=0},.01f,g);
            sword.Stance=0;
            sword.Model.Pose(sword,false,0);
            if(!Check(Vector3.Distance(idlePalm,Palm())<.03f,"Hand lowers to carry on guard release"))yield break;
            foreach(Technique move in new[]{Technique.Horizontal,Technique.Reverse,Technique.Vertical,Technique.Rising,Technique.Thrust}){
                float maxGap=0;
                sword.Attack=move;sword.AttackYaw=sword.Yaw;
                for(int frame=0;frame<=30;frame++){
                    sword.AttackTime=DuelRules.Move(sword.Side,move).Duration*frame/30;
                    sword.Model.Pose(sword,false,sword.AttackTime);
                    maxGap=Mathf.Max(maxGap,sword.Model.GripGap);
                }
                sword.Attack=null;sword.AttackTime=0;
                if(!Check(maxGap<.001f,"Swordsman grip through "+move+" gap "+maxGap))yield break;
            }
            if(!Check(sword.Side==Side.Swordsman&&sword.Shield==0&&!sword.Bow,"The Swordsman starts unshielded"))yield break;
            opponent.Body.position=opponent.transform.position=sword.Position+Vector3.forward*1.55f;
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Strike=Technique.Thrust,Yaw=0};
            yield return new WaitForFixedUpdate();
            g.TestLeft=new Intent{Yaw=0};
            yield return new WaitForSeconds(.50f);
            if(!Check(opponent.Health<opponent.MaxHealth&&sword.Stats.Hits==1,"The falchion lunge hits once at reach"))yield break;
            g.StartDuel(Side.Swordsman,true);sword=g.Controlled;opponent=g.Right;
            opponent.Body.position=opponent.transform.position=sword.Position+Vector3.forward*1.26f;
            g.TestLeft=new Intent{Guard=true,Yaw=0};
            yield return new WaitForSeconds(.14f);
            g.TestRight=new Intent{Strike=Technique.Horizontal,Yaw=180};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForSeconds(.38f);
            if(!Check(sword.Health==sword.MaxHealth&&sword.Riposte>0,"The Swordsman parries with the falchion"))yield break;

            g.StartDuel(Side.Crossbowman,true);
            var xbow=g.Controlled;opponent=g.Left;
            if(!Check(xbow.Side==Side.Crossbowman&&opponent.Side==Side.Knight&&xbow.Bow&&xbow.Ammo==g.Settings.bolts,
                "The Crossbowman starts on the right with a full bolt case"))yield break;
            g.TestLeft=new Intent{Yaw=0};g.TestRight=new Intent{Yaw=180,Aim=Vector3.back,Draw=true,AimHeld=true};
            yield return new WaitForSeconds(.08f);
            if(!Check(xbow.Nocking&&xbow.Draw==0,"The Crossbowman lifts a bolt before spanning"))yield break;
            yield return new WaitForSeconds(.50f);
            if(!Check(xbow.Drawing&&xbow.Draw>.15f&&xbow.AimBlend>.82f,"The Crossbowman spans the string in the aim stance"))yield break;
            g.TestRight=new Intent{Yaw=180,Aim=Vector3.back,Release=true};
            yield return new WaitForFixedUpdate();
            g.TestRight=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            if(!Check(xbow.Stats.Fired==1&&xbow.Ammo==g.Settings.bolts-1,"Releasing the crossbow fires one bolt"))yield break;
            yield return new WaitForSeconds(.45f);
            if(!Check(opponent.Health<opponent.MaxHealth&&xbow.Stats.Landed==1,"A bolt from the crossbow wounds through plate"))yield break;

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
                g.Loose(a);
                var embedded=g.FlyingArrow();
                for(int tick=0;tick<22&&a.Stats.Landed==0;tick++)yield return new WaitForFixedUpdate();
                if(!Check(a.Stats.Landed==1&&g.Contact.StartsWith(region.ToString().ToUpperInvariant()),
                    $"Real projectile hits {region}, feedback {g.Contact}"))yield break;
                if(!Check(embedded.Embedded,"Embedded "+region+" has a skeletal anchor"))yield break;
                // FixedUpdate can run more than once before the next visual pose.
                // Bring this sample up to date before measuring bone-local drift.
                embedded.Follow();
                var bone=k.Model.ImpactBone(region,embedded.Position);
                var offset=Quaternion.Inverse(bone.rotation)*(embedded.Visual.position-bone.position);
                k.Hurt(999,k.Position+k.Facing,0,false);
                float drift=0;
                for(int frame=0;frame<=110;frame++){
                    k.Death=.01f*frame;k.Model.Pose(k,false,k.Death);embedded.Follow();
                    drift=Mathf.Max(drift,Vector3.Distance(embedded.Visual.position,bone.position+bone.rotation*offset));
                }
                if(!Check(drift<.002f&&embedded.Visual.position.y<.85f,$"{region} follows fall, drift {drift:F4} m"))yield break;
            }
            bool savedFriendly=g.Settings.friendly,savedView=g.Settings.firstPerson;
            g.Settings.friendly=false;
            foreach(bool playerFalls in new[]{false,true}){
                g.Settings.opponent=playerFalls?OpponentChoice.Crossbowman:OpponentChoice.Knight;
                g.Settings.firstPerson=playerFalls;
                g.StartDuel(playerFalls?Side.Elmin:Side.Archer,true);
                var victim=g.Left;var shooter=g.Right;
                g.TestLeft=new Intent{Yaw=0};g.TestRight=new Intent{Yaw=180};
                yield return new WaitForFixedUpdate();
                victim.Health=1;
                Vector3 centre=victim.Position+Vector3.up*(playerFalls?1.88f:1.44f);
                shooter.Draw=1;shooter.Aim=(centre-shooter.BowOrigin).normalized;
                g.Loose(shooter);
                var fatal=g.FlyingArrow();
                yield return new WaitForSecondsRealtime(2.25f);
                if(!Check(victim.Dead&&fatal.Embedded&&fatal.Visual.position.y<.64f&&g.ReplayAvailable,
                    $"Lethal {shooter.Side} vs {victim.Side}, player falls {playerFalls}, final height {fatal.Visual.position.y:F3}"))yield break;
                var finalPoint=fatal.Visual.position;
                g.Replay();
                float deadline=Time.realtimeSinceStartup+4;
                while(g.Replaying&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!Check(!g.Replaying&&Vector3.Distance(fatal.Visual.position,finalPoint)<.06f,"Replay restores embedded "+shooter.Side+" shot"))yield break;
            }
            g.Settings.friendly=savedFriendly;g.Settings.firstPerson=savedView;
            g.Settings.opponent=OpponentChoice.Default;
            foreach(Side fighter in new[]{Side.Knight,Side.Mercenary,Side.Archer,Side.Axeman,Side.Swordsman,Side.Crossbowman}){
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
                if(g.Arena.Venue is Venue.CastleCourtyard or Venue.AshenRuins){
                    Physics.SyncTransforms();
                    foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
                        Vector3 towerCenter=new Vector3(x*g.Arena.Limit,1,z*g.Arena.Limit);
                        foreach(float angle in new[]{12f,45f,78f}){
                            Vector3 dir=Vector3.Scale(DuelRules.Axis(angle),new Vector3(x,1,z));
                            if(!Check(Physics.SphereCast(towerCenter-dir*4,.36f,dir,out var hit,2f,~0,QueryTriggerInteraction.Ignore)
                                &&hit.collider.name=="Tower masonry"&&hit.distance>.77f&&hit.distance<.88f,
                                $"{g.Arena.Venue} tower {x},{z} blocks fighter at {angle} degrees"))yield break;
                        }
                    }
                    int count=0;
                    foreach(var lamp in g.Arena.Root.GetComponentsInChildren<Light>()){
                        if(lamp.type!=LightType.Point)continue;
                        count++;float power=lamp.intensity;
                        g.Arena.Tick(.14f);g.Arena.Tick(6.7f);
                        if(!Check(lamp.renderMode==LightRenderMode.ForcePixel&&lamp.intensity==power,"Stable "+lamp.name))yield break;
                    }
                    if(!Check(count==9,"Eight wall lamps and one stage light"))yield break;
                }
                float expectedRange=new[]{10f,20f,15f,13f}[stage];
                if(!Check(Mathf.Abs(g.Range-expectedRange)<.001f&&Mathf.Abs(g.Left.Position.z+g.Right.Position.z)<.001f,
                    $"Gauntlet stage {stage+1} centered spawn gap {g.Range:F1} m"))yield break;
                var bard=g.Arena.Bard;
                bard.Pose(0);var start=bard.Hand.position;
                bard.Pose(.15f);float travel=Vector3.Distance(start,bard.Hand.position);
                if(!Check(bard.Root.gameObject.activeInHierarchy&&bard.Root.position.x>g.Arena.Limit-1&&
                    travel>.01f&&travel<.15f&&bard.Root.GetComponentInChildren<SkinnedMeshRenderer>(),
                    $"Bard plays at {g.Arena.Venue}, wrist travel {travel:F3} m"))yield break;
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
            Finish(true);
        }
        private static void Balance(DuelGame g)
        {
            Physics.simulationMode=SimulationMode.Script;
            g.Settings.seconds=55;g.Settings.difficulty=Difficulty.Normal;
            int total=0;
            var args=System.Environment.GetCommandLineArgs();
            bool matrix=System.Array.Exists(args,arg=>arg=="-kva-matrix");
            bool elmin=System.Array.Exists(args,arg=>arg=="-kva-elmin");
            bool lion=System.Array.Exists(args,arg=>arg=="-kva-lion");
            var pairs=new System.Collections.Generic.List<(Side,OpponentChoice)>();
            if(matrix){
                // Round robin of the whole roster, every fighter on both sides of each pairing.
                var roster=new[]{Side.Knight,Side.Lion,Side.Axeman,Side.Mercenary,Side.Huscarl,Side.Swordsman,Side.Elmin,Side.Archer,Side.Crossbowman};
                foreach(var a in roster)foreach(var b in roster)if(a!=b&&(!DuelRules.Ranged(a)||a==Side.Crossbowman&&DuelRules.Ranged(b)))pairs.Add((a,(OpponentChoice)System.Enum.Parse(typeof(OpponentChoice),b.ToString())));
            } else {
                pairs.AddRange(lion?new[]{(Side.Lion,OpponentChoice.Knight),(Side.Lion,OpponentChoice.Archer),
                    (Side.Lion,OpponentChoice.Axeman),(Side.Lion,OpponentChoice.Swordsman),(Side.Lion,OpponentChoice.Mercenary),
                    (Side.Lion,OpponentChoice.Crossbowman),(Side.Lion,OpponentChoice.Elmin)}:elmin?new[]{(Side.Elmin,OpponentChoice.Knight),(Side.Elmin,OpponentChoice.Swordsman),
                    (Side.Elmin,OpponentChoice.Archer),(Side.Elmin,OpponentChoice.Mercenary),(Side.Elmin,OpponentChoice.Axeman),(Side.Elmin,OpponentChoice.Crossbowman)}:
                    new[]{(Side.Knight,OpponentChoice.Archer),(Side.Mercenary,OpponentChoice.Archer),(Side.Knight,OpponentChoice.Mercenary),
                    (Side.Axeman,OpponentChoice.Archer),(Side.Swordsman,OpponentChoice.Knight),(Side.Crossbowman,OpponentChoice.Knight)});
            }
            int trials=matrix?10:12;
            foreach(var pair in pairs){
                int left=0,right=0,draw=0,timeout=0;float duration=0;
                for(int trial=0;trial<trials;trial++){
                    Random.InitState(2048+trial);
                    g.Settings.opponent=pair.Item2;
                    g.Settings.venue=(Venue)(trial%4);
                    g.Settings.distance=new[]{5,15,20}[trial%3];
                    g.StartDuel(pair.Item1);
                    for(int tick=0;tick<5600&&!g.Ended;tick++){
                        g.StepRound(.01f);
                        Physics.Simulate(.01f);
                    }
                    if(!g.Ended){Debug.LogError("Simulation stalled");Finish(false);return;}
                    if(g.Winner==g.Left.Side)left++;else if(g.Winner==g.Right.Side)right++;else draw++;
                    if(g.Clock>=55)timeout++;
                    Debug.Log($"Trial {trial} {g.Left.Side} vs {g.Right.Side} {g.Settings.distance}m {g.Winner} {g.Clock:F1}s, hits {g.Left.Stats.Hits}/{g.Right.Stats.Hits}, arrows {g.Right.Stats.Landed}/{g.Right.Stats.Fired}");
                    duration+=g.Clock;total++;
                }
                Debug.Log($"Balance {pair.Item1} vs {pair.Item2} wins {left}/{right} draws {draw} timeouts {timeout} mean {duration/trials:F1}s");
            }
            Debug.Log($"Completed {total} balance matches");
            Finish(true);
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
            Finish(false);return false;
        }
    }
}
