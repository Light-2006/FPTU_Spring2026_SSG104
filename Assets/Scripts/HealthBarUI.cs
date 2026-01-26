using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    private Slider hpSlider;
    private PlayerHealth playerHealth;

    void Awake()
    {
        hpSlider = GetComponentInChildren<Slider>();
    }

    void Start()
    {
        if (hpSlider == null) return;

        playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.LogError("HealthBarUI: Không tìm thấy PlayerHealth!");
            return;
        }

        hpSlider.maxValue = playerHealth.maxHealth;
        hpSlider.value = playerHealth.maxHealth;

        playerHealth.OnHealthChanged += UpdateHP;
    }

    void UpdateHP(int current, int max)
    {
        hpSlider.value = current;
    }

    void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdateHP;
    }
}
