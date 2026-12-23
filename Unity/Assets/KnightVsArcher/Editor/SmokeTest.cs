using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KnightVsArcher
{
    // DuelSmoke on the compiled scripts, so a change is checked without a
    // player build. The editor enters play mode, runs the checks and leaves it;
    // batchmode exits 0 on a pass and 3 on a failed check or a stalled run.
    public static class SmokeTest
    {
        private const string Running="KVA-smoke-running",Started="KVA-smoke-started";
        private const string scenePath="Assets/KnightVsArcher/Scenes/Duel.unity";
        private const float Limit=600;
        // Written again once play mode starts, so the domain reload cannot lose them.
        private static bool? outcome;
        private static bool launched;

        // Batchmode: -executeMethod KnightVsArcher.SmokeTest.Run
        [MenuItem("Knight vs Archer/Run smoke test")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {Debug.LogError("KVA smoke: leave play mode before running the checks.");return;}
            if(SceneManager.GetActiveScene().path!=scenePath){
                // An interactive editor must not lose unsaved scene work.
                if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                EditorSceneManager.OpenScene(scenePath);
            }
            outcome=null;launched=false;
            SessionState.SetBool(Running,true);SessionState.SetFloat(Started,(float)EditorApplication.timeSinceStartup);
            EditorApplication.update-=Poll;EditorApplication.update+=Poll;
            EditorApplication.EnterPlaymode();
        }

        // Entering play mode reloads the domain: recover the run from the session flags.
        [InitializeOnLoadMethod]
        private static void Reloaded()
        {
            if(!SessionState.GetBool(Running,false))return;
            EditorApplication.update-=Poll;EditorApplication.update+=Poll;
        }

        private static void Poll()
        {
            if(outcome.HasValue){
                EditorApplication.update-=Poll;SessionState.SetBool(Running,false);
                Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
                if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();
                if(Application.isBatchMode)EditorApplication.Exit(outcome.Value?0:3);
                return;
            }
            // Play mode ended without a verdict: stopped by hand, or it never started.
            if(!EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.update-=Poll;SessionState.SetBool(Running,false);return;}
            if(!EditorApplication.isPlaying)return;
            if(!launched){
                launched=true;
                DuelSmoke.Finished+=passed=>outcome=passed;
                var game=Object.FindAnyObjectByType<DuelGame>();
                if(!game){Debug.LogError("KVA smoke: the Duel scene has no DuelGame.");outcome=false;}
                else game.Automate();
                return;
            }
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Started,0)>Limit){
                Debug.LogError("KVA smoke: the checks stalled and were stopped after "+Limit+" seconds.");outcome=false;
            }
        }
    }
}
