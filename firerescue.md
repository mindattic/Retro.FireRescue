Skip to main contentAccessibility help
AI Mode
All
Shopping
Videos
Short videos
More




Fire, a 1980 video game
Fire (Video Game 1980) - IMDbFire is a 1980 handheld LCD video game developed and published by Nintendo as part of its Game & Watch (Silver series) line, released on July 31, 1980.


Nintendo | Fandom
 
+1
Overview & Gameplay
Premise: You control two firemen holding a stretcher or life net to bounce people jumping out of a burning building across the screen toward an ambulance.
Scoring & Risk: Each catch awards a point, and falling speeds ramp up as more evacuees jump. Missing a person counts as a miss (three misses end the run), with Game B raising the difficulty by having people jump from two floors.
Milestones: Reaching 200 and 500 points clears misses and briefly freezes jumpers to give you breathing room.


IMDb
 
+3
Releases & Quirks
Sales & Re-releases: Estimated at around 1 million units worldwide for the Silver edition, followed by a Wide Screen re-release (December 1981) with an estimated 200,000 additional units.
Mirrored Layout: The original LCD production ended up horizontally mirrored compared to Nintendo's intended layout—a quirk later referenced in the Game & Watch Gallery compilations.
Hardware Specs: The Fire page on Nintendo Fandom lists technical details like dimensions, weight, battery types, and operating specs.


GameTrack
 
+2
See how the Silver unit looks, boots up, and plays in practice:

6:33
Fire - Game & Watch Month (#01)
5.4K views · 6 years ago

YouTube · The Game Display

11m
Nintendo Game & Watch - FIRE (RC-04) Unboxing and ...
3.2K views · 4 years ago

YouTube · MasterAbbott's Collection of Geekiness

14m
Nintendo Game & Watch: Fire (Silver) MAME Gameplay
1.6K views · 3 years ago

YouTube · MAME-FAN
If you're looking for something specific about Fire, let me know:
Version (1980 Silver, 1981 Wide Screen, or Game & Watch Gallery remakes)
Goal (history/trivia, scoring rules, emulation/MAME notes, or collecting)







+3

Nintendo | Fandom
Fire | Nintendo | Fandom
# Fire | Nintendo | Fandom Fire | Nintendo | Fandom ## Global Preferences Appearance * Light * Dark * Wiki Preset ### New to Fando...


Super Mario Wiki
Fire (Game & Watch) - Super Mario Wiki, the Mario encyclopedia
# Fire (Game & Watch) Fire (Game & Watch) - Super Mario Wiki, the Mario encyclopedia # Fire (Game & Watch) * Article Not to be con...


IMDb
Fire (Video Game 1980) - IMDb
Fire: People jump out of a burning building and fall down to get rescued. The player, controlling two men carrying a life net, mus...

create in Unity 7
To recreate the 1980 LCD handheld Fire in Unity 7 (now in Preview with CoreCLR, .NET 10, and URP as the default pipeline), model it as a discrete-step state machine rather than a physics simulation. Original Game & Watch titles work by toggling fixed screen segments on a rhythmic tick.


YouTube
·hirudov
 
+2
1. Project Setup in Unity 7
Template: Start with a 2D URP template (the Built-in Render Pipeline is removed in Unity 7).
Visual Authenticity: Set your background to a warm matte gray/beige (#B8B49E) to mimic the reflective LCD backing. Create sprites for every jumper pose, the 3 stretcher positions, and the 3 miss icons.
LCD Ghosting & Shadow: Duplicate each active sprite slightly offset (+0.05 X, -0.05 Y) with low alpha (~0.12) to simulate the faint shadow cast onto the backplate, and keep inactive segments at ~0.04 alpha so the "printed" LCD tracks remain faintly visible. 
2. Core Data Model (Discrete Tracks)
In Fire, jumpers follow fixed parabolic paths across 3 bounce zones (Left, Center, Right) before landing in the ambulance. Instead of Rigidbody2D, define the trajectory as an ordered array of screen positions (Transform[] or SpriteRenderer[]). 
Track Array: Define ~18–21 sequential LCD frames representing the entire arc from the building window, down to Bounce Zone 0, arcing up and down to Bounce Zone 1, arcing up and down to Bounce Zone 2, and finally into the ambulance.
Catch Indices: Flag the exact frame indices where a jumper hits the ground if the stretcher isn't there (e.g., indices 4, 11, and 18 corresponding to stretcher positions 0, 1, and 2).
Game B Variation: Add a second spawn entry offset (index 2 or higher floor window) so jumpers enter the shared bounce track at different phases. 
3. Core Game Loop Script (FireGameManager.cs)
Using C# 14 / .NET 10 features available in Unity 7, keep the logic driven by a deterministic tick timer: 
csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class FireGameManager : MonoBehaviour
{
    [Header("LCD Segment References")]
    [SerializeField] private GameObject[] stretcherPositions; // 3 positions: Left, Center, Right
    [SerializeField] private SpriteRenderer[] jumperTrackSegments; // Sequential LCD frames
    [SerializeField] private GameObject[] missIcons; // 3 miss indicators
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Rules & Timing")]
    [SerializeField] private int[] catchIndices = [4, 11, 18]; // Ground-level frames
    [SerializeField] private float baseTickInterval = 0.45f;

    private int _stretcherIndex = 0;
    private int _score = 0;
    private int _misses = 0;
    private float _tickTimer = 0f;
    private bool _isGameOver = false;

    // Stores the current track index of each active jumper
    private readonly List<int> _activeJumpers = [];

    private void Start()
    {
        UpdateStretcherVisuals();
        UpdateHUD();
        SpawnJumper();
    }

    private void Update()
    {
        if (_isGameOver) return;

        HandleInput();

        _tickTimer += Time.deltaTime;
        float currentSpeed = Mathf.Max(0.14f, baseTickInterval - (_score * 0.0015f));

        if (_tickTimer >= currentSpeed)
        {
            _tickTimer = 0f;
            AdvanceTick();
        }
    }

    private void HandleInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
        {
            _stretcherIndex = Mathf.Max(0, _stretcherIndex - 1);
            UpdateStretcherVisuals();
        }
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
        {
            _stretcherIndex = Mathf.Min(stretcherPositions.Length - 1, _stretcherIndex + 1);
            UpdateStretcherVisuals();
        }
    }

    private void AdvanceTick()
    {
        for (int i = _activeJumpers.Count - 1; i >= 0; i--)
        {
            int pos = _activeJumpers[i];

            // Check if jumper is currently at a bounce/catch frame
            int requiredStretcher = System.Array.IndexOf(catchIndices, pos);
            if (requiredStretcher != -1)
            {
                if (_stretcherIndex == requiredStretcher)
                {
                    AddScore(1); // Safe bounce
                }
                else
                {
                    RegisterMiss();
                    _activeJumpers.RemoveAt(i);
                    continue;
                }
            }

            // Advance to next LCD frame
            pos++;
            if (pos >= jumperTrackSegments.Length)
            {
                AddScore(1); // Reached ambulance
                _activeJumpers.RemoveAt(i);
            }
            else
            {
                _activeJumpers[i] = pos;
            }
        }

        // Spawn logic (ensure no two jumpers overlap on the exact same frame)
        if (_activeJumpers.Count == 0 || (_activeJumpers[^1] > 4 && Random.value < 0.35f))
        {
            SpawnJumper();
        }

        RenderTrack();
    }

    private void SpawnJumper() => _activeJumpers.Add(0);

    private void AddScore(int points)
    {
        _score = Mathf.Min(999, _score + points);

        // Authentic 200 and 500 point miss-clear milestones
        if (_score is 200 or 500)
        {
            _misses = 0;
        }
        UpdateHUD();
    }

    private void RegisterMiss()
    {
        _misses++;
        UpdateHUD();

        if (_misses >= 3)
        {
            _isGameOver = true;
            // Trigger crash animation & game over state
        }
    }

    private void UpdateStretcherVisuals()
    {
        for (int i = 0; i < stretcherPositions.Length; i++)
            stretcherPositions[i].SetActive(i == _stretcherIndex);
    }

    private void RenderTrack()
    {
        // Dim all segments to faint inactive LCD state
        foreach (var seg in jumperTrackSegments)
            seg.color = new Color(0.1f, 0.1f, 0.1f, 0.05f);

        // Illuminate active segments
        foreach (int idx in _activeJumpers)
            jumperTrackSegments[idx].color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
    }

    private void UpdateHUD()
    {
        scoreText.text = _score.ToString("D3");
        for (int i = 0; i < missIcons.Length; i++)
            missIcons[i].SetActive(i < _misses);
    }
}
Use code with caution.
4. Audio & Polish Details
Piezo Beep Audio: Generate short procedural square-wave clips (440Hz for movement, 880Hz for a bounce, 1200Hz double-beep for ambulance rescue, and a low 150Hz buzz for a miss) via AudioClip.Create so you don't even need external .wav files.
Staggered Multi-Jumper Ticks: On the original hardware, multiple jumpers don't always tick simultaneously—each active jumper runs its own sub-timer or alternates ticks so the player isn't forced to be in two places on the exact same frame. Adding a simple spacing check (nextPos != otherJumperPos) prevents impossible overlapping drops.
URP Post-Processing: Add a subtle Vignette and a custom URP Full-Screen Renderer Feature for plastic screen reflection or bezel framing if you want to display the full silver handheld casing around the viewport.
If you want to expand on this setup, let me know which area to build out next:
Procedural Piezo Audio (C# square-wave generator for authentic Game & Watch beeps)
Anti-Overlap Spawner & Game B (multi-floor spawn logic and fair-spacing algorithms)
Handheld Casing & Shader (URP LCD drop-shadow shader and clickable left/right bezel buttons)








+1

Unity Documentation
Building and publishing • Unity 7.0 Alpha User Manual • 7000.0
Nov 16, 2026 — Building and publishing. Understand the different ways of building your application during development, and for release. Read time...


A Plus Games Studio
Unity 7: Release Date, Features and Upgrade Plan
Dec 15, 2026 — The headline changes are a move to the CoreCLR runtime with .NET 10 and C# 14, removal of the Built-in Render Pipeline, new graphi...



YouTube
·
hirudov
Game & Watch: Fire {Silver} [Handheld Longplay] (1980) ...
Dec 12, 2025 — Control the firemen's movement using the large red "LEFT" and "RIGHT" circular buttons. Success requires timing the firemen's posi...

10:16
Procedural Piezo Audio (C# square-wave generator for authentic Game & Watch beeps)
To replicate the sharp, metallic chirp of a 1980 Game & Watch piezo buzzer in Unity 7, generate 1-bit square waves directly into memory using AudioClip.Create. Adding a steep exponential decay and slight harmonic click at the start mimics how tiny ceramic piezo discs physically resonate.
1. PiezoBuzzer.cs (Procedural Square-Wave Generator)
Attach this script to your FireGameManager GameObject (it automatically creates its own AudioSource and caches the clips at startup).
csharp
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PiezoBuzzer : MonoBehaviour
{
    private const int SampleRate = 44100;

    private AudioSource _audioSource;
    private AudioClip _tickClip;
    private AudioClip _moveClip;
    private AudioClip _bounceClip;
    private AudioClip _rescueClip;
    private AudioClip _missClip;
    private AudioClip _milestoneClip;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;

        // Pre-bake authentic Game & Watch piezo tones into memory
        _tickClip      = CreateSquareClip("Piezo_Tick",      520f,  0.025f, 0.25f, decay: 18f);
        _moveClip      = CreateSquareClip("Piezo_Move",      680f,  0.035f, 0.40f, decay: 14f);
        _bounceClip    = CreateSquareClip("Piezo_Bounce",    1046f, 0.065f, 0.65f, decay: 8f);  // C6 chirp
        _rescueClip    = CreateSquareClip("Piezo_Rescue",    1568f, 0.075f, 0.70f, decay: 6f);  // G6 high beep
        _missClip      = CreateSquareClip("Piezo_Miss",      165f,  0.320f, 0.80f, decay: 2.5f);// Low harsh buzz
        _milestoneClip = CreateSquareClip("Piezo_Milestone", 2093f, 0.090f, 0.75f, decay: 5f);  // C7 fanfare
    }

    public void PlayTick()   => _audioSource.PlayOneShot(_tickClip);
    public void PlayMove()   => _audioSource.PlayOneShot(_moveClip);
    public void PlayBounce() => _audioSource.PlayOneShot(_bounceClip);
    public void PlayMiss()   => _audioSource.PlayOneShot(_missClip);

    public void PlayRescue()
    {
        StartCoroutine(PlayDoubleBeep(_rescueClip, 0.085f));
    }

    public void PlayMilestone()
    {
        StartCoroutine(PlayTripleBeep(_milestoneClip, 0.10f));
    }

    private IEnumerator PlayDoubleBeep(AudioClip clip, float interval)
    {
        _audioSource.PlayOneShot(clip);
        yield return new WaitForSeconds(interval);
        _audioSource.PlayOneShot(clip);
    }

    private IEnumerator PlayTripleBeep(AudioClip clip, float interval)
    {
        for (int i = 0; i < 3; i++)
        {
            _audioSource.PlayOneShot(clip);
            yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>
    /// Generates a raw 1-bit square wave with exponential piezo decay and anti-pop fade.
    /// </summary>
    private static AudioClip CreateSquareClip(string clipName, float frequency, float duration, float volume, float decay)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];
        float phaseStep = frequency / SampleRate;
        float phase = 0f;

        // Tiny 2ms fade-out prevents speaker pop when clip ends
        int fadeOutSamples = Mathf.Min(sampleCount, Mathf.CeilToInt(SampleRate * 0.002f));

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            // Pure square wave (-1 or +1)
            float wave = phase < 0.5f ? 1f : -1f;
            phase = (phase + phaseStep) % 1f;

            // Piezo ceramic ring-off envelope
            float envelope = Mathf.Exp(-decay * t);

            // Smooth tail end
            if (i >= sampleCount - fadeOutSamples)
            {
                float fadeT = (float)(sampleCount - i) / fadeOutSamples;
                envelope *= fadeT;
            }

            samples[i] = wave * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
Use code with caution.
2. Wiring into FireGameManager.cs
Add a reference to PiezoBuzzer and trigger each sound on the exact state change:
Field declaration:
csharp
[SerializeField] private PiezoBuzzer buzzer;
Use code with caution.
Stretcher input (HandleInput): Call buzzer.PlayMove(); only when _stretcherIndex actually changes (so holding down an arrow at the edge doesn't spam clicks).
Jumper movement (AdvanceTick):
On bounce catch: buzzer.PlayBounce();
On ambulance entry: buzzer.PlayRescue();
On ground miss: buzzer.PlayMiss();
On normal step (when no bounce/rescue/miss occurred): buzzer.PlayTick();
Milestones (AddScore): Inside if (_score is 200 or 500), call buzzer.PlayMilestone();.
3. Optional Authenticity Tweaks
Mono Channel Cutoff: Real Game & Watch hardware has a single piezo element, meaning a new sound cuts off any currently playing tone. If you want strict 1-channel monophonic behavior instead of overlapping PlayOneShot calls, replace _audioSource.PlayOneShot(clip) with:
csharp
_audioSource.Stop();
_audioSource.clip = clip;
_audioSource.Play();
Use code with caution.
High-Pass Filter: Add Unity's built-in AudioHighPassFilter component to the same GameObject and set Cutoff Frequency to 400 Hz—this strips out low-end warmth so even desktop speakers sound like a tiny brass piezo disc inside a plastic shell.
Would you like to build out one of the remaining pieces next?
Anti-Overlap Spawner & Game B (multi-floor spawn timing and fair-spacing algorithms so drops are always humanly catchable)
Handheld Casing & URP Shader (LCD drop-shadow shader, reflective silver bezel, and clickable left/right physical buttons)





Anti-Overlap Spawner & Game B (multi-floor spawn timing and fair-spacing algorithms so drops are always humanly catchable)
To make Fire feel genuinely fair and authentic, the spawner has to solve a classic Game & Watch design problem: preventing "impossible splits." If two jumpers reach different catch frames at the exact same tick (or even one tick apart across opposite sides of the screen), the player physically cannot move the stretcher in time.
In Nintendo's original ROM logic, jumpers are spawned with phase offsets so their ground-impact ticks never collide or require impossible cross-screen dashes.
1. Track Geometry for Game A vs. Game B
In Game A, everyone jumps from the top window (Index 0). In Game B, jumpers also leap from a lower floor window that merges directly into the main bounce arc right above the first stretcher position.
Shared Track Indices (Example 21-Frame Layout):
0, 1, 2, 3 — Top-floor window exit & initial drop (Game A & B)
19, 20 — Lower-floor window exit (Game B only; jumps straight into index 3 right above Bounce Zone 0!)
4 — Catch Zone 0 (Left stretcher)
5..10 — First high bounce arc
11 — Catch Zone 1 (Center stretcher)
12..17 — Second bounce arc
18 — Catch Zone 2 (Right stretcher)
19 (or end) — Ambulance safety
(Tip: Keep your lower-floor sprites in a separate small array lowerFloorSegments so they don't complicate your main 0–18 index math!)
2. The Fair-Spacing Algorithm (How It Prevents Impossible Drops)
Before spawning a new jumper at startIndex (either 0 for top floor or 2 for lower floor), simulate how many ticks until it hits Catch Zone 0 (index 4), Catch Zone 1 (index 11), and Catch Zone 2 (index 18):

Compare those future arrival ticks against every currently active jumper's future arrival ticks. A spawn is valid only if:
Zero Catch Collisions: No two jumpers arrive at any catch zone on the exact same tick (deltaTicks == 0).
Minimum Travel Buffer: If two jumpers land in different catch zones, there must be at least 2 ticks between their catch frames (or 3 ticks if going from Zone 0 all the way to Zone 2).
No Visual Overlap: No jumper already occupies startIndex or startIndex + 1.
3. FairJumperSpawner.cs (Drop-In System)
Replace the basic spawn check in FireGameManager with this deterministic scheduler:
csharp
using System.Collections.Generic;
using UnityEngine;

public class FairJumperSpawner : MonoBehaviour
{
    public enum GameMode { GameA, GameB }

    [Header("Mode & Difficulty")]
    [SerializeField] private GameMode currentMode = GameMode.GameA;
    [SerializeField] private int[] catchIndices =;

    [Header("Spawn Timing (in Ticks)")]
    [SerializeField] private int minTicksBetweenSpawns = 3;
    [SerializeField] private float spawnChancePerTick = 0.45f;

    private int _ticksSinceLastSpawn = 99;

    public void ResetSpawner(GameMode mode)
    {
        currentMode = mode;
        _ticksSinceLastSpawn = 99;
    }

    /// <summary>
    /// Evaluates whether a new jumper can safely enter the track on this tick.
    /// Returns the starting track index (0 = top floor, 2 = lower floor), or -1 if no spawn.
    /// </summary>
    public int TryGetValidSpawnIndex(IReadOnlyList<int> activeJumpers, int currentScore)
    {
        _ticksSinceLastSpawn++;

        // Always keep at least one jumper in play
        bool forceSpawn = activeJumpers.Count == 0;

        if (!forceSpawn)
        {
            if (_ticksSinceLastSpawn < minTicksBetweenSpawns)
                return -1;

            // Ramp up spawn density gradually with score
            float dynamicChance = Mathf.Min(0.80f, spawnChancePerTick + (currentScore * 0.001f));
            if (Random.value > dynamicChance)
                return -1;
        }

        // Build candidate spawn windows: 0 = Top Floor, 2 = Lower Floor (Game B only)
        int[] candidates = currentMode == GameMode.GameB
            ? (Random.value < 0.5f ? [0, 2] :)
            :;

        foreach (int candidateStart in candidates)
        {
            if (IsSpawnFair(candidateStart, activeJumpers))
            {
                _ticksSinceLastSpawn = 0;
                return candidateStart;
            }
        }

        return -1;
    }

    private bool IsSpawnFair(int candidateStart, IReadOnlyList<int> activeJumpers)
    {
        // 1. Prevent visual overlap near the building exit
        foreach (int activePos in activeJumpers)
        {
            if (Mathf.Abs(activePos - candidateStart) <= 1)
                return false;
        }

        // 2. Check future catch-zone arrival ticks against all active jumpers
        for (int cZone = 0; cZone < catchIndices.Length; cZone++)
        {
            int candidateTicksToZone = catchIndices[cZone] - candidateStart;
            if (candidateTicksToZone < 0) continue;

            foreach (int activePos in activeJumpers)
            {
                for (int aZone = 0; aZone < catchIndices.Length; aZone++)
                {
                    int activeTicksToZone = catchIndices[aZone] - activePos;
                    if (activeTicksToZone < 0) continue;

                    int tickGap = Mathf.Abs(candidateTicksToZone - activeTicksToZone);
                    int zoneDistance = Mathf.Abs(cZone - aZone);

                    // Same tick catch = impossible split
                    if (tickGap == 0)
                        return false;

                    // Adjacent zone requires at least 2 ticks; far opposite side requires 3 ticks
                    int requiredBuffer = zoneDistance >= 2 ? 3 : 2;
                    if (tickGap < requiredBuffer)
                        return false;
                }
            }
        }

        return true;
    }
}

Use code with caution.
4. Integrating into FireGameManager.cs
Reference the Spawner: Add [SerializeField] private FairJumperSpawner spawner; to FireGameManager.
Update AdvanceTick(): Replace the old spawn block at the bottom of AdvanceTick() with:```csharp
int spawnIndex = spawner.TryGetValidSpawnIndex(_activeJumpers, _score);
if (spawnIndex != -1)
{
_activeJumpers.Add(spawnIndex);
}
3.  **Lower-Floor Visuals (Game B):** When a jumper spawns at `index 2`, briefly flash a dedicated `lowerFloorExitSprite` for 1 tick before it drops into `index 3` so the player clearly sees which floor the jumper leaped from.
4.  **Max Simultaneous Jumpers Cap:** Original hardware caps active jumpers on screen at **3 in Game A** and **4–5 in Game B** (scaling up every 50 points). Adding `if (_activeJumpers.Count >= maxActiveJumpers) return -1;` at the top of `TryGetValidSpawnIndex` keeps the screen readable at high speeds.

<FollowUp>
If you'd like to finish out the visual presentation next, we can cover:

* **Handheld Casing & URP Shader** (LCD drop-shadow shader, reflective silver bezel, and clickable left/right physical buttons)
</FollowUp>





high scores
The original 1980 Game & Watch: Fire hardware caps its score counter at 999 points (due to its 3-digit 7-segment LCD display), whereas later Game & Watch Gallery remakes expand the cap to 9,999 points.


YouTube
·MasterAbbott's Collection of Geekiness
 
+2
Official & Hardware Score Caps
Original 1980 Silver & 1981 Wide Screen (RC-04 / FR-27): The hardware display maxes out at 999 points. On original hardware, reaching 999 either freezes the counter at 999 while play continues or wraps around depending on the specific revision, while 200 and 500 points act as the built-in miss-clearing milestones.


Fandom
 
+2
Game & Watch Gallery Remakes (Game Boy / GBA): Both Classic and Modern modes raise the display limit to 9,999 points, with players unlocking stars every 200 points up to 1,000. 
Speedrun & Community Benchmarks: Competitive tracking on Speedrun.com's Fire (Game & Watch) leaderboard focuses on 100 Points and 999 Points (Maxout) time-attack categories rather than raw score, while verified hardware high-score archives are cataloged in the Twin Galaxies game directory.


Twin Galaxies
 
+1
Adding Persistent High Scores to Your Unity 7 Build
If you want to add authentic Game A / Game B high-score persistence (plus 999-cap or rollover options) to FireGameManager.cs, use PlayerPrefs paired with a 3-digit LCD formatter:
csharp
public class FireHighScoreTracker
{
    private const string GameAKey = "Fire_HighScore_GameA";
    private const string GameBKey = "Fire_HighScore_GameB";

    public static int GetHighScore(FairJumperSpawner.GameMode mode)
    {
        string key = mode == FairJumperSpawner.GameMode.GameA ? GameAKey : GameBKey;
        return PlayerPrefs.GetInt(key, 0);
    }

    public static bool TrySaveHighScore(FairJumperSpawner.GameMode mode, int score)
    {
        string key = mode == FairJumperSpawner.GameMode.GameA ? GameAKey : GameBKey;
        int currentBest = PlayerPrefs.GetInt(key, 0);

        if (score > currentBest)
        {
            PlayerPrefs.SetInt(key, score);
            PlayerPrefs.Save();
            return true; // New record!
        }
        return false;
    }
}
Use code with caution.
Authentic Display Behavior: On real Game & Watch units, holding down the Game A or Game B button while idle temporarily displays the last/highest session score on the 3-digit LCD before starting a new game. You can replicate this by binding a Hold action in Unity's Input System that swaps scoreText.text = FireHighScoreTracker.GetHighScore(_currentMode).ToString("D3") while held.
If you want to keep building out your Unity 7 project or explore more about the original game, let me know:
Handheld Casing & URP Shader (LCD drop-shadow shader, reflective silver bezel, and clickable Game A / Game B / Time buttons)
999 Maxout & Freeze Animation (exact visual/audio behavior when hitting 200, 500, and 999 points)








+4

www.watchmojo.com
Top 10 Video game Fire and Lava Levels - WatchMojo
Top 10 Fire and Lava Levels. These levels are hot. Welcome to WatchMojo.com and today we'll be counting down our picks for the top...


Reddit
·
r/Mario
Ever wonder what the max score is on game and watch gallery?
Sep 17, 2024 — One commenter notes that reaching the maximum score of 9999 in *Game & Watch Gallery*'s Fire minigame requires spending many hours...


Twin Galaxies
Twin Galaxies
Twin Galaxies Leaderboard: 133 total platforms; 15,646 total games; 242,278 total tracks; 213,092 total world records. Top Games: ...

Handheld Casing & URP Shader (LCD drop-shadow shader, reflective silver bezel, and clickable Game A / Game B / Time buttons)
To give your Unity 7 Fire build the physical look of a 1980 Silver Series Game & Watch unit, pair a single-pass URP 2D LCD drop-shadow shader (so you don't need duplicate shadow sprites) with a layered UI Canvas bezel for the brushed aluminum faceplate and tactile rubber buttons.
1. Single-Pass URP LCD Segment Shader (GameWatchLCD.shader)
Instead of duplicating every jumper and stretcher sprite to fake LCD depth, use a custom URP shader that samples the sprite twice: once for the crisp dark liquid-crystal ink, and once at a slight UV offset for the soft shadow cast onto the reflective reflector plate underneath.
Create a new shader via Create > Shader > Unlit Shader (or URP Sprite Unlit) and replace the code with:
hlsl
Shader "Custom/URP/GameWatchLCD"
{
    Properties
    {
        [MainTexture] _MainTex ("LCD Segment Sprite", 2D) = "white" {}
        _InkColor ("Active Ink Color", Color) = (0.11, 0.12, 0.10, 0.94)
        _GhostColor ("Inactive Ghost Color", Color) = (0.11, 0.12, 0.10, 0.045)
        _ShadowColor ("Backplate Shadow Color", Color) = (0.08, 0.09, 0.07, 0.22)
        _ShadowOffset ("Shadow UV Offset", Vector) = (-0.018, 0.022, 0, 0)
        _ActiveState ("Segment On (1) / Off (0)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline" 
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _InkColor;
                half4 _GhostColor;
                half4 _ShadowColor;
                float4 _ShadowOffset;
                half _ActiveState;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // 1. Sample primary ink mask & offset shadow mask
                half inkMask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;
                half shadowMask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + _ShadowOffset.xy).a;

                // 2. Allow SpriteRenderer.color.a to drive active/inactive state seamlessly
                half state = _ActiveState * IN.color.a;

                // 3. Blend between faint printed ghost and solid active ink
                half4 currentInk = lerp(_GhostColor, _InkColor, state);
                half4 inkLayer = half4(currentInk.rgb, currentInk.a * inkMask);

                // 4. Shadow only appears when segment is energized
                half4 shadowLayer = half4(_ShadowColor.rgb, _ShadowColor.a * shadowMask * state);

                // 5. Composite crisp ink over soft drop shadow
                half4 finalColor = lerp(shadowLayer, inkLayer, inkLayer.a);
                finalColor.a = max(inkLayer.a, shadowLayer.a);

                return finalColor;
            }
            ENDHLSL
        }
    }
}
Use code with caution.
Zero Script Rewrites Needed: Because the shader multiplies _ActiveState by IN.color.a, your existing FireGameManager.RenderTrack() code (seg.color = new Color(..., 0.05f) vs 0.95f) automatically toggles both the ink opacity and the drop shadow!
2. Handheld Casing & Bezel Hierarchy
Set up a Screen Space - Camera UI Canvas (matched to a 16:10 or 3:2 handheld aspect ratio) so the LCD camera viewport sits neatly inside the metallic faceplate:
Outer Brushed Silver Shell (Image): Use a horizontal linear-gradient sprite (#D8DCE0 to #B0B6BC) with a subtle brushed-metal noise overlay and rounded outer corners (32px).
Inner Dark Maroon/Brown Trim (Image): The 1980 Silver Series RC-04 unit features a dark burgundy-brown inner frame (#3B1E1E) bordering the recessed LCD screen, with the "GAME & WATCH" logo top-left and "FIRE" top-right.
Recessed Screen Cutout (RawImage or Camera Viewport): Render your 2D orthographic LCD camera into the center window (#B8B49E background) with a subtle inner bevel shadow (Outline / dark inner frame) so the screen looks sunken beneath clear acrylic glass.
Printed Background Overlay (SpriteRenderer): Place your static non-moving artwork—the burning building on the left, the ambulance on the right, and the three ground dashes—on a static sprite layer using #1D1F1B at 0.85 alpha (static silkscreen ink sits directly on the glass, so it doesn't need a drop shadow).
3. Clickable Physical Buttons (HandheldButton.cs)
On the original unit, LEFT and RIGHT sit on the lower-left and lower-right corners as large circular rubber buttons, while GAME A, GAME B, and TIME sit as small recessed pill buttons in the top-right corner.
Attach this script to each UI Button to handle press-and-hold high-score previews, tactile depress animations, and piezo clicks:
csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class HandheldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum ButtonRole { Left, Right, GameA, GameB, Time }

    [SerializeField] private ButtonRole role;
    [SerializeField] private RectTransform buttonVisual;
    [SerializeField] private float pressOffsetY = -4f;
    [SerializeField] private FireGameManager gameManager;
    [SerializeField] private PiezoBuzzer buzzer;

    private Vector2 _initialPos;

    private void Awake()
    {
        if (buttonVisual != null)
            _initialPos = buttonVisual.anchoredPosition;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Tactile physical depress
        if (buttonVisual != null)
            buttonVisual.anchoredPosition = _initialPos + new Vector2(0f, pressOffsetY);

        switch (role)
        {
            case ButtonRole.Left:
                gameManager.MoveStretcher(-1);
                break;
            case ButtonRole.Right:
                gameManager.MoveStretcher(1);
                break;
            case ButtonRole.GameA:
                buzzer?.PlayTick();
                gameManager.PreviewHighScore(FairJumperSpawner.GameMode.GameA);
                break;
            case ButtonRole.GameB:
                buzzer?.PlayTick();
                gameManager.PreviewHighScore(FairJumperSpawner.GameMode.GameB);
                break;
            case ButtonRole.Time:
                buzzer?.PlayTick();
                gameManager.ShowSystemClock();
                break;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Spring back up
        if (buttonVisual != null)
            buttonVisual.anchoredPosition = _initialPos;

        // Release starts the selected game mode (authentic Game & Watch behavior)
        if (role == ButtonRole.GameA)
            gameManager.StartNewGame(FairJumperSpawner.GameMode.GameA);
        else if (role == ButtonRole.GameB)
            gameManager.StartNewGame(FairJumperSpawner.GameMode.GameB);
    }
}
Use code with caution.
4. Wiring the Helper Methods in FireGameManager.cs
Expose these four lightweight methods on FireGameManager so both keyboard shortcuts and on-screen bezel buttons share the exact same logic:
MoveStretcher(int delta): Clamps _stretcherIndex between 0 and 2, calls UpdateStretcherVisuals(), and triggers buzzer.PlayMove() if the index changed.
PreviewHighScore(GameMode mode): While idle or in Game Over, temporarily sets scoreText.text = FireHighScoreTracker.GetHighScore(mode).ToString("D3").
StartNewGame(GameMode mode): Resets _score = 0, _misses = 0, _activeJumpers.Clear(), calls spawner.ResetSpawner(mode), and begins the tick loop.
ShowSystemClock(): When not actively in a game, formats System.DateTime.Now.ToString("hh:mm") onto scoreText (mimicking the built-in digital watch mode when idle).
You now have the full core loop, piezo audio, fair spawner, high-score tracker, URP LCD shader, and handheld bezel controls. If you'd like to polish any final edge cases, let me know:
200 / 500 / 999 Milestone Sequences (authentic pause-and-blink fanfare animations when clearing misses or maxing out at 999)
Crash & Angel Ascent Animation (the classic 3-step ground splat and angel floating up after a miss)





anythign else
To make the Unity 7 build feel like a complete, museum-grade simulation of the 1980 Fire unit, there are four authentic hardware details left to round out the experience:
1. The Miss Sequence (Crash & Angel Ascent)
On the real unit, missing a jumper doesn't just increment a counter—it freezes the rest of the screen for ~1.5 seconds to play a 3-frame LCD vignette:
Frame 1 (Impact): The jumper hits the ground segment (Splat sprite) with a low piezo buzz.
Frame 2 & 3 (Angel Ascent): Two dedicated angel LCD segments above the impact site light up sequentially while the newly added miss icon blinks before locking solid.
Implementation Tip: Pause AdvanceTick() via a boolean _isPausedForSequence and run a short Coroutine that steps through the 3 miss frames at 0.35s intervals before resuming active jumpers.
2. The 200 & 500 Point Milestone Freeze
When hitting 200 or 500 points with at least one miss on the board:
Gameplay freezes for ~2 seconds while the miss icons blink on and off in sync with a rapid triple-beep piezo fanfare.
Once cleared, the game resumes at a slightly eased tick speed for a few catches before ramping back up.
If you reach 200 or 500 with zero misses, the hardware plays a brief celebratory double-beep without pausing play.
3. Attract Mode (Idle Demo Loop)
When sitting on the Time screen without an active game, real Game & Watch units run a silent Attract Mode:
Jumpers fall across the screen and an automated CPU controller moves the stretcher underneath them with zero audio, letting the unit double as an animated desk clock.
You can implement this by setting _isDemoMode = true when idle, setting _stretcherIndex automatically whenever a jumper reaches catchIndices[k] - 1, and muting PiezoBuzzer.
4. Hardware Orientation Toggle (1980 Silver vs. 1981 Wide Screen)
As a fun Easter egg, add a toggle in a corner menu that flips the entire LCD camera horizontally (scale.x = -1 on the LCD root container, keeping text unflipped) to switch between the 1980 Silver (RC-04) layout (building on the left, ambulance on the right) and the 1981 Wide Screen (FR-27) / Game & Watch Gallery orientation (building on the right, ambulance on the left).
If you want the C# code for any of these final touches, just pick one:
Miss & Milestone Coroutines (the crash/angel sequence and 200/500 miss-clear pause)
Silent Attract Mode (automated demo play while displaying the live system clock)





do all
Here are the complete, drop-in implementations for the Miss & Milestone Coroutines, Silent Attract Mode (Desk Clock), and 1980 Silver vs. 1981 Wide Screen Mirror Toggle to finish your Unity 7 build.
1. Miss & Milestone Sequence Controller (FireSequenceController.cs)
Attach this component alongside FireGameManager. It handles freezing the tick loop while stepping through the 3-frame ground-splat / angel-ascent animation and blinking the miss icons during 200/500-point milestones.
csharp
using System;
using System.Collections;
using UnityEngine;

public class FireSequenceController : MonoBehaviour
{
    [System.Serializable]
    public struct MissZoneSegments
    {
        public SpriteRenderer groundSplat;
        public SpriteRenderer angelLow;
        public SpriteRenderer angelHigh;
    }

    [Header("LCD Miss Vignette Segments (0 = Left, 1 = Center, 2 = Right)")]
    [SerializeField] private MissZoneSegments[] zoneSegments;
    [SerializeField] private GameObject[] missIcons;
    [SerializeField] private PiezoBuzzer buzzer;

    [Header("Timing")]
    [SerializeField] private float missFrameDuration = 0.38f;
    [SerializeField] private float milestoneBlinkInterval = 0.22f;

    private void Start() => ClearAllVignettes();

    public void ClearAllVignettes()
    {
        foreach (var zone in zoneSegments)
        {
            SetSegmentAlpha(zone.groundSplat, 0.05f);
            SetSegmentAlpha(zone.angelLow, 0.05f);
            SetSegmentAlpha(zone.angelHigh, 0.05f);
        }
    }

    /// <summary>
    /// Plays the 3-step crash + angel ascent sequence while blinking the newly earned miss icon.
    /// </summary>
    public IEnumerator PlayMissSequence(int zoneIndex, int newMissCount, Action onComplete)
    {
        buzzer?.PlayMiss();
        var zone = zoneSegments[Mathf.Clamp(zoneIndex, 0, zoneSegments.Length - 1)];
        int newIconIndex = Mathf.Clamp(newMissCount - 1, 0, missIcons.Length - 1);

        // Step 1: Ground splat
        SetSegmentAlpha(zone.groundSplat, 0.95f);
        missIcons[newIconIndex].SetActive(true);
        yield return new WaitForSeconds(missFrameDuration);

        // Step 2: Angel rises low, new miss icon blinks off
        SetSegmentAlpha(zone.groundSplat, 0.05f);
        SetSegmentAlpha(zone.angelLow, 0.95f);
        missIcons[newIconIndex].SetActive(false);
        yield return new WaitForSeconds(missFrameDuration);

        // Step 3: Angel rises high, miss icon locks solid
        SetSegmentAlpha(zone.angelLow, 0.05f);
        SetSegmentAlpha(zone.angelHigh, 0.95f);
        missIcons[newIconIndex].SetActive(true);
        yield return new WaitForSeconds(missFrameDuration);

        // Clear angel & resume
        SetSegmentAlpha(zone.angelHigh, 0.05f);
        onComplete?.Invoke();
    }

    /// <summary>
    /// Authentic 200 & 500 point freeze: blinks active miss icons off while playing piezo fanfare.
    /// </summary>
    public IEnumerator PlayMilestoneClearSequence(int currentMisses, Action onComplete)
    {
        buzzer?.PlayMilestone();

        // If player has 0 misses, just play the fanfare without freezing the action
        if (currentMisses <= 0)
        {
            onComplete?.Invoke();
            yield break;
        }

        // Blink existing miss icons 4 times before clearing them
        for (int blink = 0; blink < 4; blink++)
        {
            bool visible = (blink % 2 == 0);
            for (int i = 0; i < currentMisses; i++)
                missIcons[i].SetActive(visible);

            yield return new WaitForSeconds(milestoneBlinkInterval);
        }

        foreach (var icon in missIcons)
            icon.SetActive(false);

        onComplete?.Invoke();
    }

    private static void SetSegmentAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
    }
}
Use code with caution.
2. Silent Attract Mode & Live Desk Clock (FireAttractController.cs)
When the player presses the TIME button (or after finishing a Game Over), the unit enters Attract Mode: it displays the live HH:MM clock with a blinking colon while an automated CPU fireman team silently catches jumpers in the background.
csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class FireAttractController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI clockText;
    [SerializeField] private int[] catchIndices =;

    public bool IsAttractMode { get; private set; }

    public void EnterAttractMode()
    {
        IsAttractMode = true;
    }

    public void ExitAttractMode()
    {
        IsAttractMode = false;
    }

    /// <summary>
    /// Updates the 7-segment LCD with the current system time and a 1Hz blinking colon.
    /// </summary>
    public void UpdateClockDisplay()
    {
        if (!IsAttractMode || clockText == null) return;

        DateTime now = DateTime.Now;
        string separator = (now.Second % 2 == 0) ? ":" : " ";
        clockText.text = $"{now:hh}{separator}{now:mm}";
    }

    /// <summary>
    /// Returns the target stretcher index (0, 1, or 2) for the most urgent jumper on screen.
    /// </summary>
    public int GetAutoStretcherIndex(IReadOnlyList<int> activeJumpers, int currentStretcher)
    {
        int bestTarget = currentStretcher;
        int shortestTicksToImpact = int.MaxValue;

        foreach (int pos in activeJumpers)
        {
            for (int zone = 0; zone < catchIndices.Length; zone++)
            {
                int ticksAway = catchIndices[zone] - pos;
                if (ticksAway >= 0 && ticksAway < shortestTicksToImpact)
                {
                    shortestTicksToImpact = ticksAway;
                    bestTarget = zone;
                }
            }
        }

        return bestTarget;
    }
}
Use code with caution.
3. Hardware Revision Mirror Toggle (HardwareRevisionFlip.cs)
Switches cleanly between the 1980 Silver (RC-04) layout (building on the left) and the 1981 Wide Screen (FR-27) orientation (building on the right) without mirroring your numeric score/clock text or flipping the drop-shadow direction awkwardly.
csharp
using UnityEngine;

public class HardwareRevisionFlip : MonoBehaviour
{
    [Header("LCD Containers")]
    [SerializeField] private Transform lcdPlayfieldRoot; // Parent of track sprites, building, ambulance, & stretchers
    [SerializeField] private Transform[] unflippedLabels; // Score/Clock TMP object & Game A/B indicators
    [SerializeField] private Material lcdSegmentMaterial; // Your Custom/URP/GameWatchLCD material

    private bool _isWideScreenLayout = false;
    private static readonly int ShadowOffsetID = Shader.PropertyToID("_ShadowOffset");

    public void ToggleHardwareLayout()
    {
        _isWideScreenLayout = !_isWideScreenLayout;

        float xScale = _isWideScreenLayout ? -1f : 1f;
        lcdPlayfieldRoot.localScale = new Vector3(xScale, 1f, 1f);

        // Keep numeric digits readable if they sit inside the flipped hierarchy
        foreach (var label in unflippedLabels)
        {
            if (label != null)
                label.localScale = new Vector3(xScale, 1f, 1f);
        }

        // Keep LCD backplate shadow casting consistently toward the bottom-left
        if (lcdSegmentMaterial != null && lcdSegmentMaterial.HasProperty(ShadowOffsetID))
        {
            Vector4 offset = lcdSegmentMaterial.GetVector(ShadowOffsetID);
            offset.x = Mathf.Abs(offset.x) * (_isWideScreenLayout ? 1f : -1f);
            lcdSegmentMaterial.SetVector(ShadowOffsetID, offset);
        }
    }
}
Use code with caution.
4. Final Wiring Summary in FireGameManager.cs
To tie all three systems together inside FireGameManager:
Add Pause Gate: Add private bool _isPausedForSequence = false; at the top of Update(). When true, skip both HandleInput() and _tickTimer accumulation so everything freezes cleanly during crashes and milestones.
Trigger Miss Sequence: Inside RegisterMiss(int zoneIndex), set _isPausedForSequence = true; and start StartCoroutine(sequenceController.PlayMissSequence(zoneIndex, _misses, () => { _isPausedForSequence = false; CheckGameOver(); }));.
Trigger Milestone Freeze: Inside AddScore(int points), when _score is 200 or 500, set _isPausedForSequence = true; and start StartCoroutine(sequenceController.PlayMilestoneClearSequence(_misses, () => { _misses = 0; _isPausedForSequence = false; }));.
Attract Mode Tick: In Update(), if attractController.IsAttractMode is active, call attractController.UpdateClockDisplay(), mute buzzer, and inside AdvanceTick() set _stretcherIndex = attractController.GetAutoStretcherIndex(_activeJumpers, _stretcherIndex) right before evaluating catches.
Everything is now in place for a complete, authentic Unity 7 recreation of Fire. If you run into any compiler errors with your C# version or URP shader setup, paste the console log here and we can troubleshoot it together.





Skip to previous prompt
Ask anything



AI Mode response is ready