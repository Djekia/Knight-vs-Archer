
using System.Collections;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelSmoke : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var g=GetComponent<DuelGame>();
            g.Settings.graphics=0;g.Settings.shadows=false;g.Settings.master=0;g.Settings.particles=0;
            foreach(int distance in new[]{5,15,20}){
                g.Settings.distance=distance;g.StartDuel(Side.Spectator,true);
                if(!Check(Mathf.Abs(g.Range-distance)<.001f,"Spawn separation "+distance))yield break;
                if(!Check(g.Knight.Model.RigMeshes==2&&g.Knight.Model.RigBones>=55,"Gothic armor and cape use the imported skeleton"))yield break;
                yield return null;
            }

            g.Settings.distance=5;g.StartDuel(Side.Spectator,true);
            Fighter k=g.Knight,a=g.Archer;
            yield return new WaitForFixedUpdate();
            g.TestKnight=new Intent{Yaw=0,Move=Vector3.right,Sprint=true};
            yield return new WaitForSeconds(.32f);
            if(!Check(k.Grounded&&k.Sprint&&k.Motion.x>4.4f,"Knight drives a directional sprint through the skinned rig"))yield break;
            float knightGround=k.Position.y;
            g.TestKnight=new Intent{Yaw=0,Move=Vector3.right,Jump=true};
            yield return new WaitForFixedUpdate();
            g.TestKnight=new Intent{Yaw=0};
            yield return new WaitForSeconds(.23f);
            if(!Check(!k.Grounded&&k.Position.y-knightGround>.45f,"Knight enters a loaded airborne stance"))yield break;
            for(int ticks=0;ticks<84&&!k.Grounded;ticks++)yield return new WaitForFixedUpdate();
            if(!Check(k.Grounded&&k.Land>.12f,"Knight blends into landing compression"))yield break;
            var stable=new Vector3(.81f,0,0);
            DuelGait.Solve(Vector3.zero,stable,Vector3.right,.42f,.42f,out var joint,out var end);
            if(!Check(Mathf.Abs(joint.magnitude-.42f)<.001f&&Mathf.Abs(Vector3.Distance(joint,end)-.42f)<.001f,"Two-bone solve preserves segment length for a parallel pole"))yield break;

            g.StartDuel(Side.Spectator,true);k=g.Knight;a=g.Archer;
            yield return new WaitForFixedUpdate();
            g.TestArcher=new Intent{Yaw=180,Move=Vector3.back,Sprint=true};
            yield return new WaitForSeconds(.32f);
            if(!Check(a.Grounded&&a.Sprint&&a.Motion.magnitude>4.7f&&a.StepCycle>2,"Archer accelerates into its grounded sprint cycle"))yield break;
            float ground=a.Position.y;
            g.TestArcher=new Intent{Yaw=180,Move=Vector3.back,Jump=true};
            yield return new WaitForFixedUpdate();
            g.TestArcher=new Intent{Yaw=180,Move=Vector3.back};
            yield return new WaitForSeconds(.24f);
            if(!Check(!a.Grounded&&a.Position.y-ground>.55f,"Archer leaves ground with an airborne pose"))yield break;
            float oldVelocity=a.Body.linearVelocity.y;
            g.TestArcher=new Intent{Yaw=180,Jump=true};
            yield return new WaitForFixedUpdate();
            g.TestArcher=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            if(!Check(a.Body.linearVelocity.y<oldVelocity+.1f,"Airborne jump press does not apply a second impulse"))yield break;
            for(int i=0;i<84&&!a.Grounded;i++)yield return new WaitForFixedUpdate();
            if(!Check(a.Grounded&&a.Land>.12f&&Mathf.Abs(a.Position.y-ground)<.055f,"Archer lands into the compression pose"))yield break;

            g.StartDuel(Side.Spectator,true);k=g.Knight;a=g.Archer;
            int stock=a.Ammo;
            g.TestArcher=new Intent{Yaw=180,Aim=Vector3.back,Draw=true,AimHeld=true};
            yield return new WaitForSeconds(.08f);
            if(!Check(a.Nocking&&a.Draw==0,"Archer reaches for an arrow before drawing"))yield break;
            yield return new WaitForSeconds(.33f);
            if(!Check(a.Drawing&&a.Draw>.16f&&a.AimBlend>.82f,"Archer builds draw power in the aim stance"))yield break;
            g.TestArcher=new Intent{Yaw=180,Draw=true,CancelDraw=true};
            yield return new WaitForFixedUpdate();
            g.TestArcher=new Intent{Yaw=180,Draw=true};
            yield return new WaitForSeconds(.11f);
            if(!Check(!a.Drawing&&a.Ammo==stock,"Cancel does not fire or restart while attack stays held"))yield break;
            g.TestArcher=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            g.TestArcher=new Intent{Yaw=180,Aim=Vector3.back,Draw=true,AimHeld=true};
            yield return new WaitForSeconds(.53f);
            g.TestArcher=new Intent{Yaw=180,Aim=Vector3.back,Release=true};
            yield return new WaitForFixedUpdate();
            g.TestArcher=new Intent{Yaw=180};
            yield return new WaitForFixedUpdate();
            if(!Check(a.Stats.Fired==1&&a.Ammo==stock-1&&a.Release>.10f,"Releasing the bow fires once and plays follow-through"))yield break;

            g.StartDuel(Side.Spectator,true);k=g.Knight;a=g.Archer;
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

            k.Guard=false;k.GuardBlend=0;
            yield return new WaitForFixedUpdate();
            a.Aim=(k.Position+Vector3.up*1.41f-a.BowOrigin).normalized;a.Draw=1;
            g.Loose(a);
            yield return new WaitForSeconds(.33f);
            if(!Check(k.Health<k.MaxHealth&&a.Stats.Landed==1,"Unguarded projectile damages body"))yield break;

            g.StartDuel(Side.Spectator,true);
            k=g.Knight;a=g.Archer;
            a.Body.position=k.Position+Vector3.forward*1.33f;
            a.transform.position=a.Body.position;
            yield return new WaitForFixedUpdate();
            k.Simulate(new Intent{Strike=Technique.Horizontal,Yaw=0},.01f,g);
            if(!Check(a.Health==a.MaxHealth,"Wind-up does no damage"))yield break;
            yield return new WaitForSeconds(.58f);
            if(!Check(a.Health<a.MaxHealth&&k.Stats.Hits==1,"Active sword sweep damages once"))yield break;

            g.Settings.distance=15;g.Settings.seconds=4;
            g.StartDuel(Side.Spectator);
            yield return new WaitForSecondsRealtime(4.75f);
            if(!Check(g.Ended&&g.Archer.Stats.Fired>0,"Native AI duel reaches result"))yield break;
            yield return new WaitForSecondsRealtime(1.85f);
            if(!Check(g.State==DuelGame.ScreenState.Results&&g.ReplayAvailable,"Results and replay data"))yield break;
            g.Replay();
            yield return null;
            if(!Check(g.Replaying,"Replay mode starts"))yield break;
            Debug.Log("KVA native smoke: PASS");
            Application.Quit(0);
        }
        private static bool Check(bool passed,string name)
        {
            if(passed){Debug.Log("KVA native smoke: "+name);return true;}
            Debug.LogError("KVA native smoke FAILED: "+name);
            Application.Quit(3);return false;
        }
    }
}
