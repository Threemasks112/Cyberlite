using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Screen Damage Flash")]
    [SerializeField] private Image _damageFlashOverlay;
    [SerializeField] private float _screenFlashDuration = 0.35f;
    [SerializeField] private float _maxFlashAlpha = 0.45f;

    [Header("Character Hit & Death Feedback")]
    [ColorUsage(true, true)]
    [SerializeField] private Color _hitFlashColor = new Color(3f, 0.15f, 0.15f, 1f);
    [SerializeField] private float _hitFlashDuration = 0.12f;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _deathRestartDelay = 2.5f;

    [Header("Health Regen")]
    [Tooltip("Seconds without taking damage before health starts coming back")]
    [SerializeField] private float _regenDelay = 10f;
    [Tooltip("Health restored per second while regenerating")]
    [SerializeField] private float _regenPerSecond = 5f;

    private float _lastHitTime = -999f;
    private float _regenProgress; // collects fractions of a health point between frames

    /// <summary>True while health is currently coming back (the HUD uses this to colour the number).</summary>
    public bool IsRegenerating { get; private set; }

    [Header("Death Sound")]
    [SerializeField] private AudioClip _deathSound;
    [SerializeField, Range(0f, 1f)] private float _deathVolume = 1f;
    [Tooltip("Drag the SFX group from MasterMixer here so the Sound Effects slider controls this sound.")]
    [SerializeField] private AudioMixerGroup _sfxGroup;

    private bool _isDead = false;
    private Coroutine _screenFlashCoroutine;
    private Coroutine _meshFlashCoroutine;

    private SkinnedMeshRenderer[] _skinnedRenderers;
    private MaterialPropertyBlock _propBlock;

    public bool IsDead => _isDead;

    // Lets the pause menu and pickups check for death without needing a reference to the player
    public static bool PlayerIsDead { get; private set; }

    private void Awake()
    {
        PlayerIsDead = false;

        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }

        _skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();
        _propBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        currentHealth = maxHealth;

        if (_damageFlashOverlay != null)
        {
            Color c = _damageFlashOverlay.color;
            c.a = 0f;
            _damageFlashOverlay.color = c;
            _damageFlashOverlay.raycastTarget = false;
        }
    }

    // Uses scaled time, so health does not come back while the game is paused or the upgrade screen is open
    private void Update()
    {
        IsRegenerating = false;
        if (_isDead || currentHealth >= maxHealth || _regenPerSecond <= 0f) return;
        if (Time.time - _lastHitTime < _regenDelay) return;

        IsRegenerating = true;
        _regenProgress += _regenPerSecond * Time.deltaTime;

        int restored = Mathf.FloorToInt(_regenProgress);
        if (restored <= 0) return;

        _regenProgress -= restored;
        currentHealth = Mathf.Min(maxHealth, currentHealth + restored);
    }

    public void TakeDamage(int damage)
    {
        // No damage while the loading screen covers the room change
        if (_isDead || MapGenerator.IsTransitioning) return;

        // Any hit restarts the wait before regen begins
        _lastHitTime = Time.time;
        _regenProgress = 0f;

        damage = ReduceByArmor(damage);
        currentHealth -= damage;
        Debug.Log("Player took " + damage + " damage! HP left: " + currentHealth);

        if (_damageFlashOverlay != null)
        {
            if (_screenFlashCoroutine != null) StopCoroutine(_screenFlashCoroutine);
            _screenFlashCoroutine = StartCoroutine(ScreenFlashRoutine());
        }

        if (_meshFlashCoroutine != null) StopCoroutine(_meshFlashCoroutine);
        _meshFlashCoroutine = StartCoroutine(MeshHitFlashRoutine());

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void AddMaxHealth(int amount)
    {
        maxHealth += amount;
        currentHealth += amount;
    }

    // Each 100 armor adds another full health bar of toughness, so armor never makes the player immune
    private int ReduceByArmor(int damage)
    {
        float armor = StatsManager.Instance != null ? StatsManager.Instance.Armor : 0f;
        if (armor <= 0f) return damage;

        return Mathf.Max(1, Mathf.RoundToInt(damage * 100f / (100f + armor)));
    }

    private IEnumerator MeshHitFlashRoutine()
    {
        if (_skinnedRenderers == null || _skinnedRenderers.Length == 0) yield break;

        _propBlock.SetColor("_BaseColor", _hitFlashColor);
        _propBlock.SetColor("_Color", _hitFlashColor);
        for (int i = 0; i < _skinnedRenderers.Length; i++)
        {
            if (_skinnedRenderers[i] != null) _skinnedRenderers[i].SetPropertyBlock(_propBlock);
        }

        yield return new WaitForSecondsRealtime(_hitFlashDuration);

        _propBlock.Clear();
        for (int i = 0; i < _skinnedRenderers.Length; i++)
        {
            if (_skinnedRenderers[i] != null) _skinnedRenderers[i].SetPropertyBlock(_propBlock);
        }
    }

    private IEnumerator ScreenFlashRoutine()
    {
        Color c = _damageFlashOverlay.color;
        c.a = _maxFlashAlpha;
        _damageFlashOverlay.color = c;

        float elapsed = 0f;
        while (elapsed < _screenFlashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(_maxFlashAlpha, 0f, elapsed / _screenFlashDuration);
            _damageFlashOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        _damageFlashOverlay.color = c;
    }

    private void Die()
    {
        _isDead = true;
        PlayerIsDead = true;
        Debug.Log("Game Over - Player died!");

        PlayDeathSound();

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null)
        {
            controller.OnPlayerDeath();
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (_animator != null)
        {
            _animator.SetBool("isAiming", false);
            _animator.SetBool("isRunning", false);
            _animator.SetBool("isDashing", false);
            _animator.SetTrigger("Die");
        }

        StartCoroutine(ShowDeathScreenAfterDelay());
    }

    // Uses its own AudioSource, so it never cuts off or changes the settings of other sounds on the player
    private void PlayDeathSound()
    {
        if (_deathSound == null) return;

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = _sfxGroup;
        source.PlayOneShot(_deathSound, _deathVolume);
    }

    // Scenes without a death screen restart on their own, like they always have
    private IEnumerator ShowDeathScreenAfterDelay()
    {
        yield return new WaitForSecondsRealtime(_deathRestartDelay);

        DeathScreen deathScreen = FindFirstObjectByType<DeathScreen>(FindObjectsInactive.Include);
        if (deathScreen != null)
        {
            deathScreen.Show();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}