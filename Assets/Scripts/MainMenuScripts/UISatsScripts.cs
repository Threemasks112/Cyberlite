using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UISatsScripts : MonoBehaviour
{
    [Header("Health_Bar")]
    public Slider healthSlider;
    public PlayerHealth playerHealth; // finds the player automatically if left empty

    [Header("Dash_Cooldown_Bar")]
    public Slider dashSlider;
    public PlayerController playerController; // finds the player automatically if left empty

    [Header("Stat_Texts")]
    public TextMeshProUGUI damageText;
    public TextMeshProUGUI fireRateText;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI critChanceText;
    public TextMeshProUGUI critDamageText;

    // Update is called once per frame so the UI shows upgrades right away
    void Update()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats == null) return;

        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }
        if (playerHealth != null)
        {
            healthSlider.maxValue = playerHealth.maxHealth;
            healthSlider.value = playerHealth.currentHealth;
        }

        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }
        if (playerController != null)
        {
            // Bar is full right after dashing, goes down, and hides when dash is ready again
            bool onCooldown = playerController.DashCooldownTimer > 0;
            dashSlider.gameObject.SetActive(onCooldown);
            if (onCooldown)
            {
                dashSlider.maxValue = playerController.DashCooldown;
                dashSlider.value = playerController.DashCooldownTimer;
            }
        }

        damageText.text = "Damage: " + stats.Damage;
        fireRateText.text = "Fire Rate: " + stats.FireRate.ToString("0.00");
        ammoText.text = "Ammo: " + stats.MagazineSize;
        critChanceText.text = "Crit Chance: " + stats.CriticalChance + "%";
        critDamageText.text = "Crit Damage: x" + stats.CriticalDamageMultiplyer.ToString("0.0");
    }
}
