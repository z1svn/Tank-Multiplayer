using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;

namespace TankRemake
{
    /// In-match heads-up display: the local player's health bar and the number of tanks still alive.
    public class GameHUD : MonoBehaviour
    {
        [Tooltip("Container grouping all HUD visual elements so they can be hidden together.")]
        [SerializeField] private GameObject hudContainer;

        [Tooltip("Image set to 'Filled' that shows remaining health (0..1).")]
        [SerializeField] private Image healthFill;

        [Tooltip("Text showing how many tanks are still alive.")]
        [SerializeField] private TMP_Text aliveText;

        [Tooltip("Small button in the corner to exit the match back to main menu.")]
        [SerializeField] private Button leaveButton;

        private TankHealth _boundHealth;
        public void Bind(TankHealth health)
        {
            _boundHealth = health;
            if (hudContainer != null)
                hudContainer.SetActive(true);
        }

        private void Start()
        {
            bool isMobile = Application.isMobilePlatform || 
                            SystemInfo.deviceType == DeviceType.Handheld || 
                            Input.touchSupported;
#if UNITY_EDITOR
            isMobile = true;
#endif

            var mobileControls = transform.Find("MobileControls") ?? transform.Find("HUDContent/MobileControls");
            if (mobileControls != null)
            {
                mobileControls.gameObject.SetActive(isMobile);
            }

            if (leaveButton != null)
                leaveButton.onClick.AddListener(OnLeaveClicked);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AliveCount.OnValueChanged += OnAliveCountChanged;
                UpdateAliveText(GameManager.Instance.AliveCount.Value);
            }

            if (hudContainer != null && _boundHealth == null)
                hudContainer.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.AliveCount.OnValueChanged -= OnAliveCountChanged;
        }

        private async void OnLeaveClicked()
        {
            Debug.Log("Leaving match, returning to main menu starting screen...");
            RelayConnection relay = FindAnyObjectByType<RelayConnection>();
            if (relay != null)
            {
                await relay.LeaveGameAsync();
            }
            else if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnAliveCountChanged(int previous, int current)
        {
            UpdateAliveText(current);
        }

        private void UpdateAliveText(int count)
        {
            if (aliveText != null)
                aliveText.text = "Players alive: " + count;
        }

        private void Update()
        {
            if (_boundHealth != null && healthFill != null)
            {
                float max = Mathf.Max(1, _boundHealth.MaxHealth);
                healthFill.fillAmount = _boundHealth.HealthVar.Value / max;
            }
        }
    }
}
