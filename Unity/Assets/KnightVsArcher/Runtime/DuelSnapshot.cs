
using System.Collections.Generic;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelSnapshot
    {
        private readonly struct Pose
        {
            public readonly Vector3 Position,Aim;
            public readonly float Yaw,Health,Energy,Shield,Draw,GuardBlend,Dodge,DodgeAge,Step,Death,Swing,Recoil,Release,Swap;
            public readonly bool Guard,Bow,Sprint,Roll,Drawing;
            public readonly int Ammo;
            public readonly Technique? Attack;
            public readonly float AttackYaw;
            public Pose(Fighter f)
            {
                Position=f.transform.position;Aim=f.Aim;Yaw=f.Yaw;Health=f.Health;Energy=f.Energy;Shield=f.Shield;Draw=f.Draw;GuardBlend=f.GuardBlend;
                Dodge=f.DodgeLeft;DodgeAge=f.DodgeAge;Step=f.StepCycle;Death=f.Death;Swing=f.AttackTime;Guard=f.Guard;Bow=f.Bow;Sprint=f.Sprint;Roll=f.Roll;
                Drawing=f.Drawing;Ammo=f.Ammo;Attack=f.Attack;AttackYaw=f.AttackYaw;Recoil=f.Recoil;Release=f.Release;Swap=f.Swap;
            }
            public void Apply(Pose b,float f,Fighter unit,float clock)
            {
                unit.Yaw=Mathf.LerpAngle(Yaw,b.Yaw,f);
                unit.transform.SetPositionAndRotation(Vector3.Lerp(Position,b.Position,f),Quaternion.Euler(0,unit.Yaw,0));
                unit.Body.position=unit.transform.position;unit.Body.rotation=unit.transform.rotation;
                unit.Aim=Vector3.Slerp(Aim,b.Aim,f);unit.Health=Health;unit.Energy=Mathf.Lerp(Energy,b.Energy,f);unit.Shield=Shield;
                unit.Draw=Mathf.Lerp(Draw,b.Draw,f);unit.GuardBlend=Mathf.Lerp(GuardBlend,b.GuardBlend,f);
                unit.DodgeLeft=Mathf.Lerp(Dodge,b.Dodge,f);unit.DodgeAge=Mathf.Lerp(DodgeAge,b.DodgeAge,f);
                unit.StepCycle=Mathf.Lerp(Step,b.Step,f);unit.Death=Mathf.Lerp(Death,b.Death,f);
                unit.Attack=Attack;
                unit.AttackTime=Attack==b.Attack?Mathf.Lerp(Swing,b.Swing,f):Swing;unit.AttackYaw=AttackYaw;
                unit.Guard=Guard;unit.Bow=Bow;unit.Sprint=Sprint;unit.Roll=Roll;unit.Drawing=Drawing;unit.Ammo=Ammo;unit.Recoil=Recoil;unit.Release=Release;unit.Swap=Swap;
                unit.Model.Pose(unit,false,clock);
            }
        }
        private readonly struct Flight
        {
            public readonly Vector3 Pos;
            public readonly Quaternion Rotation;
            public Flight(Transform node){Pos=node.position;Rotation=node.rotation;}
        }
        public float At {get;}
        public float Clock {get;}
        private readonly Pose knight,archer;
        private readonly Flight[] arrows;
        public DuelSnapshot(float at,float clock,Fighter a,Fighter b,List<DuelGame.Projectile> flying)
        {
            At=at;Clock=clock;knight=new Pose(a);archer=new Pose(b);arrows=new Flight[flying.Count];
            for(int i=0;i<arrows.Length;i++)arrows[i]=new Flight(flying[i].Visual);
        }
        public void Apply(DuelSnapshot after,float f,Fighter a,Fighter b,List<DuelGame.Projectile> flying,float time)
        {
            knight.Apply(after.knight,f,a,time);archer.Apply(after.archer,f,b,time);
            for(int i=0;i<flying.Count;i++){
                var node=flying[i].Visual;
                node.gameObject.SetActive(i<arrows.Length);
                if(i>=arrows.Length)continue;
                Flight before=arrows[i],next=i<after.arrows.Length?after.arrows[i]:before;
                node.SetPositionAndRotation(Vector3.Lerp(before.Pos,next.Pos,f),Quaternion.Slerp(before.Rotation,next.Rotation,f));
            }
        }
    }
}
