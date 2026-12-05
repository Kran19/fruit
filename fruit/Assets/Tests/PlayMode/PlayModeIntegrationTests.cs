using System.Collections;
using FruitSlash.Core;
using FruitSlash.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FruitSlash.Tests.PlayMode
{
    public class PlayModeIntegrationTests
    {
        private GameObject _gmGo;
        private GameObject _uiGo;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameEvents.ClearAll();
            _gmGo = new GameObject("TestGameManager");
            _gmGo.AddComponent<GameManager>();
            _uiGo = new GameObject("TestUIManager");
            _uiGo.AddComponent<UIManager>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_uiGo != null) Object.Destroy(_uiGo);
            if (_gmGo != null) Object.Destroy(_gmGo);
            GameEvents.ClearAll();
            yield return null;
        }

        [UnityTest]
        public IEnumerator StateTransitions_MainMenu_Play_Pause_Resume_Home_WorkCleanly()
        {
            var gm = GameManager.Instance;
            Assert.IsNotNull(gm);

            gm.SetState(GameState.MainMenu);
            Assert.AreEqual(GameState.MainMenu, gm.CurrentState);
            yield return null;

            gm.StartGame(GameModeType.Classic);
            Assert.AreEqual(GameState.Playing, gm.CurrentState);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            yield return null;

            gm.PauseGame();
            Assert.AreEqual(GameState.Paused, gm.CurrentState);
            Assert.AreEqual(0f, Time.timeScale, 0.01f);
            yield return null;

            gm.ResumeGame();
            Assert.AreEqual(GameState.Playing, gm.CurrentState);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            yield return null;

            gm.ReturnToMainMenu();
            Assert.AreEqual(GameState.MainMenu, gm.CurrentState);
        }

        [UnityTest]
        public IEnumerator AllFiveGameModes_LaunchWithoutExceptions()
        {
            var gm = GameManager.Instance;
            var db = FruitSlash.Data.GameDatabase.Instance;

            // Verify every mode loads its custom non-fruit emblem sprite cleanly
            foreach (var cfg in db.Modes)
            {
                var sp = Resources.Load<Sprite>(cfg.CardArtPath);
                Assert.IsNotNull(sp, $"Missing mode emblem sprite at {cfg.CardArtPath}");
            }

            GameModeType[] modes =
            {
                GameModeType.Challenge,
                GameModeType.Classic,
                GameModeType.Arcade,
                GameModeType.Zen,
                GameModeType.ExtremeSurvival
            };

            foreach (var mode in modes)
            {
                gm.StartGame(mode, 1);
                Assert.AreEqual(GameState.Playing, gm.CurrentState);
                Assert.AreEqual(mode, gm.SelectedMode);
                yield return new WaitForSeconds(0.65f);

                if (mode == GameModeType.Zen)
                {
                    Assert.IsFalse(gm.ModeController.AreBombsEnabled());
                    Assert.Less(gm.ModeController.TimeRemaining, 90f);
                }
                else if (mode == GameModeType.Arcade)
                {
                    Assert.IsTrue(gm.ModeController.ArePowerUpsEnabled());
                    Assert.Less(gm.ModeController.TimeRemaining, 60f);
                }
                else if (mode == GameModeType.Challenge)
                {
                    Assert.IsNotNull(gm.ModeController.ActiveChallenge);
                    Assert.AreEqual(1, gm.ModeController.ActiveChallenge.LevelIndex);
                }
                else
                {
                    Assert.AreEqual(3, gm.ModeController.MaxLives);
                    Assert.IsTrue(gm.ModeController.AreBombsEnabled());
                }
            }

            gm.ReturnToMainMenu();
            yield return null;
        }
    }
}
