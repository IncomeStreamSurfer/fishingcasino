using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// CasinoAudioManager - Manages casino-themed sound effects for the fishing game.
/// Provides exciting audio feedback for fish catches based on rarity, gold deposits, and game events.
/// Uses procedural audio generation for all sounds.
/// </summary>
public class CasinoAudioManager : MonoBehaviour
{
    public static CasinoAudioManager Instance { get; private set; }

    [Header("Volume Settings")]
    [Range(0f, 1f)] public float masterVolume = 1.0f;
    [Range(0f, 1f)] public float winSoundsVolume = 0.9f;
    [Range(0f, 1f)] public float ambientVolume = 0.5f;

    // Audio sources for different sound categories
    private AudioSource winSource;
    private AudioSource coinSource;
    private AudioSource ambientSource;
    private AudioSource uiSource;

    // Cached audio clips (procedurally generated)
    private AudioClip bigWinClip;          // Epic/Legendary fish - jackpot sound
    private AudioClip mediumWinClip;       // Rare fish - coin pile sound
    private AudioClip smallWinClip;        // Common/Uncommon - coin clink
    private AudioClip goldDepositClip;     // Depositing gold with Pete
    private AudioClip gameOverClip;        // Dramatic loss sound
    private AudioClip sessionStartClip;    // Casino welcome jingle
    private AudioClip slotMachineClip;     // Slot machine spin for anticipation
    private AudioClip coinDropClip;        // Single coin drop
    private AudioClip coinShowerClip;      // Multiple coins falling
    private AudioClip cashRegisterClip;    // Cash register cha-ching
    private AudioClip mythicWinClip;       // Ultra-rare mythic catch

    // State tracking to prevent audio overlap
    private bool isPlayingBigWin = false;
    private float lastWinTime = 0f;
    private const float WIN_SOUND_COOLDOWN = 0.5f;

    /// <summary>
    /// Auto-create the casino audio manager when the game starts if it doesn't exist
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateInstance()
    {
        if (Instance == null)
        {
            Debug.Log("[CasinoAudioManager] Auto-creating instance at runtime");
            GameObject go = new GameObject("CasinoAudioManager");
            go.AddComponent<CasinoAudioManager>();
        }
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[CasinoAudioManager] Instance registered");
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        CreateAudioSources();
        GenerateAllAudioClips();
        Debug.Log("[CasinoAudioManager] Casino audio system initialized");
    }

    void CreateAudioSources()
    {
        // Win sounds (priority for big wins)
        winSource = gameObject.AddComponent<AudioSource>();
        winSource.loop = false;
        winSource.spatialBlend = 0f; // 2D sound
        winSource.priority = 10; // High priority
        winSource.playOnAwake = false;

        // Coin sounds
        coinSource = gameObject.AddComponent<AudioSource>();
        coinSource.loop = false;
        coinSource.spatialBlend = 0f;
        coinSource.priority = 50;
        coinSource.playOnAwake = false;

        // Ambient casino sounds
        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.loop = true;
        ambientSource.spatialBlend = 0f;
        ambientSource.priority = 128;
        ambientSource.playOnAwake = false;

        // UI sounds
        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.loop = false;
        uiSource.spatialBlend = 0f;
        uiSource.priority = 32;
        uiSource.playOnAwake = false;
    }

    void GenerateAllAudioClips()
    {
        // Generate all casino sound effects
        bigWinClip = GenerateBigWinSound();
        mediumWinClip = GenerateMediumWinSound();
        smallWinClip = GenerateSmallWinSound();
        goldDepositClip = GenerateGoldDepositSound();
        gameOverClip = GenerateGameOverSound();
        sessionStartClip = GenerateSessionStartSound();
        slotMachineClip = GenerateSlotMachineSound();
        coinDropClip = GenerateCoinDropSound();
        coinShowerClip = GenerateCoinShowerSound();
        cashRegisterClip = GenerateCashRegisterSound();
        mythicWinClip = GenerateMythicWinSound();
    }

    // === PUBLIC METHODS FOR PLAYING SOUNDS ===

    /// <summary>
    /// Play win sound based on fish rarity
    /// </summary>
    public void PlayWinSound(Rarity rarity)
    {
        // Prevent overlapping win sounds
        if (Time.time - lastWinTime < WIN_SOUND_COOLDOWN && rarity < Rarity.Epic)
        {
            return;
        }
        lastWinTime = Time.time;

        float volume = winSoundsVolume * masterVolume;

        switch (rarity)
        {
            case Rarity.Common:
                PlaySmallWin();
                break;
            case Rarity.Uncommon:
                PlaySmallWin();
                // Add extra coin clink for uncommon
                StartCoroutine(DelayedCoinDrop(0.15f));
                break;
            case Rarity.Rare:
                PlayMediumWin();
                break;
            case Rarity.Epic:
                PlayBigWin();
                break;
            case Rarity.Legendary:
                PlayBigWin();
                // Layer extra effects for legendary
                StartCoroutine(DelayedCashRegister(0.5f));
                break;
            case Rarity.Mythic:
                PlayMythicWin();
                break;
        }

        Debug.Log($"[CasinoAudioManager] Playing win sound for {rarity} fish");
    }

    /// <summary>
    /// Play small win sound (common fish catch)
    /// </summary>
    public void PlaySmallWin()
    {
        if (smallWinClip != null)
        {
            coinSource.volume = winSoundsVolume * masterVolume * 0.6f;
            coinSource.pitch = Random.Range(0.95f, 1.05f);
            coinSource.PlayOneShot(smallWinClip);
        }
    }

    /// <summary>
    /// Play medium win sound (rare fish catch)
    /// </summary>
    public void PlayMediumWin()
    {
        if (mediumWinClip != null)
        {
            coinSource.volume = winSoundsVolume * masterVolume * 0.8f;
            coinSource.pitch = Random.Range(0.98f, 1.02f);
            coinSource.PlayOneShot(mediumWinClip);
        }
    }

    /// <summary>
    /// Play big win sound (epic/legendary fish catch) - loud and exciting!
    /// </summary>
    public void PlayBigWin()
    {
        if (bigWinClip != null && !isPlayingBigWin)
        {
            StartCoroutine(PlayBigWinSequence());
        }
    }

    IEnumerator PlayBigWinSequence()
    {
        isPlayingBigWin = true;

        // Slot machine anticipation
        if (slotMachineClip != null)
        {
            winSource.volume = winSoundsVolume * masterVolume * 0.7f;
            winSource.PlayOneShot(slotMachineClip);
        }

        yield return new WaitForSeconds(0.3f);

        // Main jackpot sound
        winSource.volume = winSoundsVolume * masterVolume;
        winSource.pitch = 1f;
        winSource.PlayOneShot(bigWinClip);

        // Coin shower layered on top
        yield return new WaitForSeconds(0.4f);
        if (coinShowerClip != null)
        {
            coinSource.volume = winSoundsVolume * masterVolume * 0.8f;
            coinSource.PlayOneShot(coinShowerClip);
        }

        yield return new WaitForSeconds(2f);
        isPlayingBigWin = false;
    }

    /// <summary>
    /// Play mythic win sound - the ultimate celebration!
    /// </summary>
    public void PlayMythicWin()
    {
        if (mythicWinClip != null)
        {
            StartCoroutine(PlayMythicWinSequence());
        }
    }

    IEnumerator PlayMythicWinSequence()
    {
        isPlayingBigWin = true;

        // Build anticipation with slot machine
        if (slotMachineClip != null)
        {
            winSource.volume = winSoundsVolume * masterVolume * 0.8f;
            winSource.PlayOneShot(slotMachineClip);
        }

        yield return new WaitForSeconds(0.5f);

        // Epic mythic fanfare
        winSource.volume = winSoundsVolume * masterVolume;
        winSource.PlayOneShot(mythicWinClip);

        // Multiple coin showers
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(0.6f);
            if (coinShowerClip != null)
            {
                coinSource.pitch = Random.Range(0.9f, 1.1f);
                coinSource.PlayOneShot(coinShowerClip, 0.7f);
            }
        }

        // Final cash register
        yield return new WaitForSeconds(0.3f);
        if (cashRegisterClip != null)
        {
            uiSource.PlayOneShot(cashRegisterClip, winSoundsVolume * masterVolume);
        }

        yield return new WaitForSeconds(2f);
        isPlayingBigWin = false;
    }

    /// <summary>
    /// Play gold deposit sound (when depositing with Pete)
    /// </summary>
    public void PlayGoldDeposit()
    {
        if (goldDepositClip != null)
        {
            uiSource.volume = winSoundsVolume * masterVolume * 0.9f;
            uiSource.PlayOneShot(goldDepositClip);
            Debug.Log("[CasinoAudioManager] Playing gold deposit sound");
        }
    }

    /// <summary>
    /// Play game over sound (player death/loss)
    /// </summary>
    public void PlayGameOver()
    {
        if (gameOverClip != null)
        {
            winSource.volume = masterVolume;
            winSource.PlayOneShot(gameOverClip);
            Debug.Log("[CasinoAudioManager] Playing game over sound");
        }
    }

    /// <summary>
    /// Play session start sound (casino welcome)
    /// </summary>
    public void PlaySessionStart()
    {
        if (sessionStartClip != null)
        {
            uiSource.volume = masterVolume * 0.8f;
            uiSource.PlayOneShot(sessionStartClip);
            Debug.Log("[CasinoAudioManager] Playing session start sound");
        }
    }

    /// <summary>
    /// Play cash register sound
    /// </summary>
    public void PlayCashRegister()
    {
        if (cashRegisterClip != null)
        {
            uiSource.volume = winSoundsVolume * masterVolume;
            uiSource.PlayOneShot(cashRegisterClip);
        }
    }

    /// <summary>
    /// Play single coin drop sound
    /// </summary>
    public void PlayCoinDrop()
    {
        if (coinDropClip != null)
        {
            coinSource.pitch = Random.Range(0.9f, 1.1f);
            coinSource.PlayOneShot(coinDropClip, winSoundsVolume * masterVolume * 0.5f);
        }
    }

    IEnumerator DelayedCoinDrop(float delay)
    {
        yield return new WaitForSeconds(delay);
        PlayCoinDrop();
    }

    IEnumerator DelayedCashRegister(float delay)
    {
        yield return new WaitForSeconds(delay);
        PlayCashRegister();
    }

    // === PROCEDURAL AUDIO GENERATION ===

    /// <summary>
    /// Generate BIG WIN sound - loud, exciting jackpot/cash register sound!
    /// </summary>
    AudioClip GenerateBigWinSound()
    {
        int sampleRate = 44100;
        float duration = 2.5f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Jackpot consists of:
        // 1. Initial impact burst
        // 2. Ascending bells/chimes
        // 3. Coin cascade
        // 4. Triumphant fanfare

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Part 1: Impact burst (0-0.2s)
            if (t < 0.2f)
            {
                float impactEnv = Mathf.Exp(-t * 15f);
                sample += Mathf.Sin(t * 150f * Mathf.PI * 2f) * impactEnv * 0.5f; // Low boom
                sample += Random.Range(-0.3f, 0.3f) * impactEnv; // Noise burst
            }

            // Part 2: Ascending bells (0.1-1.5s)
            if (t >= 0.1f && t < 1.5f)
            {
                float bellT = t - 0.1f;
                float[] bellFreqs = { 800f, 1000f, 1200f, 1500f, 1800f, 2200f };
                int bellIndex = Mathf.Min((int)(bellT / 0.2f), bellFreqs.Length - 1);
                float bellLocalT = bellT - bellIndex * 0.2f;

                float bellEnv = Mathf.Exp(-bellLocalT * 8f);
                float bellFreq = bellFreqs[bellIndex];

                // Bell tone with harmonics
                sample += Mathf.Sin(t * bellFreq * Mathf.PI * 2f) * bellEnv * 0.3f;
                sample += Mathf.Sin(t * bellFreq * 2.5f * Mathf.PI * 2f) * bellEnv * 0.15f;
                sample += Mathf.Sin(t * bellFreq * 4f * Mathf.PI * 2f) * bellEnv * 0.08f;
            }

            // Part 3: Coin cascade (0.3-2.0s)
            if (t >= 0.3f && t < 2.0f)
            {
                float coinT = t - 0.3f;
                // Multiple coin impacts
                for (int c = 0; c < 20; c++)
                {
                    float coinTime = c * 0.08f;
                    if (coinT >= coinTime && coinT < coinTime + 0.15f)
                    {
                        float localT = coinT - coinTime;
                        float coinFreq = 2500f + (c % 5) * 400f;
                        float coinEnv = Mathf.Exp(-localT * 25f);
                        sample += Mathf.Sin(localT * coinFreq * Mathf.PI * 2f) * coinEnv * 0.12f;
                    }
                }
            }

            // Part 4: Triumphant brass fanfare (1.0-2.5s)
            if (t >= 1.0f)
            {
                float fanfareT = t - 1.0f;
                float[] fanfareNotes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
                int noteIndex = Mathf.Min((int)(fanfareT / 0.35f), fanfareNotes.Length - 1);
                float noteT = fanfareT - noteIndex * 0.35f;

                float fanfareEnv = Mathf.Sin(Mathf.Clamp01(noteT / 0.35f) * Mathf.PI);
                float freq = fanfareNotes[noteIndex];

                // Brass-like timbre
                sample += Mathf.Sin(t * freq * Mathf.PI * 2f) * fanfareEnv * 0.25f;
                sample += Mathf.Sin(t * freq * 2f * Mathf.PI * 2f) * fanfareEnv * 0.12f;
                sample += Mathf.Sin(t * freq * 3f * Mathf.PI * 2f) * fanfareEnv * 0.06f;
            }

            // Overall envelope
            float globalEnv = t < 0.1f ? t / 0.1f : (t > 2.2f ? (2.5f - t) / 0.3f : 1f);
            samples[i] = Mathf.Clamp(sample * globalEnv * 0.6f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("BigWin", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate medium win sound - satisfying coin pile sound
    /// </summary>
    AudioClip GenerateMediumWinSound()
    {
        int sampleRate = 44100;
        float duration = 1.2f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Multiple coin impacts in sequence
            for (int c = 0; c < 8; c++)
            {
                float coinTime = c * 0.1f + Random.Range(0f, 0.02f);
                if (t >= coinTime && t < coinTime + 0.2f)
                {
                    float localT = t - coinTime;
                    float coinFreq = 2000f + (c % 4) * 500f;
                    float coinEnv = Mathf.Exp(-localT * 15f);

                    // Metallic coin sound
                    sample += Mathf.Sin(localT * coinFreq * Mathf.PI * 2f) * coinEnv * 0.25f;
                    sample += Mathf.Sin(localT * coinFreq * 2.5f * Mathf.PI * 2f) * coinEnv * 0.1f;
                }
            }

            // Chime overlay
            float chimeEnv = Mathf.Exp(-t * 4f);
            sample += Mathf.Sin(t * 1200f * Mathf.PI * 2f) * chimeEnv * 0.15f;
            sample += Mathf.Sin(t * 1500f * Mathf.PI * 2f) * chimeEnv * 0.1f;

            samples[i] = Mathf.Clamp(sample * 0.7f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("MediumWin", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate small win sound - subtle coin clink
    /// </summary>
    AudioClip GenerateSmallWinSound()
    {
        int sampleRate = 44100;
        float duration = 0.4f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;

            // Simple metallic clink
            float envelope = Mathf.Exp(-t * 12f);
            float sample = Mathf.Sin(t * 2800f * Mathf.PI * 2f) * envelope;
            sample += Mathf.Sin(t * 3500f * Mathf.PI * 2f) * envelope * 0.4f;
            sample += Mathf.Sin(t * 4200f * Mathf.PI * 2f) * envelope * 0.2f;

            samples[i] = sample * 0.5f;
        }

        AudioClip clip = AudioClip.Create("SmallWin", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate gold deposit sound - satisfying bank deposit
    /// </summary>
    AudioClip GenerateGoldDepositSound()
    {
        int sampleRate = 44100;
        float duration = 1.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Coin insertion sound
            if (t < 0.15f)
            {
                float insertEnv = Mathf.Exp(-t * 20f);
                sample += Mathf.Sin(t * 1500f * Mathf.PI * 2f) * insertEnv;
            }

            // Mechanical click
            if (t >= 0.1f && t < 0.2f)
            {
                float clickT = t - 0.1f;
                float clickEnv = Mathf.Exp(-clickT * 50f);
                sample += Random.Range(-0.5f, 0.5f) * clickEnv;
            }

            // Confirmation chime (ascending)
            if (t >= 0.2f)
            {
                float chimeT = t - 0.2f;
                float[] notes = { 880f, 1100f, 1320f };
                int noteIdx = Mathf.Min((int)(chimeT / 0.15f), notes.Length - 1);
                float noteT = chimeT - noteIdx * 0.15f;

                float chimeEnv = Mathf.Exp(-noteT * 6f);
                sample += Mathf.Sin(t * notes[noteIdx] * Mathf.PI * 2f) * chimeEnv * 0.5f;
            }

            samples[i] = Mathf.Clamp(sample * 0.6f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("GoldDeposit", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate game over sound - dramatic loss
    /// </summary>
    AudioClip GenerateGameOverSound()
    {
        int sampleRate = 44100;
        float duration = 2.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Descending ominous tone
            float descFreq = 200f - t * 80f;
            float descEnv = 1f - t / duration;
            sample += Mathf.Sin(t * descFreq * Mathf.PI * 2f) * descEnv * 0.4f;

            // Dissonant chord
            if (t < 1.5f)
            {
                float disEnv = Mathf.Exp(-t * 2f);
                sample += Mathf.Sin(t * 185f * Mathf.PI * 2f) * disEnv * 0.2f; // Minor second
                sample += Mathf.Sin(t * 220f * Mathf.PI * 2f) * disEnv * 0.2f;
                sample += Mathf.Sin(t * 260f * Mathf.PI * 2f) * disEnv * 0.15f; // Tritone
            }

            // Coin drain sound (descending plinks)
            if (t > 0.5f && t < 1.8f)
            {
                float drainT = t - 0.5f;
                int plinkNum = (int)(drainT * 8f);
                float plinkLocalT = (drainT * 8f) % 1f * 0.1f;
                float plinkFreq = 3000f - plinkNum * 200f;
                float plinkEnv = Mathf.Exp(-plinkLocalT * 30f);
                sample += Mathf.Sin(plinkLocalT * plinkFreq * Mathf.PI * 2f) * plinkEnv * 0.15f;
            }

            samples[i] = Mathf.Clamp(sample * 0.7f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("GameOver", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate session start sound - casino welcome jingle
    /// </summary>
    AudioClip GenerateSessionStartSound()
    {
        int sampleRate = 44100;
        float duration = 2.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Happy ascending arpeggio with shimmer
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f }; // C5, E5, G5, C6, E6
        float noteTime = 0.25f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Ascending arpeggio
            int noteIndex = Mathf.Min((int)(t / noteTime), notes.Length - 1);
            float noteT = t - noteIndex * noteTime;

            float bellEnv = Mathf.Exp(-noteT * 5f);
            float freq = notes[noteIndex];

            // Bell-like tone
            sample += Mathf.Sin(t * freq * Mathf.PI * 2f) * bellEnv * 0.3f;
            sample += Mathf.Sin(t * freq * 2f * Mathf.PI * 2f) * bellEnv * 0.15f;
            sample += Mathf.Sin(t * freq * 3f * Mathf.PI * 2f) * bellEnv * 0.08f;
            sample += Mathf.Sin(t * freq * 4.2f * Mathf.PI * 2f) * bellEnv * 0.05f; // Inharmonic for bell character

            // Shimmer overlay
            float shimmer = Mathf.Sin(t * 15f * Mathf.PI * 2f) * 0.1f;
            sample *= (1f + shimmer);

            // Final chord sustain
            if (t > 1.2f)
            {
                float sustainEnv = Mathf.Exp(-(t - 1.2f) * 2f);
                sample += Mathf.Sin(t * 523.25f * Mathf.PI * 2f) * sustainEnv * 0.1f;
                sample += Mathf.Sin(t * 659.25f * Mathf.PI * 2f) * sustainEnv * 0.1f;
                sample += Mathf.Sin(t * 783.99f * Mathf.PI * 2f) * sustainEnv * 0.1f;
            }

            samples[i] = Mathf.Clamp(sample * 0.6f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("SessionStart", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate slot machine spinning sound for anticipation
    /// </summary>
    AudioClip GenerateSlotMachineSound()
    {
        int sampleRate = 44100;
        float duration = 0.8f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;

            // Spinning reel click sounds
            float clickRate = 30f - t * 25f; // Slowing down
            float clickPhase = t * clickRate;
            float click = Mathf.Abs(Mathf.Sin(clickPhase * Mathf.PI * 2f)) > 0.95f ? 1f : 0f;

            float clickEnv = Mathf.Exp(-((t * clickRate) % 1f) * 20f);
            float sample = click * clickEnv * 0.4f;

            // Add mechanical whir
            sample += Mathf.Sin(t * (200f - t * 150f) * Mathf.PI * 2f) * 0.1f;

            samples[i] = Mathf.Clamp(sample, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("SlotMachine", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate single coin drop sound
    /// </summary>
    AudioClip GenerateCoinDropSound()
    {
        int sampleRate = 44100;
        float duration = 0.3f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;

            float envelope = Mathf.Exp(-t * 15f);
            float sample = Mathf.Sin(t * 3200f * Mathf.PI * 2f) * envelope;
            sample += Mathf.Sin(t * 4000f * Mathf.PI * 2f) * envelope * 0.5f;
            sample += Mathf.Sin(t * 5200f * Mathf.PI * 2f) * envelope * 0.25f;

            samples[i] = sample * 0.5f;
        }

        AudioClip clip = AudioClip.Create("CoinDrop", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate coin shower/cascade sound
    /// </summary>
    AudioClip GenerateCoinShowerSound()
    {
        int sampleRate = 44100;
        float duration = 1.5f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Pre-generate random coin timings
        System.Random rng = new System.Random(12345);

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Many overlapping coin impacts
            for (int c = 0; c < 40; c++)
            {
                float coinTime = c * 0.035f + (c % 3) * 0.01f;
                if (t >= coinTime && t < coinTime + 0.15f)
                {
                    float localT = t - coinTime;
                    float coinFreq = 2200f + (c % 7) * 400f;
                    float coinEnv = Mathf.Exp(-localT * 20f);
                    sample += Mathf.Sin(localT * coinFreq * Mathf.PI * 2f) * coinEnv * 0.08f;
                }
            }

            // Overall envelope for shower effect
            float showerEnv = Mathf.Sin(t / duration * Mathf.PI);
            samples[i] = Mathf.Clamp(sample * showerEnv * 0.8f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("CoinShower", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate cash register "cha-ching" sound
    /// </summary>
    AudioClip GenerateCashRegisterSound()
    {
        int sampleRate = 44100;
        float duration = 0.6f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Mechanical "cha" part
            if (t < 0.15f)
            {
                float chaEnv = Mathf.Exp(-t * 30f);
                sample += Random.Range(-0.5f, 0.5f) * chaEnv; // Noise burst
                sample += Mathf.Sin(t * 800f * Mathf.PI * 2f) * chaEnv * 0.3f;
            }

            // Bell "ching" part
            if (t >= 0.1f)
            {
                float chingT = t - 0.1f;
                float chingEnv = Mathf.Exp(-chingT * 8f);

                // High bell tone
                sample += Mathf.Sin(t * 2400f * Mathf.PI * 2f) * chingEnv * 0.4f;
                sample += Mathf.Sin(t * 3000f * Mathf.PI * 2f) * chingEnv * 0.2f;
                sample += Mathf.Sin(t * 4800f * Mathf.PI * 2f) * chingEnv * 0.1f;
            }

            samples[i] = Mathf.Clamp(sample * 0.7f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("CashRegister", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Generate ultra-epic mythic win sound
    /// </summary>
    AudioClip GenerateMythicWinSound()
    {
        int sampleRate = 44100;
        float duration = 4.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            // Part 1: Ethereal rising drone (0-1s)
            if (t < 1.0f)
            {
                float droneFreq = 100f + t * 200f;
                float droneEnv = t;
                sample += Mathf.Sin(t * droneFreq * Mathf.PI * 2f) * droneEnv * 0.3f;
                sample += Mathf.Sin(t * droneFreq * 1.5f * Mathf.PI * 2f) * droneEnv * 0.15f;

                // Shimmer
                float shimmer = Mathf.Sin(t * 8f * Mathf.PI * 2f) * 0.3f;
                sample *= (1f + shimmer);
            }

            // Part 2: Massive impact and fanfare (1-2.5s)
            if (t >= 0.9f && t < 2.5f)
            {
                float fanfareT = t - 0.9f;

                // Impact
                if (fanfareT < 0.2f)
                {
                    float impactEnv = Mathf.Exp(-fanfareT * 10f);
                    sample += Mathf.Sin(fanfareT * 80f * Mathf.PI * 2f) * impactEnv * 0.6f;
                    sample += Random.Range(-0.3f, 0.3f) * impactEnv;
                }

                // Triumphant brass chord
                float[] chordFreqs = { 261.63f, 329.63f, 392f, 523.25f, 659.25f };
                float chordEnv = Mathf.Sin(Mathf.Clamp01(fanfareT / 1.5f) * Mathf.PI);

                foreach (float freq in chordFreqs)
                {
                    sample += Mathf.Sin(t * freq * Mathf.PI * 2f) * chordEnv * 0.15f;
                    sample += Mathf.Sin(t * freq * 2f * Mathf.PI * 2f) * chordEnv * 0.05f;
                }
            }

            // Part 3: Heavenly choir/bells (2-4s)
            if (t >= 2.0f)
            {
                float choirT = t - 2.0f;
                float choirEnv = Mathf.Exp(-choirT * 0.8f);

                // Angelic high tones
                sample += Mathf.Sin(t * 1046.5f * Mathf.PI * 2f) * choirEnv * 0.2f;
                sample += Mathf.Sin(t * 1318.51f * Mathf.PI * 2f) * choirEnv * 0.15f;
                sample += Mathf.Sin(t * 1567.98f * Mathf.PI * 2f) * choirEnv * 0.1f;

                // Slight vibrato
                float vibrato = Mathf.Sin(t * 5f * Mathf.PI * 2f) * 0.02f;
                sample *= (1f + vibrato);

                // Sparkling bells
                if ((int)(choirT * 10f) % 2 == 0)
                {
                    float bellT = (choirT * 10f) % 1f * 0.1f;
                    float bellEnv = Mathf.Exp(-bellT * 30f);
                    sample += Mathf.Sin(bellT * 4000f * Mathf.PI * 2f) * bellEnv * 0.1f;
                }
            }

            // Global envelope
            float globalEnv = t < 0.1f ? t / 0.1f : (t > 3.5f ? (4f - t) / 0.5f : 1f);
            samples[i] = Mathf.Clamp(sample * globalEnv * 0.5f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("MythicWin", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
