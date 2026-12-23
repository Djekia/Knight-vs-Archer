using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    internal static class Boxing
    {
        private static Material[] kit;
        internal static void Dress(Renderer skin)
        {
            if(kit==null){
                var body=Resources.Load<Texture2D>("Characters/ElminBody");
                var face=Resources.Load<Texture2D>("Characters/ElminFace");
                kit=skin.sharedMaterials;
                for(int i=0;i<kit.Length;i++){
                    string name=kit[i].name;
                    var m=Material(name,Color.white,0,.24f);
                    if(name.StartsWith("mat_"))m.mainTexture=body;
                    else if(name.Contains("Portrait"))m.mainTexture=face;
                    else m.color=Hex(name.Contains("Nail bed")?0xc8937bu:name.Contains("Knuckles")?0xab7255u:name.Contains("Reflective")?0x878a90u:0x19191du);
                    kit[i]=m;
                }
            }
            skin.sharedMaterials=kit;
        }
        internal static int Lead(Technique move)=>move is Technique.Horizontal or Technique.Quick or Technique.Diagonal or Technique.Counter?-1:1;

        // One curve for the wrist solver, replay and swept contact. Local +Z is forward.
        internal static Vector3 Hand(Fighter f,int side,float time,float bob)
        {
            var rest=new Vector3(side*.23f,1.49f+bob,side<0?.45f:.36f);
            Vector4 w=f.GuardPose;
            var guard=new Vector3(side*.115f+(w.z-w.x)*.135f,1.65f+.135f*w.y-.30f*w.w+bob,.36f);
            rest=Vector3.Lerp(rest,guard,f.GuardBlend);
            if(f.Stance>.001f&&f.GuardBlend<.999f){
                // Resting stance: lead fist drawn to the selected cut line.
                Vector4 weights=f.ReadyPose;
                float k=f.Stance*(1-f.GuardBlend);
                Vector3 goal=rest;
                if(side<0)
                    goal+=weights.x*(new Vector3(-.50f,1.44f,.30f)-rest)+weights.w*(new Vector3(-.24f,1.08f,.42f)-rest);
                else
                    goal+=weights.z*(new Vector3(.50f,1.44f,.30f)-rest)+weights.y*(new Vector3(0,1.92f,.30f)-rest)+weights.w*(new Vector3(.24f,1.08f,.42f)-rest);
                rest=Vector3.Lerp(rest,goal,k);
            }
            if(f.Attack is not Technique move)return rest;
            var a=DuelRules.Move(Side.Elmin,move);
            float t=Mathf.Clamp01((time-a.Wind)/a.Active);
            float recover=Mathf.SmoothStep(0,1,(time-a.Wind-a.Active)/a.Recovery);
            if(move!=Technique.Bash && side!=Lead(move))
                return Vector3.Lerp(rest,new Vector3(.17f*side,1.69f,.32f),Mathf.SmoothStep(0,1,time/a.Wind)*(1-recover));
            if(time<a.Wind){
                // Wind the striking fist toward the guard line, then settle into the punch start.
                Line line=DuelRules.Direction(move);
                var cue=DuelRules.Windup(line);
                float cueReach=line switch {Line.Up=>.36f,Line.Down=>.62f,_=>.74f};
                float cueHeight=line switch {Line.Up=>2.04f,Line.Down=>.90f,_=>1.44f};
                Vector3 hold=DuelRules.Axis(cue.Angle)*cueReach+Vector3.up*cueHeight;
                if(move==Technique.Bash)hold.x=side*.145f;
                Vector3 start=DuelRules.Axis(a.StartAngle)*(a.Poke?.45f:.52f)+Vector3.up*a.StartY;
                if(move==Technique.Bash)start.x=side*.145f;
                float settle=Mathf.SmoothStep(0,1,(time-a.Wind*.74f)/(a.Wind*.26f));
                float rise=Mathf.SmoothStep(0,1,time/(a.Wind*.42f));
                return Vector3.Lerp(rest,Vector3.Lerp(hold,start,settle),rise);
            }
            float prep=Mathf.SmoothStep(0,1,time/a.Wind);
            float angle=Mathf.Lerp(a.StartAngle,a.EndAngle,Mathf.SmoothStep(0,1,t));
            float reach=Mathf.Lerp(a.Poke?.45f:.52f,a.Reach,Mathf.Sin(t*Mathf.PI*.88f));
            var target=DuelRules.Axis(angle)*reach+Vector3.up*Mathf.Lerp(a.StartY,a.EndY,t);
            if(move==Technique.Bash)target.x=side*.145f;
            return Vector3.Lerp(rest,target,prep*(1-recover));
        }

        internal static void Body(Fighter f,ref float twist,ref float drive,ref float bank)
        {
            twist=10;drive=6;bank=0;
            if(f.Attack is not Technique move)return;
            var a=DuelRules.Move(f.Side,move);
            float wind=Mathf.SmoothStep(0,1,f.AttackTime/a.Wind);
            float snap=Mathf.SmoothStep(0,1,(f.AttackTime-a.Wind)/(.67f*a.Active));
            float load=wind*(1-Mathf.SmoothStep(0,1,(f.AttackTime-a.Wind-a.Active)/a.Recovery));
            float side=move==Technique.Bash?0:Lead(move);
            twist=Mathf.Lerp(10,side*Mathf.Lerp(move==Technique.Heavy?34:17,-29,snap),load);
            drive+=load*(move==Technique.Rising?Mathf.Lerp(14,-7,snap):Mathf.Lerp(-5,12,snap));
            bank=side*load*Mathf.Lerp(-7,6,snap);
        }
    }
}
