using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    [Header("references")]
    public EnhancedMeshGenerator gameManager;
    public TMP_Text timerText;
    public TMP_Text hpText;
    public Image hpFillImage;

    [Header("timer settings")]
    public float roundDuration = 30f;

    private float remainingTime;
    private bool hasReloaded;

    void Start()
    {
        remainingTime = roundDuration;
        UpdateUI();
    }

    void Update()
    {
        if (hasReloaded) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateUI();
            hasReloaded = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (timerText != null)
        {
            timerText.text = $"Time: {Mathf.CeilToInt(remainingTime)}s";
        }

        if (gameManager != null)
        {
            int lives = gameManager.PlayerLives;
            int maxLives = gameManager.MaxLives;

            if (hpText != null)
            {
                hpText.text = $"HP: {lives} / {maxLives}";
            }

            if (hpFillImage != null && maxLives > 0)
            {
                hpFillImage.fillAmount = (float)lives / maxLives;
            }
        }
    }
}