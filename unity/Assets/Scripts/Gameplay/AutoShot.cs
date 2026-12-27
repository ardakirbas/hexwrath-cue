using System.Collections;
using System.IO;
using Hexwrath.UI;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Otomatik ekran görüntüsü / duman testi yardımcısı. Yalnızca komut satırında "-hexshot &lt;klasör&gt;" verilirse çalışır:
    /// birkaç saniye içinde HUD, büyü uçuşu ve çarpma anlarının görüntüsünü alıp oyunu kapatır.
    /// Telefonda/derlemede hiçbir etkisi yoktur.
    /// </summary>
    public class AutoShot : MonoBehaviour
    {
        Phase1Bootstrap boot;
        string dir;
        bool panelMode;

        public static void TryEnable(Phase1Bootstrap bootstrap)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-hexshot")
                {
                    var go = new GameObject("AutoShot");
                    var s = go.AddComponent<AutoShot>();
                    s.boot = bootstrap;
                    s.dir = args[i + 1];
                    for (int k = 0; k < args.Length; k++) if (args[k] == "-hexpanel") s.panelMode = true;
                    Directory.CreateDirectory(s.dir);
                    Debug.Log("[Hexwrath] AutoShot enabled -> " + s.dir);
                    return;
                }
            }
        }

        IEnumerator Start()
        {
            string p1 = Path.Combine(dir, "hexwrath_01_hud.png");
            string p2 = Path.Combine(dir, "hexwrath_02_orb.png");
            string p3 = Path.Combine(dir, "hexwrath_03_impact.png");
            string p4 = Path.Combine(dir, "hexwrath_04_spear.png");
            string p5 = Path.Combine(dir, "hexwrath_05_after.png");

            // İlk karelerde URP pozlama/sis ısınması sürer; ilk görüntüyü biraz geç al.
            yield return new WaitForSecondsRealtime(1.6f);
            if (panelMode)
            {
                // Tanılama: sunak odasına geç, sunağın yanına yürü, paneli aç ve görüntüle.
                for (int i = 0; i < 4 && boot != null && boot.Rooms != null && boot.Rooms.CurrentKind != RoomKind.Altar; i++)
                {
                    boot.Rooms.AdvanceRoom();
                    boot.ClearEnemies();
                    yield return null;
                }
                if (boot != null && boot.Player != null)
                {
                    boot.Player.Teleport(ArenaBuilder.AltarPoint + new Vector3(0f, 0.1f, 1.6f), 180f);
                    yield return null;
                    yield return null;
                    boot.Rooms.TryInteractAltar();
                    yield return new WaitForSecondsRealtime(0.45f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "hexwrath_02_panel.png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                Application.Quit();
                yield break;
            }
            ScreenCapture.CaptureScreenshot(p1);

            yield return new WaitForSecondsRealtime(0.15f);
            if (boot != null && boot.Combat != null) boot.Combat.CastHand(HandSide.Right);
            yield return new WaitForSecondsRealtime(0.22f);
            ScreenCapture.CaptureScreenshot(p2);
            yield return new WaitForSecondsRealtime(0.2f);
            ScreenCapture.CaptureScreenshot(p3);
            yield return new WaitForSecondsRealtime(0.22f);
            if (boot != null && boot.Combat != null) boot.Combat.CastHand(HandSide.Left);
            yield return new WaitForSecondsRealtime(0.2f);
            ScreenCapture.CaptureScreenshot(p4);
            yield return new WaitForSecondsRealtime(0.45f);
            ScreenCapture.CaptureScreenshot(p5);
            yield return new WaitForSecondsRealtime(0.5f);

            Debug.Log("[Hexwrath] AutoShot done. Kills=" + (boot != null ? boot.Kills : -1) + " hp=" + (boot != null && boot.Combat != null ? boot.Combat.Hp : -1));
            Application.Quit();
        }
    }
}
