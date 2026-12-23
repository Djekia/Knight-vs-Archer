
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelBrain
    {
        private float reconsider, flankUntil, guardUntil, drawsSince, strength;
        private int seenSwing;
        private float readAt=float.PositiveInfinity;
        private float flank=1;
        private Vector3 noise;
        private Intent last;
        // Keep a raised guard until the incoming swing resolves instead of dropping it mid-cut.
        private static float Hold(DuelGame g,Fighter e,float fallback)
        {
            if(!(e.Attack is Technique move)||e.AttackSpent)return g.Clock+fallback;
            float left=DuelRules.Move(e.Side,move).Duration-e.AttackTime+.07f;
            return g.Clock+Mathf.Clamp(left,fallback,.78f);
        }
        public Intent Choose(DuelGame game,Fighter u,Fighter e,bool stationary)
        {
            var scale=(int)game.Rules.difficulty;
            // The raised weapon shows the coming line during the wind-up. Give the
            // defender one reaction beat inside that window instead of its next turn.
            if(e.Attack is Technique winding&&!e.AttackSpent&&e.AttackTime<DuelRules.Move(e.Side,winding).Wind&&seenSwing!=e.Swings){
                seenSwing=e.Swings;
                readAt=game.Clock+DuelRules.Reaction[scale]*Random.Range(.55f,.95f);
            }
            bool due=game.Clock>=readAt;
            if(game.Clock<reconsider&&!due){
                var cached=last;cached.Strike=null;cached.Dodge=false;cached.Swap=false;cached.Release=false;return cached;
            }
            readAt=float.PositiveInfinity;
            reconsider=game.Clock+DuelRules.Reaction[scale]*Random.Range(.74f,1.29f);
            if(game.Clock>flankUntil){flankUntil=game.Clock+Random.Range(1.4f,3.7f);flank=Random.value<.52f?-flank:flank;}
            Vector3 delta=DuelRules.Flat(e.Position-u.Position), line=delta.normalized,lateral=Vector3.Cross(Vector3.up,line)*flank;
            float distance=delta.magnitude, yaw=DuelRules.Yaw(line), angle=Mathf.Abs(Mathf.DeltaAngle(yaw,u.Yaw));
            var intent=new Intent{Yaw=yaw};
            if(stationary){u.TacticalState="Practice target";return last=intent;}
            bool aware=Random.value>DuelRules.Mistake[scale], low=u.Energy<19;
            bool threatening=e.Attack.HasValue&&!e.AttackSpent&&e.AttackTime>.05f;
            if(u.Side==Side.Elmin){
                bool close=distance<1.14f;
                intent.Move=line*(low&&distance<2?-1:close?.15f:1)+lateral*(close?.25f:.12f);
                intent.Sprint=!low&&distance>1.6f&&distance<13&&u.Energy>31;
                if(aware&&threatening&&distance<2.2f&&u.Energy>16)guardUntil=Hold(game,e,.29f);
                intent.Guard=game.Clock<guardUntil&&distance<2.2f&&u.Energy>16;
                if(!intent.Guard&&angle<30&&!u.Attack.HasValue&&!low){
                    if(close)intent.Strike=u.Riposte>0?Technique.Counter:e.Guard?Technique.Bash:
                        u.Momentum>=2?Technique.Rising:u.Momentum==1?Technique.Reverse:Technique.Quick;
                    else if(distance<1.85f&&u.Energy>30)intent.Strike=Technique.Running;
                }
                u.TacticalState=intent.Guard?"Cover":low?"Reset":close?"Inside":"Close distance";
            }
            else if(DuelRules.Shielded(u.Side)) Knight(game,u,e,ref intent,line,lateral,distance,angle,aware,low,threatening);
            else if(DuelRules.Ranged(u.Side)) Archer(game,u,e,ref intent,line,lateral,distance,angle,aware,low,threatening,scale);
            else Mercenary(game,u,e,ref intent,line,lateral,distance,angle,aware,low,threatening);
            float read=u.Side switch {Side.Mercenary=>.65f,Side.Huscarl=>.55f,Side.Swordsman=>.60f,Side.Axeman=>.50f,_=>.48f};
            if(intent.Guard&&aware&&e.Attack is Technique incoming&&Random.value<read+.14f*scale)
                intent.GuardLine=DuelRules.Direction(incoming);
            else intent.GuardLine=u.GuardLine;
            if(intent.Strike==Technique.Horizontal&&u.Riposte<=0)
                intent.Strike=DuelRules.Cut((Line)Random.Range(0,4));
            intent.Move=Contain(intent.Move,u.Position,game.Arena.Limit);
            if(DuelRules.Ranged(u.Side)&&u.Bow&&distance<2.55f&&intent.Move.sqrMagnitude<.22f)
                intent.Move=Contain(-lateral-DuelRules.Flat(u.Position).normalized*.71f,u.Position,game.Arena.Limit);
            Vector3 eye=u.Position+Vector3.up*1.15f;
            if(game.WorldCast(eye,delta,.08f,out float obstruction)&&obstruction<distance){
                intent.Strike=null;intent.Release=false;intent.Draw=false;
                intent.Move=(lateral+line*.49f).normalized;
                u.TacticalState="Find opening";
            }
            if(game.WorldCast(eye,intent.Move*1.46f,.38f,out _)){
                Vector3 turn=Vector3.Cross(Vector3.up,intent.Move).normalized*flank;
                if(game.WorldCast(eye,turn*1.25f,.36f,out _))turn=-turn;
                intent.Move=turn;
            }
            return last=intent;
        }

        private void Knight(DuelGame g,Fighter u,Fighter e,ref Intent i,Vector3 line,Vector3 side,float range,float angle,bool aware,bool low,bool danger)
        {
            // Every threshold scales with the weapon's reach so the shield fighters share one brain.
            float reach=DuelRules.Move(u.Side,Technique.Horizontal).Reach,k=reach/1.79f;
            float threat=DuelRules.Move(e.Side,Technique.Horizontal).Reach;
            var prediction=aware?g.ProjectileThreat(u):Vector2.zero;
            if(prediction.x>0&&prediction.y>.66f&&u.Energy>9&&u.Shield>0)guardUntil=g.Clock+.14f+prediction.x;
            if(aware&&danger&&range<threat+.42f&&u.Shield>0&&u.Energy>10)guardUntil=Hold(g,e,.29f);
            if(prediction.x>.125f&&(u.Shield<=0||prediction.y<.66f)&&u.Energy>24){
                i.Dodge=true;i.Move=side;u.TacticalState="Evade arrow";return;
            }
            if(g.Clock<guardUntil&&u.Shield>0&&u.Energy>7&&!(u.Riposte>0&&range<1.93f*k&&!danger)){
                i.Guard=true;i.Move=line*.64f+side*.22f;u.TacticalState="Shield up";return;
            }
            if(range<2.26f*k&&!low) {
                i.Move=line*(range>1.17f?1:.13f)+side*.15f;
                if(angle<30&&!u.Attack.HasValue&&range<reach){
                    if(u.Riposte>0)i.Strike=Technique.Counter;
                    else if(e.Side==Side.Elmin&&range<1.17f&&u.Shield>0&&u.Energy>26&&aware)
                        i.Strike=e.Momentum>0?Technique.Bash:Technique.Quick;
                    else if(range<1.24f*k&&e.Guard&&u.Shield>0&&u.Energy>25)i.Strike=Technique.Bash;
                    else if(e.Guard||e.Stagger>0&&u.Energy>35)i.Strike=Technique.Heavy;
                    else if(range>1.55f*k)i.Strike=Technique.Thrust;
                    else i.Strike=new[]{Technique.Horizontal,Technique.Horizontal,Technique.Vertical,Technique.Diagonal,Technique.Quick}[Random.Range(0,5)];
                } else if(angle<28&&range<2.14f*k&&DuelRules.Ranged(e.Side)&&!u.Attack.HasValue&&u.Energy>24){
                    i.Strike=Technique.Running;i.Sprint=true;
                }
                u.TacticalState=i.Strike.HasValue?"Strike":"Pressure";
                return;
            }
            i.Move=(line*range+e.Velocity*Mathf.Min(1.08f,range*.15f)).normalized*(low&&range<2.6f?-.52f:1);
            if(range>6&&e.Drawing)i.Move+=side*.16f;
            i.Sprint=!low&&u.Energy>(DuelRules.Ranged(e.Side)?23:35)&&range>2.20f&&range<(e.Drawing?10.5f:14f);
            u.TacticalState=low?"Recover stamina":i.Sprint?"Close the gap":"Advance";
        }

        private void Mercenary(DuelGame g,Fighter u,Fighter e,ref Intent i,Vector3 line,Vector3 side,float range,float angle,bool aware,bool low,bool danger)
        {
            // The unshielded duelists share one brain, scaled to the weapon's reach.
            float reach=DuelRules.Move(u.Side,Technique.Horizontal).Reach,k=reach/2.0f;
            Vector2 shot=aware?g.ProjectileThreat(u):Vector2.zero;
            if(shot.x>.105f&&u.Energy>24&&!u.Attack.HasValue){
                i.Dodge=true;i.Move=side*.93f+line*.30f;u.TacticalState="Slip the shot";return;
            }
            if(aware&&danger&&range<reach+.18f&&u.Energy>13)guardUntil=Hold(g,e,.29f);
            if(g.Clock<guardUntil&&u.Energy>12&&u.Riposte<=0){
                i.Guard=true;i.Move=-line*.33f+side*.36f;u.TacticalState="Cross-shaft guard";return;
            }
            if(DuelRules.Ranged(e.Side)&&range>1.44f*k&&range<2.28f*k&&angle<33&&!low&&!u.Attack.HasValue){
                i.Move=line;i.Sprint=true;
                i.Strike=range>1.84f*k?Technique.Running:Technique.Thrust;
                u.TacticalState="Press forward";return;
            }
            if(DuelRules.Shielded(e.Side)&&range>reach+.14f&&range<reach+.85f&&angle<28&&!low&&Vector3.Dot(e.Velocity,line)<-2){
                i.Move=line*.42f;i.Strike=Technique.Thrust;u.TacticalState="Intercept";return;
            }
            if(range>2.14f*k){
                i.Move=(line+side*(DuelRules.Ranged(e.Side)&&range<12?.42f:.25f)).normalized;
                i.Sprint=!low&&u.Energy>37&&range>2.5f&&(DuelRules.Ranged(e.Side)||range>4.5f)&&range<14;
                u.TacticalState=i.Sprint?"Close the gap":"Find reach";return;
            }
            i.Move=line*(range>1.86f*k?.78f:range<1.34f*k?-.22f:.14f)+side*.23f;
            if(!low&&angle<31&&!u.Attack.HasValue){
                if(u.Riposte>0&&range<2.00f*k)i.Strike=Technique.Counter;
                else if(range<1.45f*k)i.Strike=e.Guard?Technique.Bash:Technique.Quick;
                else if(range>1.58f*k)i.Strike=Technique.Thrust;
                else if(e.Guard&&u.Energy>47)i.Strike=Technique.Heavy;
                else i.Strike=Random.value<.58f?Technique.Horizontal:Technique.Diagonal;
            }
            u.TacticalState=i.Strike.HasValue?DuelRules.Move(u.Side,i.Strike.Value).Name:"Keep reach";
        }
        private void Archer(DuelGame g,Fighter u,Fighter e,ref Intent i,Vector3 line,Vector3 side,float range,float angle,bool aware,bool low,bool danger,int level)
        {
            bool crossbow=u.Side==Side.Crossbowman;
            float threat=DuelRules.Move(e.Side,Technique.Horizontal).Reach;
            float clinch=threat+.46f;
            if(u.Bow&&(range<clinch||u.Ammo<=0))i.Swap=true;
            if(!u.Bow&&u.Ammo>0&&range>4.55f)i.Swap=true;
            if(!u.Bow||i.Swap&&range<clinch) {
                if(aware&&danger&&range<threat+.36f&&u.Energy>16){
                    i.Move=-line*.82f+side*.53f;i.Dodge=range>1.24f;i.Guard=!i.Dodge;
                    u.TacticalState="Defend";return;
                }
                bool retreat=u.Ammo>0&&u.Energy>24&&(range>1.38f||danger)&&u.Riposte<=0;
                i.Move=line*(retreat?-1:range>1.21f?.83f:.16f)+side*(retreat?.48f:.13f);
                i.Sprint=retreat&&!low&&range>1.8f;
                if(range<1.72f&&!low&&!u.Attack.HasValue&&angle<37) i.Strike=u.Riposte>0?Technique.Counter:range>1.38f?Technique.Thrust:Technique.Quick;
                u.TacticalState=i.Strike.HasValue?"Draw steel":retreat?"Break contact":"Engage";return;
            }
            i.Move=line*(range<7.8f?-1:range>17?.65f:-.1f)+side*(range<8?.56f:.71f);
            if(Contain(i.Move,u.Position,g.Arena.Limit).sqrMagnitude<.27f)i.Move=-side-DuelRules.Flat(u.Position).normalized*.77f;
            bool legs=e.GuardBlend>.58f&&aware&&range<16&&e.Energy>8;
            if(!u.Drawing){
                float error=DuelRules.Error[level];
                noise=new Vector3(Random.Range(-error,error),Random.Range(-error,error)*.70f,Random.Range(-error,error));
                drawsSince=g.Clock;
                strength=range<5?.51f:range<10?.77f:.97f;
            }
            i.Draw=range>2.55f&&!i.Swap&&u.Ammo>0&&(range>4.6f||!danger);
            Vector3 delta=e.Position+Vector3.up*(legs?.55f:1.40f)-u.BowOrigin;
            float draw=Mathf.Max(u.Draw,strength);
            float speed=crossbow?DuelRules.BoltSpeed(draw):DuelRules.Speed(draw), t=delta.magnitude/speed;
            Vector3 v=e.Velocity*Mathf.Lerp(.54f,.94f,level/3f);
            float gravity=4.905f*DuelRules.GravityScale(u.Side), drag=DuelRules.Drag(u.Side)*.5f;
            for(int j=0;j<3;j++) t=(delta+v*t+Vector3.up*gravity*t*t).magnitude/(speed*(1-drag*t));
            i.Aim=(delta+v*t+Vector3.up*gravity*t*t+noise*(t*speed)).normalized;
            if(u.Drawing&&u.Draw>=strength&&(!e.Guard||legs||g.Clock-drawsSince>1.5f)&&angle<22){i.Draw=false;i.Release=true;}
            u.TacticalState=i.Release?crossbow?"Loose bolt":"Loose arrow":legs?"Aim low":u.Drawing?crossbow?"Span crossbow":"Draw bow":"Find an angle";
        }
        private static Vector3 Contain(Vector3 move,Vector3 where,float bound)
        {
            float rim=bound-2.2f;
            if(Mathf.Abs(where.x)>rim&&where.x*move.x>0)move.x*=.05f;
            if(Mathf.Abs(where.z)>rim&&where.z*move.z>0)move.z*=.05f;
            return Vector3.ClampMagnitude(move,1);
        }
    }
}
