
using UnityEngine;

namespace KnightVsArcher
{
    public readonly struct PollaxePose
    {
        public const float ButtLength=.784f;
        public const float SpikeLength=1.201f;
        public const float GripSpacing=.34f;
        public readonly Vector3 Grip,Axis;
        public readonly Quaternion Rotation;
        private PollaxePose(Vector3 grip,Vector3 axis,Vector3 roll)
        {
            Grip=grip;Axis=axis.normalized;
            Rotation=Quaternion.LookRotation(Axis,roll);
        }

        public static PollaxePose Sample(Fighter f,float time)
        {
            var facing=DuelRules.Axis(f.Attack.HasValue?f.AttackYaw:f.Yaw);
            var right=Vector3.Cross(Vector3.up,facing)*f.Model.GripHandSign;
            float moving=Mathf.Clamp01(f.Motion.magnitude*.166f);
            float brace=f.GuardBlend;
            var idle=f.Position+right*.19f+facing*Mathf.Lerp(.26f,.37f,brace)+Vector3.up*(1.115f+brace*.11f);
            idle+=facing*Mathf.Sin(f.StepCycle)*moving*.032f*(1-brace);
            var idleAxis=(-right*Mathf.Lerp(.61f,.90f,brace)+facing*Mathf.Lerp(.24f,.16f,brace)+
                          Vector3.up*Mathf.Lerp(.79f-moving*.31f,.34f,brace)).normalized;
            idle+=brace*(f.GuardLine switch {Line.Up=>Vector3.up*.21f,Line.Down=>Vector3.down*.22f,
                Line.Right=>right*.16f,_=>-right*.10f});
            var idleRoll=Vector3.Lerp(facing,Vector3.up,brace);
            if(f.Stance>.001f&&brace<.999f){
                // Resting stance: lean the pollaxe toward the selected cut line. It stays
                // in the base pose so the wind-up blend starts from the held weapon.
                f.StanceBlend(out var hold,out var point);
                float k=f.Stance*(1-brace);
                Vector3 aim=point-hold;
                idle=Vector3.Lerp(idle,hold,k);
                if(aim.sqrMagnitude>.0001f){
                    idleAxis=Vector3.Slerp(idleAxis,aim.normalized,k);
                    idleRoll=Vector3.Slerp(idleRoll,Mathf.Abs(Vector3.Dot(idleAxis,Vector3.up))>.87f?facing:Vector3.up,k);
                }
            }
            if(!(f.Attack is Technique style))return new PollaxePose(idle,idleAxis,idleRoll);
            Strike attack=DuelRules.Move(f.Side,style);
            float phase=Mathf.Clamp01((time-attack.Wind)/attack.Active);
            bool windup=time<attack.Wind;
            Line line=DuelRules.Direction(style);
            var cue=DuelRules.Windup(line);
            // Hold the pollaxe toward the guard line first, then settle into the swing start.
            float settle=windup?Mathf.SmoothStep(0,1,(time-attack.Wind*.74f)/(attack.Wind*.26f)):1;
            float blend=windup?Mathf.SmoothStep(0,1,time/(attack.Wind*.42f))
                :1-Mathf.SmoothStep(0,1,(time-attack.Wind-attack.Active)/attack.Recovery);
            float sweepPhase=attack.Poke?phase:Mathf.SmoothStep(0,1,phase);
            float angle=windup?Mathf.Lerp(cue.Angle,attack.StartAngle,settle):Mathf.Lerp(attack.StartAngle,attack.EndAngle,sweepPhase);
            float height=windup?Mathf.Lerp(cue.Height,attack.StartY,settle):Mathf.Lerp(attack.StartY,attack.EndY,sweepPhase);
            float activeReach=attack.Poke?.29f:style==Technique.Running?.57f:.48f;
            float reach=windup?Mathf.Lerp(line==Line.Up?.46f:.50f,activeReach,settle)
                :attack.Poke?Mathf.Lerp(.29f,.68f,Mathf.Sin(phase*Mathf.PI*.84f)):activeReach;
            float tipReach=windup?Mathf.Lerp(line switch {Line.Up=>1.42f,Line.Down=>1.34f,_=>1.70f},attack.Reach,settle):attack.Reach;
            Vector3 sweep=DuelRules.Axis(f.AttackYaw+angle);
            float heldHeight=Mathf.Clamp(1.04f+(height-1.19f)*.35f,.87f,1.45f);
            Vector3 hand=f.Position+right*(attack.Poke?.17f:.15f)+sweep*reach+Vector3.up*heldHeight;
            Vector3 tip=f.Position+sweep*tipReach+Vector3.up*height;
            Vector3 axis=(tip-hand).normalized;
            if(style==Technique.Bash)axis=-axis;
            Vector3 animated=Vector3.Slerp(idleAxis,axis,blend);
            var up=Vector3.Slerp(idleRoll,Mathf.Abs(Vector3.Dot(animated,Vector3.up))>.87f?facing:Vector3.up,blend);
            return new PollaxePose(Vector3.Lerp(idle,hand,blend),animated,up);
        }

        public void Edge(Technique? style,out Vector3 near,out Vector3 far)
        {
            if(style==Technique.Bash){
                near=Grip-Axis*.54f;far=Grip-Axis*ButtLength;
            } else if(style is Technique.Thrust or Technique.Counter){
                near=Grip+Axis*.42f;far=Grip+Axis*SpikeLength;
            } else {
                var edge=Rotation*Vector3.right*.096f;
                near=Grip+Axis*.36f+edge;
                far=Grip+Axis*1.020f+edge;
            }
        }
    }
}
