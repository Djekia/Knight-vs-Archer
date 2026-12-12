
using System.Collections;
using System.IO;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelGallery : MonoBehaviour
    {
        // Render the live rigs and arena at a fixed sample rate for visual review.
        private IEnumerator MotionStudy(DuelGame game,string temp)
        {
            string folder=Path.Combine(temp,"kva-motion");
            Directory.CreateDirectory(folder);
            game.Settings.opponent=OpponentChoice.Mercenary;
            game.Settings.venue=Venue.CastleCourtyard;
            game.Settings.resolution=1;
            game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
            game.Settings.shadows=true;game.Settings.shadowQuality=2;
            game.StartDuel(Side.Knight,true);
            game.Pause();
            var cast=new[]{game.Left,game.Spawn(Side.Archer,Vector3.zero,90),game.Right};
            var camera=game.View.Camera;
            camera.fieldOfView=32;camera.enabled=false;
            var target=new RenderTexture(960,540,24){antiAliasing=4};
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            camera.targetTexture=target;
            float x=-11,phase=0;
            for(int frame=0;frame<168;frame++){
                float t=frame/24f;
                float speed=Mathf.SmoothStep(1.54f,5.56f,(t-2.6f)/1.26f);
                x+=speed/24;
                phase+=speed*Mathf.PI*2/(DuelGait.CycleLength(speed)*24);
                for(int i=0;i<cast.Length;i++){
                    Fighter f=cast[i];f.Body.interpolation=RigidbodyInterpolation.None;
                    f.Yaw=90;f.Motion=Vector3.right*speed;f.StepCycle=phase+i*.86f;f.Sprint=speed>4;
                    f.Body.position=f.transform.position=new Vector3(x+(i-1)*2.35f,.012f,2.7f);
                    f.Body.rotation=f.transform.rotation=Quaternion.Euler(0,90,0);
                    f.Aim=Vector3.right;
                    f.Model.Pose(f,false,t);
                }
                game.Arena.Tick(t);
                camera.transform.position=new Vector3(x+1.12f,1.42f,-4.9f);
                camera.transform.LookAt(new Vector3(x+.15f,1.06f,2.7f));
                yield return new WaitForEndOfFrame();
                camera.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(folder,$"frame{frame:000}.jpg"),image.EncodeToJPG(96));
                RenderTexture.active=null;

            }
            camera.targetTexture=null;target.Release();Destroy(target);Destroy(image);
            Debug.Log("Motion study complete");
        }

        private IEnumerator Start()
        {
            string temp=Path.GetTempPath();
            var game=GetComponent<DuelGame>();
            game.Settings.master=0;game.Settings.role=Side.Knight;
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-motion")){
                yield return MotionStudy(game,temp);
                Application.Quit(0);yield break;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Debug.Log(game.Audio.MusicStatus);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-menu.png"));
            yield return new WaitForSecondsRealtime(.45f);
            foreach(var side in new[]{Side.Archer,Side.Mercenary}){
                game.Settings.role=side;
                yield return new WaitForSecondsRealtime(.45f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-"+side+".png"));
                yield return new WaitForSecondsRealtime(.35f);
            }
            game.ReviewGuide(true);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-guide.png"));
            yield return new WaitForSecondsRealtime(.35f);
            game.ReviewGuide(false);
            game.Settings.opponent=OpponentChoice.Default;
            game.Settings.graphics=2;game.Settings.contact=true;game.Settings.blur=false;
            game.Settings.shadows=true;game.Settings.fps=true;game.Settings.seconds=60;
            game.Settings.distance=5;game.Settings.venue=Venue.CastleCourtyard;
            game.StartDuel(Side.Spectator);
            yield return new WaitForSecondsRealtime(1.38f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-arena.png"));
            yield return new WaitForSecondsRealtime(.4f);
            game.Pause();
            game.MenuSettings();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-settings.png"));
            yield return new WaitForSecondsRealtime(.4f);
            foreach(var venue in new[]{Venue.PinewoodClearing,Venue.TournamentGrounds,Venue.AshenRuins}){
                game.Settings.venue=venue;
                game.Settings.opponent=OpponentChoice.Mercenary;
                game.StartDuel(Side.Spectator);
                yield return new WaitForSecondsRealtime(.9f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-"+venue+".png"));
                yield return new WaitForSecondsRealtime(.4f);
            }
            game.Settings.venue=Venue.CastleCourtyard;
            game.Settings.firstPerson=false;
            game.StartDuel(Side.Knight,true);
            yield return new WaitForSecondsRealtime(1.1f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-lock.png"));
            yield return new WaitForSecondsRealtime(.45f);
            game.Right.Body.position=game.Left.Position+Vector3.forward*1.18f;
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-close.png"));
            yield return new WaitForSecondsRealtime(.35f);
            game.StartRun(Side.Mercenary);
            yield return new WaitForSecondsRealtime(1.65f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-gauntlet.png"));
            yield return new WaitForSecondsRealtime(.38f);
            Debug.Log(game.Audio.MusicStatus);
            Debug.Log("KVA rendered gallery. Graphics device: "+SystemInfo.graphicsDeviceName);
            Application.Quit(0);
        }
    }
}
