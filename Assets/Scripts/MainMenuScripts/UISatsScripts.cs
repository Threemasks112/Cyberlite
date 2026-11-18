using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UISatsScripts : MonoBehaviour
{
    [Header("Health_Bar")]
    public Slider healthSlider;
    public PlayerHealth playerHealth; 

    [Header("Dash_Cooldown_Bar")]
    public Slider dashSlider;
    public PlayerController playerController;

    [Header("Ammo_Counter")]
    public GunLogic gunLogic;

    [Header("Stat_Texts")]
    public TextMeshProUGUI damageText;
    public TextMeshProUGUI fireRateText;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI critChanceText;
    public TextMeshProUGUI critDamageText;

    [Header("Stats_Panel (shown while holding TAB)")]
    public GameObject statsPanel; 
    public KeyCode showStatsKey = KeyCode.Tab;

    void Start()
    {
        if (statsPanel != null) statsPanel.SetActive(false);
    }

    
    void Update()
    {
        
        if (statsPanel != null)
        {
            bool show = Input.GetKey(showStatsKey);
            if (statsPanel.activeSelf != show) statsPanel.SetActive(show);
        }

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
            
            bool onCooldown = playerController.DashCooldownTimer > 0;
            dashSlider.gameObject.SetActive(onCooldown);
            if (onCooldown)
            {
                dashSlider.maxValue = playerController.DashCooldown;
                dashSlider.value = playerController.DashCooldownTimer;
            }
        }

        if (gunLogic == null)
        {
            gunLogic = FindFirstObjectByType<GunLogic>();
        }

        damageText.text = "Damage: " + stats.Damage;
        fireRateText.text = "Fire Rate: " + stats.FireRate.ToString("0.00");
        ammoText.text = gunLogic != null
            ? "Ammo: " + gunLogic.CurrentAmmo + "/" + gunLogic.MagazineSize
            : "Ammo: " + stats.MagazineSize + "/" + stats.MagazineSize;
        critChanceText.text = "Crit Chance: " + stats.CriticalChance + "%";
        critDamageText.text = "Crit Damage: x" + stats.CriticalDamageMultiplyer.ToString("0.0");
    }
}
