
using System.Collections;
using System.IO;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelGallery : MonoBehaviour
    {
        private IEnumerator Start()
        {
            string temp=Path.GetTempPath();
            var game=GetComponent<DuelGame>();
            game.Settings.master=0;game.Settings.role=Side.Knight;
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-menu.png"));
            yield return new WaitForSecondsRealtime(.45f);
            foreach(var side in new[]{Side.Archer,Side.Mercenary}){
                game.Settings.role=side;
                yield return new WaitForSecondsRealtime(.45f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-"+side+".png"));
                yield return new WaitForSecondsRealtime(.35f);
            }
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
            Debug.Log("KVA rendered gallery. Graphics device: "+SystemInfo.graphicsDeviceName);
            Application.Quit(0);
        }
    }
}
