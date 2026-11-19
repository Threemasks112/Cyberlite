using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

// Plays the level music, and crossfades to the boss music when the player walks into the boss room.
// Put it on any object in the game scene (for example GameMasterTESTER).
public class MusicManager : MonoBehaviour
{
    [Header("Tracks")]
    [Tooltip("Plays from the start of the run")]
    [SerializeField] private AudioClip levelMusic;
    [Tooltip("Fades in when the boss room loads")]
    [SerializeField] private AudioClip bossMusic;
    [Tooltip("Optional. Fades in when the boss dies. Leave empty to just fade the boss music out")]
    [SerializeField] private AudioClip victoryMusic;

    [Header("Mixing")]
    [Tooltip("Drag the Music group from MasterMixer here so the Music slider controls it")]
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
    [Tooltip("Seconds the old song takes to fade out while the new one fades in")]
    [SerializeField] private float crossfadeLength = 2.5f;

    // Two sources, so one can fade out while the other fades in
    private AudioSource[] sources;
    private int current;
    private Coroutine fadeRoutine;
    private MapGenerator map;

    private void Awake()
    {
        sources = new[] { CreateSource(), CreateSource() };
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.outputAudioMixerGroup = musicGroup;
        return source;
    }

    private void Start()
    {
        map = MapGenerator.Instance != null ? MapGenerator.Instance : FindFirstObjectByType<MapGenerator>();
        if (map != null) map.RoomEntered += HandleRoomEntered;

        BossAI.BossDefeated += HandleBossDefeated;

        // The start room has already loaded by now in most cases, so the run music starts here
        bool alreadyInBossRoom = map != null && map.IsBossDepth(map.Depth);
        PlayNow(alreadyInBossRoom ? bossMusic : levelMusic);
    }

    private void OnDestroy()
    {
        if (map != null) map.RoomEntered -= HandleRoomEntered;
        BossAI.BossDefeated -= HandleBossDefeated;
    }

    private void HandleRoomEntered(Room room, int depth)
    {
        if (map != null && map.IsBossDepth(depth)) CrossfadeTo(bossMusic);
    }

    private void HandleBossDefeated()
    {
        CrossfadeTo(victoryMusic); // with no victory track this just fades out
    }

    // Starts a song at full volume straight away, without a fade
    private void PlayNow(AudioClip clip)
    {
        if (clip == null) return;

        AudioSource source = sources[current];
        source.clip = clip;
        source.volume = volume;
        source.Play();
    }

    public void CrossfadeTo(AudioClip clip)
    {
        AudioSource playing = sources[current];
        if (clip != null && playing.clip == clip && playing.isPlaying) return;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(clip));
    }

    private IEnumerator Crossfade(AudioClip clip)
    {
        AudioSource from = sources[current];
        current = 1 - current;
        AudioSource to = sources[current];

        float fromStart = from.volume;
        float toStart = 0f;

        to.Stop();
        to.volume = 0f;
        to.clip = clip;
        if (clip != null) to.Play();

        // Unscaled time, so the fade keeps going while the game is paused or the level up screen is open
        float elapsed = 0f;
        while (elapsed < crossfadeLength)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / crossfadeLength);
            from.volume = Mathf.Lerp(fromStart, 0f, t);
            if (clip != null) to.volume = Mathf.Lerp(toStart, volume, t);
            yield return null;
        }

        from.Stop();
        from.volume = 0f;
        if (clip != null) to.volume = volume;
        fadeRoutine = null;
    }
}
