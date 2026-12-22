using CoopNetwork;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameUI
{
    public sealed class MissionVictory : MonoBehaviour
    {
        [SerializeField] private CharacterHealth boss;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private Button returnButton;

        private bool shown;
        private bool returning;
        public static bool IsShowing { get; private set; }

        private void Awake()
        {
            winPanel.SetActive(false);
        }

        private void OnEnable()
        {
            boss.OnDeath += ShowVictory;
            returnButton.onClick.AddListener(ReturnToMenu);
            if (boss.isDead) ShowVictory();
        }

        private void OnDisable()
        {
            boss.OnDeath -= ShowVictory;
            returnButton.onClick.RemoveListener(ReturnToMenu);
            if (shown) IsShowing = false;
        }

        private void ShowVictory()
        {
            if (shown) return;
            shown = true;
            IsShowing = true;
            winPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(returnButton.gameObject);

            var network = CoopNetworkManager.Instance;
            if (network && network.IsHost && boss.TryGetComponent<CoopBossSync>(out var bossSync))
                bossSync.SendBossState();
        }

        private void ReturnToMenu()
        {
            if (returning) return;
            returning = true;
            if (CoopNetworkManager.Instance) CoopNetworkManager.Instance.StopNetwork();
            SceneManager.LoadScene("StartScene");
        }
    }
}
