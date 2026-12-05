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
            GameModeType[] modes =
            {
                GameModeType.Classic,
                GameModeType.Arcade,
                GameModeType.Zen,
                GameModeType.Challenge,
                GameModeType.ExtremeSurvival
            };

            foreach (var mode in modes)
            {
                gm.StartGame(mode, 1);
                Assert.AreEqual(GameState.Playing, gm.CurrentState);
                Assert.AreEqual(mode, gm.SelectedMode);
                yield return new WaitForSeconds(0.15f);
            }

            gm.ReturnToMainMenu();
            yield return null;
        }
    }
}
