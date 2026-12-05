using System;
using System.Collections;
using System.IO;
using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.UI
{
    /// <summary>
    /// Automated visual QA: when the player is launched with
    /// "-fruitslashTour [outputDir]", visits every screen, captures a PNG of each,
    /// then quits. Never active in normal play.
    /// </summary>
    public class UIScreenshotTour : MonoBehaviour
    {
        private string _dir;

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            _dir = Path.Combine(Application.persistentDataPath, "Tour");
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-fruitslashTour" && !args[i + 1].StartsWith("-")) _dir = args[i + 1];
            }
            Directory.CreateDirectory(_dir);
            StartCoroutine(Tour());
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null;
            yield return null;
            Debug.Log("[Tour] captured " + name);
        }

        private static IEnumerator Wait(float s)
        {
            yield return new WaitForSecondsRealtime(s);
        }

        private IEnumerator Tour()
        {
            var gm = GameManager.Instance;
            float timeout = 15f;
            while ((gm == null || gm.CurrentState != GameState.MainMenu) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                gm = GameManager.Instance;
                yield return null;
            }

            yield return Wait(1.8f);
            yield return Shot("01_main_menu");

            gm.SetState(GameState.ModeSelect);
            yield return Wait(1.4f);
            yield return Shot("02_all_modes");

            gm.SetState(GameState.BladeShop);
            yield return Wait(1.6f);
            yield return Shot("03_blades");

            gm.SetState(GameState.BackgroundShop);
            yield return Wait(1.4f);
            yield return Shot("04_themes");

            gm.SetState(GameState.Rewards);
            yield return Wait(1.4f);
            yield return Shot("05_rewards");

            gm.SetState(GameState.ChallengeSelect);
            yield return Wait(1.6f);
            yield return Shot("06_island_map");

            gm.SetState(GameState.MainMenu);
            yield return Wait(1.4f);
            gm.SetState(GameState.Settings);
            yield return Wait(1.2f);
            yield return Shot("07_settings");

            gm.SetState(GameState.MainMenu);
            yield return Wait(1.0f);
            gm.StartGame(GameModeType.Classic);
            yield return Wait(3.2f);
            yield return Shot("08_hud_classic");

            GameEvents.RaiseComboTriggered(new ComboEventArgs
            {
                FruitCount = 5,
                Label = "AMAZING!",
                Multiplier = 2.5f,
                BonusPoints = 50,
                CentroidWorldPos = new Vector2(0f, 1f),
                TierColor = new Color(1f, 0.55f, 0.1f),
                TierIndex = 2
            });
            yield return Wait(0.3f);
            yield return Shot("09_combo");

            gm.PauseGame();
            yield return Wait(1.0f);
            yield return Shot("10_pause");

            gm.ResumeGame();
            yield return Wait(0.6f);
            gm.DebugForceEndMatch();
            yield return Wait(0.95f);
            yield return Shot("11_game_over");
            yield return Wait(2.8f);
            yield return Shot("12_results");

            gm.StartGame(GameModeType.Arcade);
            yield return Wait(2.6f);
            yield return Shot("13_hud_arcade");

            gm.StartGame(GameModeType.Challenge, 2);
            yield return Wait(2.6f);
            yield return Shot("14_hud_challenge");

            gm.DebugForceCompleteChallenge();
            yield return Wait(0.95f);
            yield return Shot("15_level_complete_banner");
            yield return Wait(3.0f);
            yield return Shot("16_level_complete_results");

            yield return Wait(0.5f);
            Debug.Log("[Tour] complete");
            Application.Quit();
        }
    }
}
