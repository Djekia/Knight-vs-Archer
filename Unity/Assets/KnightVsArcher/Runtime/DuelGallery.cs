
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
            game.Settings.master=0;
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-menu.png"));
            yield return new WaitForSecondsRealtime(.45f);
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
            Debug.Log("KVA rendered gallery. Graphics device: "+SystemInfo.graphicsDeviceName);
            Application.Quit(0);
        }
    }
}
