
using UnityEngine;

namespace KnightVsArcher
{
    public readonly struct DuelGait
    {
        public readonly Vector3 Direction;
        public readonly float Motion, Run, Pelvis, Lean, Twist, Phase, Air, Landing, Sway, Roll;
        private readonly float distance, stance, asymmetry, brace, tuck, lift, step;

        private DuelGait(Vector3 direction,float speed,Fighter f)
        {
            Direction=direction;
            Motion=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,1.22f,speed));
            Run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,5.8f,speed));
            Phase=f.StepCycle;
            lift=Mathf.InverseLerp(-4.6f,4.6f,f.AirVelocity);
            Air=f.Grounded?0:Mathf.Sin(lift*Mathf.PI)*.88f+.12f;
            Landing=Mathf.SmoothStep(0,1,f.Land);
            distance=CycleLength(speed,direction.x);
            stance=Mathf.Lerp(.61f,.365f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.55f,4.65f,speed)));
            step=0;
            if(f.Attack is Technique move){
                var strike=DuelRules.Move(f.Side,move);
                step=Mathf.SmoothStep(0,1,f.AttackTime/(strike.Wind+strike.Active*.45f))*
                    (1-Mathf.SmoothStep(0,1,(f.AttackTime-strike.Wind-strike.Active)/strike.Recovery))*(1-Air)*(1-Motion);
            }
            // At left heel strike the right hand leads. Shift mass onto the
            // supporting foot through mid-stance, then lift through toe-off.
            float grounded=Motion*(1-Air);
            asymmetry=Mathf.Cos(Phase+.08f)*Mathf.Lerp(1,.58f,Mathf.Abs(direction.x));
            float support=Mathf.Cos(Phase-Mathf.PI*stance*.78f);
            Sway=-support*grounded*Mathf.Lerp(.038f,.015f,Run);
            Roll=-support*grounded*Mathf.Lerp(3.6f,2.1f,Run);
            float load=.5f+.5f*Mathf.Cos(2*Phase-Mathf.Lerp(.54f,1.68f,Run));
            Pelvis=-(f.Grounded?(.026f+(.037f+.042f*Run)*load)*Motion+.126f*Landing:.043f*Air);
            tuck=f.Roll&&f.DodgeLeft>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(f.DodgeAge/.43f)):0;
            brace=(1-Motion)*(1-Air)*(.48f+.48f*f.GuardBlend);
            Pelvis-=brace*.042f+tuck*.13f+step*.048f;
            Lean=tuck*36+Motion*Mathf.Lerp(3,16,Run)*Mathf.Clamp(direction.z,-.52f,1)+Landing*14+Air*5;
            Twist=-asymmetry*grounded*Mathf.Lerp(8,14,Run)*direction.z;
        }
        public static float CycleLength(float speed,float lateral=0)
        {
            // One full left-to-left stride. Shorter lateral strides keep knees apart.
            float length=speed<1.6f?Mathf.Lerp(.68f,1.46f,speed/1.6f):
                speed<3.5f?Mathf.Lerp(1.46f,2.04f,(speed-1.6f)/1.9f):Mathf.Lerp(2.04f,2.94f,(speed-3.5f)/3.1f);
            return length*Mathf.Lerp(1,.79f,Mathf.Abs(lateral));
        }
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
            float half=distance*stance*.5f;
            // Match ground speed throughout stance. Fold the heel early in
            // recovery, pass under the hip, then decelerate into the next plant.
            float pass=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.94f,swing));
            float contactOffset=t<stance?(stance*.5f-t)*distance:Mathf.Lerp(-half,half,pass);
            float peak=Mathf.Lerp(.48f,.32f,Run);
            float height=swing<peak?Mathf.SmoothStep(0,1,swing/peak):
                1-Mathf.SmoothStep(0,1,(swing-peak)/(1-peak));
            float rise=height*Mathf.Lerp(.105f,.355f,Run)*Motion;
            float sideTravel=Mathf.Abs(Direction.x)*Motion;
            var foot=new Vector3(side*(.116f+sideTravel*.12f),.106f+rise,0)
                +Direction*(contactOffset*Motion);
            foot.x+=side*brace*.052f;
            foot.z-=side*brace*.17f;
            // Keep the feet on their own side on a lateral step.
            foot.x=side*Mathf.Max(.072f,foot.x*side);
            foot.z-=side*(.092f*Mathf.Abs(Direction.x)*Motion+.138f*step);
            foot.z+=Air*(i==0?.22f+.10f*lift:-.21f);
            foot.y+=Air*(i==0?.26f+.12f*lift:.21f)+(i==0?.052f:0)*Mathf.Sin(step*Mathf.PI);
            foot.y=Mathf.Lerp(foot.y,.106f+Air*(i==0?.34f:.22f),Air);
            return Vector3.Lerp(foot,new Vector3(side*.15f,.51f,-.22f),tuck);
        }
        public float FootPitch(int i)
        {
            float t=Mathf.Repeat(Phase/(Mathf.PI*2)+i*.5f,1);
            float toe=Mathf.Lerp(13,29,Run),heel=-Mathf.Lerp(11,5,Run);
            float pitch;
            if(t<stance){
                float loaded=t/stance;
                pitch=heel*(1-Mathf.SmoothStep(0,1,loaded/.24f))+toe*Mathf.SmoothStep(0,1,(loaded-.70f)/.30f);
            }else{
                float swing=(t-stance)/(1-stance);
                float fold=toe+Mathf.Lerp(6,23,Run);
                pitch=swing<.27f?Mathf.SmoothStep(toe,fold,swing/.27f):
                    Mathf.SmoothStep(fold,heel,(swing-.27f)/.67f);
            }
            return Motion*Direction.z*(1-Air)*pitch+Air*21;
        }
        public Vector3 FreeHand(int i)
        {
            float side=i*2-1;
            float swing=side*asymmetry*Motion*Direction.z;
            float elbow=Mathf.Max(0,swing)*.112f+Run*Motion*.087f;
            return new Vector3(side*(.337f-.035f*Run)+Sway,1.115f+elbow+Air*.125f+Pelvis*.6f,
                .105f+swing*Mathf.Lerp(.18f,.34f,Run)+Air*.08f);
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
