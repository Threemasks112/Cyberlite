using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the player's current health and stats on the pause screen.
public class CyberRunStatus : MonoBehaviour
{
    private const float RefreshInterval = 0.25f;
    private const float LowHealthPercent = 0.3f;
    private const string NoValue = "--";

    [SerializeField] private TMP_Text healthValue;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Graphic healthFillGraphic;
    [SerializeField] private Color healthyColor = Color.cyan;
    [SerializeField] private Color lowHealthColor = Color.magenta;
    [SerializeField] private TMP_Text damageValue;
    [SerializeField] private TMP_Text fireRateValue;
    [SerializeField] private TMP_Text magazineValue;
    [SerializeField] private TMP_Text critChanceValue;
    [SerializeField] private TMP_Text critDamageValue;

    private PlayerHealth playerHealth;
    private float nextRefresh;

    public void Configure(TMP_Text health, RectTransform fill, Graphic fillGraphic, Color healthy, Color low,
        TMP_Text damage, TMP_Text fireRate, TMP_Text magazine, TMP_Text critChance, TMP_Text critDamage)
    {
        healthValue = health;
        healthFill = fill;
        healthFillGraphic = fillGraphic;
        healthyColor = healthy;
        lowHealthColor = low;
        damageValue = damage;
        fireRateValue = fireRate;
        magazineValue = magazine;
        critChanceValue = critChance;
        critDamageValue = critDamage;
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextRefresh) Refresh();
    }

    private void Refresh()
    {
        nextRefresh = Time.unscaledTime + RefreshInterval;
        RefreshHealth();
        RefreshStats();
    }

    private void RefreshHealth()
    {
        if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerHealth == null || playerHealth.maxHealth <= 0)
        {
            healthValue.text = NoValue;
            healthFill.anchorMax = new Vector2(0f, 1f);
            return;
        }

        float percent = Mathf.Clamp01((float)playerHealth.currentHealth / playerHealth.maxHealth);
        healthValue.text = playerHealth.currentHealth + " / " + playerHealth.maxHealth;
        healthFill.anchorMax = new Vector2(percent, 1f);
        healthFillGraphic.color = percent < LowHealthPercent ? lowHealthColor : healthyColor;
    }

    private void RefreshStats()
    {
        StatsManager stats = StatsManager.Instance;

        if (stats == null)
        {
            damageValue.text = NoValue;
            fireRateValue.text = NoValue;
            magazineValue.text = NoValue;
            critChanceValue.text = NoValue;
            critDamageValue.text = NoValue;
            return;
        }

        damageValue.text = stats.Damage.ToString();
        fireRateValue.text = stats.FireRate.ToString("0.00");
        magazineValue.text = stats.MagazineSize.ToString();
        critChanceValue.text = stats.CriticalChance + "%";
        critDamageValue.text = "x" + stats.CriticalDamageMultiplyer.ToString("0.0");
    }
}
