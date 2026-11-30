using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boss health bar with a delayed "damage" (yellow) bar.
/// - hpSlider snaps instantly to the boss's current HP.
/// - damageSlider waits a moment, then smoothly drains down to match,
///   so the player can see the chunk of damage they just dealt.
/// </summary>
public class BossHPBar : MonoBehaviour
{
    [Header("Boss")]
    [Tooltip("Leave empty to auto-find the boss in the scene (useful if the boss is spawned at runtime).")]
    [SerializeField] private BossAI boss;

    [Header("Sliders")]
    [SerializeField] private Slider hpSlider;      // Current HP (front)
    [SerializeField] private Slider damageSlider;  // Yellow delayed bar (behind HP)

    [Header("Root to show/hide")]
    [Tooltip("The object holding the whole bar. Hidden while there is no living boss.")]
    [SerializeField] private GameObject barRoot;

    [Header("Delay settings")]
    [Tooltip("How long the yellow bar waits after a hit before it starts draining.")]
    [SerializeField] private float damageDelay = 0.6f;
    [Tooltip("How fast the yellow bar drains (fraction of the full bar per second).")]
    [SerializeField] private float drainSpeed = 0.5f;

    private float _lastHealthPercent = 1f;
    private float _delayTimer;

    private void Start()
    {
        SetupSlider(hpSlider);
        SetupSlider(damageSlider);
        SetBarVisible(false);
    }

    private void Update()
    {
        // Find the boss if it hasn't been assigned / spawned yet
        if (boss == null)
        {
            boss = FindFirstObjectByType<BossAI>();
            if (boss == null) { SetBarVisible(false); return; }
            ResetBars();
        }

        if (boss.currentHealth <= 0)
        {
            // Let the yellow bar finish draining, then hide
            hpSlider.value = 0f;
            DrainDamageBar(0f);
            if (damageSlider.value <= 0f) SetBarVisible(false);
            return;
        }

        SetBarVisible(true);

        float healthPercent = boss.maxHealth > 0
            ? Mathf.Clamp01((float)boss.currentHealth / boss.maxHealth)
            : 0f;

        // Front bar: instant
        hpSlider.value = healthPercent;

        // Boss took damage this frame -> restart the delay
        if (healthPercent < _lastHealthPercent)
            _delayTimer = damageDelay;

        // Boss healed -> yellow bar should never be below the HP bar
        if (damageSlider.value < healthPercent)
            damageSlider.value = healthPercent;

        _lastHealthPercent = healthPercent;

        DrainDamageBar(healthPercent);
    }

    private void DrainDamageBar(float target)
    {
        if (_delayTimer > 0f)
        {
            _delayTimer -= Time.unscaledDeltaTime;
            return;
        }

        damageSlider.value = Mathf.MoveTowards(damageSlider.value, target, drainSpeed * Time.unscaledDeltaTime);
    }

    private void ResetBars()
    {
        float pct = boss.maxHealth > 0 ? (float)boss.currentHealth / boss.maxHealth : 1f;
        hpSlider.value = pct;
        damageSlider.value = pct;
        _lastHealthPercent = pct;
        _delayTimer = 0f;
    }

    private static void SetupSlider(Slider s)
    {
        if (s == null) return;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.interactable = false; // player can't drag it
    }

    private void SetBarVisible(bool visible)
    {
        if (barRoot != null && barRoot.activeSelf != visible)
            barRoot.SetActive(visible);
    }
}
