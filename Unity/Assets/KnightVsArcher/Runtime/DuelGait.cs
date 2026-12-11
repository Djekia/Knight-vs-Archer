
using UnityEngine;

namespace KnightVsArcher
{
    public readonly struct DuelGait
    {
        public readonly Vector3 Direction;
        public readonly float Motion, Run, Pelvis, Lean, Twist, Phase, Air, Landing;
        private readonly float distance, stance, asymmetry, brace, tuck;

        private DuelGait(Vector3 direction,float speed,Fighter f)
        {
            Direction=direction;
            Motion=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.095f,2.1f,speed));
            Run=Mathf.InverseLerp(2.85f,6.05f,speed);
            Phase=f.StepCycle;
            Air=f.Grounded?0:Mathf.SmoothStep(.32f,1,Mathf.Clamp01(.64f+f.AirVelocity*.11f));
            Landing=Mathf.SmoothStep(0,1,f.Land);
            distance=CycleLength(speed);
            stance=Mathf.Lerp(.60f,.435f,Run);
            asymmetry=Mathf.Cos(Phase);
            float strideCompression=(.022f+.061f*Run)*Motion;
            Pelvis=-(f.Grounded?strideCompression*(.46f+.54f*Mathf.Cos(2*Phase))+.126f*Landing:.043f*Air);
            tuck=f.Roll&&f.DodgeLeft>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(f.DodgeAge/.43f)):0;
            brace=(1-Motion)*(1-Air)*(.48f+.48f*f.GuardBlend);
            Pelvis-=brace*.042f+tuck*.13f;
            Lean=tuck*36+Motion*Mathf.Lerp(3,16,Run)*Mathf.Clamp(direction.z,-.52f,1)+Landing*14+Air*5;
            Twist=Mathf.Sin(Phase)*Motion*Mathf.Lerp(3.3f,7.2f,Run);
        }
        public static float CycleLength(float speed)=>Mathf.Lerp(1.11f,2.76f,Mathf.InverseLerp(1.4f,6.2f,speed));
        public static DuelGait Sample(Fighter f,Transform facing)
        {
            var local=facing.InverseTransformDirection(f.Motion);
            return new DuelGait(local.sqrMagnitude>.01f?local.normalized:Vector3.forward,local.magnitude,f);
        }
        public Vector3 Foot(int i)
        {
            float side=i*2-1;
            float t=Mathf.Repeat(Phase/(Mathf.PI*2)+i*.5f,1);
            float swing=Mathf.InverseLerp(stance,1,t);
            float contactOffset=t<stance?(stance*.5f-t)*distance:
                Mathf.Lerp(-distance*stance*.5f,distance*stance*.5f,Mathf.SmoothStep(0,1,swing));
            float height=Mathf.Sin(swing*Mathf.PI)*Mathf.Lerp(.109f,.34f,Run)*Motion;
            var foot=new Vector3(side*(.149f+Mathf.Abs(Direction.x)*.047f),.106f+height,0)+Direction*(contactOffset*Motion);
            foot.x+=side*brace*.052f;
            foot.z-=side*brace*.17f;
            foot.z+=Air*(i==0?.31f:-.24f);
            foot.y+=Air*(i==0?.323f:.242f);
            return Vector3.Lerp(foot,new Vector3(side*.15f,.51f,-.22f),tuck);
        }
        public float FootPitch(int i)
        {
            float t=Mathf.Repeat(Phase/(Mathf.PI*2)+i*.5f,1);
            float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(stance*.7f,stance,t));
            float swing=Mathf.InverseLerp(stance,1,t);
            return Motion*(t<stance?push*Mathf.Lerp(-9,-15,Run):
                Mathf.Lerp(-17,10,Mathf.SmoothStep(0,1,swing))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,1,swing))))-Air*18;
        }
        public Vector3 FreeHand(int i)
        {
            float s=i*2-1;
            return new Vector3(s*.338f,1.157f+Motion*Run*.13f+Air*.115f,
                -s*asymmetry*Motion*Mathf.Lerp(.13f,.28f,Run)+Air*.08f);
        }
        public static void Solve(Vector3 start,Vector3 target,Vector3 pole,float upper,float lower,out Vector3 hinge,out Vector3 end)
        {
            Vector3 delta=target-start;
            Vector3 axis=delta.sqrMagnitude>.00001f?delta.normalized:Vector3.down;
            float length=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.008f,upper+lower-.004f);
            Vector3 bend=Vector3.ProjectOnPlane(pole,axis);
            if(bend.sqrMagnitude<.001f)
                bend=Vector3.ProjectOnPlane(Mathf.Abs(axis.x)>.86f?Vector3.up:Vector3.right,axis);
            bend.Normalize();
            float together=(upper*upper-lower*lower+length*length)/(2*length);
            float away=Mathf.Sqrt(Mathf.Max(.00001f,upper*upper-together*together));
            end=start+axis*length;
            hinge=start+axis*together+bend*away;
        }
    }
}
