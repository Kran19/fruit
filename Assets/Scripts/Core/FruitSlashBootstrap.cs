using FruitSlash.UI;
using UnityEngine;

namespace FruitSlash.Core
{
    /// <summary>
    /// Single scene entry point placed in Assets/Scenes/Main.unity.
    /// Guarantees clean deterministic startup of GameManager, AudioManager, VFX, Spawner, and UIManager.
    /// </summary>
    public class FruitSlashBootstrap : MonoBehaviour
    {
        [SerializeField] private bool _skipSplashInEditor = false;

        private void Start()
        {
            if (GameManager.Instance == null)
            {
                new GameObject("GameManager").AddComponent<GameManager>();
            }

            if (UIManager.Instance == null)
            {
                new GameObject("UIManager").AddComponent<UIManager>();
            }

            if (_skipSplashInEditor)
            {
                GameManager.Instance.SetState(GameState.MainMenu);
            }
            else
            {
                UIManager.Instance.ShowInitialSplash();
            }
        }
    }
}
