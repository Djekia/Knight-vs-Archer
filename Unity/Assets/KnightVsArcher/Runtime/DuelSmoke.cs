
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
                yield return null;
            }

            g.Settings.distance=5;g.StartDuel(Side.Spectator,true);
            Fighter k=g.Knight,a=g.Archer;
            yield return new WaitForFixedUpdate();
            k.Simulate(new Intent{Guard=true,Yaw=0},.19f,g);
            Physics.SyncTransforms();
            a.Aim=Vector3.back;a.Draw=1;
            g.Loose(a);
            float until=Time.time+.28f;
            while(Time.time<until){
                k.Simulate(new Intent{Guard=true,Yaw=0},.035f,g);
                yield return new WaitForFixedUpdate();
            }
            if(!Check(k.Health==k.MaxHealth&&k.Stats.Blocked==1&&k.Shield<k.MaxShield,"Swept arrow meets the physical shield"))yield break;

            k.Guard=false;k.GuardBlend=0;
            yield return new WaitForFixedUpdate();
            a.Aim=Vector3.back;a.Draw=1;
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
