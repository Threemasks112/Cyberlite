using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boss health bar supporting single or multiple bosses (e.g., Swarm Protocol modifier).
/// Sums current/max HP across all living BossAI instances in the scene.
/// </summary>
public class BossHPBar : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider damageSlider;

    [Header("Root to show/hide")]
    [SerializeField] private GameObject barRoot;

    [Header("Delay settings")]
    [SerializeField] private float damageDelay = 0.6f;
    [SerializeField] private float drainSpeed = 0.5f;

    private float _lastHealthPercent = 1f;
    private float _delayTimer;
    private bool _hadBossLastFrame;
    private BossAI[] _cachedBosses = System.Array.Empty<BossAI>();
    private float _nextScanTime;

    private void Start()
    {
        SetupSlider(hpSlider);
        SetupSlider(damageSlider);
        SetBarVisible(false);
    }

    private void Update()
    {
        if (Time.unscaledTime >= _nextScanTime)
        {
            _nextScanTime = Time.unscaledTime + 0.25f;
            _cachedBosses = FindObjectsByType<BossAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        int totalCurrent = 0;
        int totalMax = 0;
        int livingCount = 0;

        for (int i = 0; i < _cachedBosses.Length; i++)
        {
            BossAI b = _cachedBosses[i];
            if (b == null) continue;

            totalMax += Mathf.Max(1, b.maxHealth);
            if (b.currentHealth > 0)
            {
                totalCurrent += b.currentHealth;
                livingCount++;
            }
        }

        if (totalMax <= 0 || livingCount == 0)
        {
            if (_hadBossLastFrame)
            {
                hpSlider.value = 0f;
                DrainDamageBar(0f);
                if (damageSlider == null || damageSlider.value <= 0.001f)
                {
                    SetBarVisible(false);
                    _hadBossLastFrame = false;
                }
            }
            else
            {
                SetBarVisible(false);
            }
            return;
        }

        float healthPercent = Mathf.Clamp01((float)totalCurrent / totalMax);

        if (!_hadBossLastFrame)
        {
            _hadBossLastFrame = true;
            hpSlider.value = healthPercent;
            if (damageSlider != null) damageSlider.value = healthPercent;
            _lastHealthPercent = healthPercent;
            _delayTimer = 0f;
        }

        SetBarVisible(true);
        hpSlider.value = healthPercent;

        if (healthPercent < _lastHealthPercent)
            _delayTimer = damageDelay;

        if (damageSlider != null && damageSlider.value < healthPercent)
            damageSlider.value = healthPercent;

        _lastHealthPercent = healthPercent;
        DrainDamageBar(healthPercent);
    }

    private void DrainDamageBar(float target)
    {
        if (damageSlider == null) return;

        if (_delayTimer > 0f)
        {
            _delayTimer -= Time.unscaledDeltaTime;
            return;
        }

        damageSlider.value = Mathf.MoveTowards(damageSlider.value, target, drainSpeed * Time.unscaledDeltaTime);
    }

    private static void SetupSlider(Slider s)
    {
        if (s == null) return;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.interactable = false;
    }

    private void SetBarVisible(bool visible)
    {
        if (barRoot != null && barRoot.activeSelf != visible)
            barRoot.SetActive(visible);
    }
}