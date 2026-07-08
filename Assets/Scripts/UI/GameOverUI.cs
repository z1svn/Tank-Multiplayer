using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TankRemake
{
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (panel != null)
                panel.SetActive(false);

            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
        }

        private void OnEnable()
        {
            GameManager.OnMatchOver += ShowResult;
        }

        private void OnDisable()
        {
            GameManager.OnMatchOver -= ShowResult;
        }
        private void ShowResult(bool won)
        {
            if (panel != null)
                panel.SetActive(true);

            if (resultText != null)
            {
                resultText.text = won ? "YOU WIN" : "YOU LOSE";
                resultText.color = won ? Color.green : Color.red;
            }

            StartCoroutine(AutoReturnToMainMenu(won));
        }

        private System.Collections.IEnumerator AutoReturnToMainMenu(bool won)
        {
            string outcomeStr = won ? "YOU WIN" : "YOU LOSE";
            for (int secondsLeft = 5; secondsLeft > 0; secondsLeft--)
            {
                if (resultText != null)
                {
                    resultText.text = outcomeStr + "\nReturning to menu in " + secondsLeft + "...";
                }
                yield return new WaitForSeconds(1f);
            }
            OnBackClicked();
        }

        private void OnBackClicked()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.Shutdown();

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
