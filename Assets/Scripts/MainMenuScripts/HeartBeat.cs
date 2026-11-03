using UnityEngine;

// Put this on the heart icon. It makes the heart pulse faster as the player loses health.
public class HeartBeat : MonoBehaviour
{
    public PlayerHealth playerHealth; // finds the player automatically if left empty

    [Header("Beats Per Minute")]
    public float fullHealthBPM = 60f;   // above 50% HP
    public float halfHealthBPM = 100f;  // 50% HP and below
    public float lowHealthBPM = 170f;   // under 30% HP

    [Header("Health Thresholds (0 - 1)")]
    [Range(0f, 1f)] public float halfHealthPercent = 0.5f;
    [Range(0f, 1f)] public float lowHealthPercent = 0.3f;

    [Header("Look")]
    public float beatSize = 0.2f;       // how much bigger the heart gets on a beat (0.2 = 20%)
    public float speedChangeRate = 3f;  // how fast the speed changes between tiers (so it doesn't jump)

    private Vector3 startScale;
    private float currentBPM;
    private float beatProgress; // goes 0 -> 1 during each heartbeat, then starts over

    void Start()
    {
        startScale = transform.localScale;
        currentBPM = fullHealthBPM;
    }

    void Update()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth == null) return;
        }

        // Health as a value from 0 to 1 (health is an int, so cast to float first)
        float healthPercent = (float)playerHealth.currentHealth / playerHealth.maxHealth;

        // Pick the speed for the current health tier
        float targetBPM;
        if (healthPercent < lowHealthPercent) targetBPM = lowHealthBPM;
        else if (healthPercent <= halfHealthPercent) targetBPM = halfHealthBPM;
        else targetBPM = fullHealthBPM;

        // Smoothly move toward the target speed
        currentBPM = Mathf.Lerp(currentBPM, targetBPM, speedChangeRate * Time.deltaTime);

        // Move through the beat (BPM / 60 = beats per second)
        beatProgress += (currentBPM / 60f) * Time.deltaTime;
        if (beatProgress >= 1f) beatProgress -= 1f;

        // A real heart goes "lub-dub": one big thump and then a smaller one right after
        float pulse = Thump(beatProgress, 0f, 0.15f) + 0.6f * Thump(beatProgress, 0.22f, 0.15f);

        transform.localScale = startScale * (1f + pulse * beatSize);
    }

    // Returns a smooth bump from 0 up to 1 and back to 0, starting at 'start' and lasting 'length'
    float Thump(float t, float start, float length)
    {
        if (t < start || t > start + length) return 0f;
        float x = (t - start) / length;      // 0 -> 1 across the thump
        return Mathf.Sin(x * Mathf.PI);      // smooth up and down
    }
}
