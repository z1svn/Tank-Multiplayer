using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

namespace TankRemake
{
    /// The start screen UI. Lets the player Create a game (become host) or Join one with a code, shows the room code to the host, and lets the host start the match.

    public class ConnectUI : MonoBehaviour
    {
        [Header("Connection")]
        [SerializeField] private RelayConnection relay;

        [Header("Connect panel")]
        [SerializeField] private GameObject connectPanel;
        [SerializeField] private Button createButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private TMP_Text statusText;

        [Header("Lobby panel (shown after creating)")]
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private TMP_Text roomCodeText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button exitLobbyButton;

        private void Awake()
        {
            if (createButton != null)
                createButton.onClick.AddListener(OnCreateClicked);
            if (joinButton != null)
                joinButton.onClick.AddListener(OnJoinClicked);
            if (startButton != null)
                startButton.onClick.AddListener(OnStartClicked);
            if (exitLobbyButton != null)
                exitLobbyButton.onClick.AddListener(OnExitLobbyClicked);

            if (relay != null)
                relay.OnStatus += OnStatus;
            if (lobbyPanel != null)
                lobbyPanel.SetActive(false);
            if (connectPanel != null)
                connectPanel.SetActive(true);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.MatchStarted.OnValueChanged += OnMatchStartedChanged;
                if (GameManager.Instance.MatchStarted.Value)
                    gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (relay != null)
                relay.OnStatus -= OnStatus;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.MatchStarted.OnValueChanged -= OnMatchStartedChanged;
            }
        }

        private void OnMatchStartedChanged(bool previous, bool current)
        {
            if (current)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnCreateClicked()
        {
            if (relay != null)
                relay.CreateGame();
        }

        private void OnJoinClicked()
        {
            if (relay != null && codeInput != null)
                relay.JoinGame(codeInput.text);
        }

        private void OnStartClicked()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RequestStartMatchRpc();
        }

        private async void OnExitLobbyClicked()
        {
            Debug.Log("Leaving lobby, returning to starting menu...");
            if (relay != null)
            {
                await relay.LeaveGameAsync();
            }
            else if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
            }

            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        private void OnStatus(string message)
        {
            Debug.Log("status changed");
            if (statusText != null)
                statusText.text = message;

            if (relay != null && relay.CurrentSession != null)
            {
                Debug.Log("insie 129");
                if (connectPanel != null)
                    connectPanel.SetActive(false);
                if (lobbyPanel != null)
                    Debug.Log("lobby activating");
                    lobbyPanel.SetActive(true);
                if (roomCodeText != null)
                    roomCodeText.text = "Room code: " + relay.JoinCode;
                if (startButton != null)
                    startButton.gameObject.SetActive(relay.IsHost);
            }
        }
    }
}
