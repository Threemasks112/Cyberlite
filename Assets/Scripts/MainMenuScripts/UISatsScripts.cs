using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UISatsScripts : MonoBehaviour
{
    [Header("Health_Bar")]
    public Slider healthSlider;
    public PlayerHealth playerHealth;
    [Tooltip("Optional. Shows the health as a number, for example 75 / 100")]
    public TextMeshProUGUI healthText;
    [Tooltip("Colour of the health number while health is coming back")]
    public Color regenColor = new Color(0.36f, 1f, 0.54f);
    [Tooltip("How fast the bar slides to the new value. 0 = jumps instantly")]
    public float healthBarSpeed = 60f;

    private Color healthTextColor;
    private bool healthTextColorSaved;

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
            UpdateHealth();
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
        critDamageText.text = "Crit Damage: x" + stats.CritDamageFactor.ToString("0.0");
    }

    private void UpdateHealth()
    {
        int current = Mathf.Max(0, playerHealth.currentHealth);

        if (healthSlider != null)
        {
            healthSlider.maxValue = playerHealth.maxHealth;

            // Slides smoothly, so damage and regen are easy to see. Unscaled, so it still settles while paused
            healthSlider.value = healthBarSpeed > 0f
                ? Mathf.MoveTowards(healthSlider.value, current, healthBarSpeed * Time.unscaledDeltaTime)
                : current;
        }

        if (healthText == null) return;

        if (!healthTextColorSaved)
        {
            healthTextColor = healthText.color;
            healthTextColorSaved = true;
        }

        healthText.text = current + " / " + playerHealth.maxHealth;
        healthText.color = playerHealth.IsRegenerating ? regenColor : healthTextColor;
    }
}
