using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FireRescue
{
    /// <summary>
    /// Fire Rescue: two firefighters with a rescue net bounce people jumping from a burning
    /// building across the street and into a waiting ambulance.
    /// </summary>
    public sealed class FireRescueGame : MonoBehaviour
    {
        enum State { Title, Playing, Paused, GameOver }

        struct Particle
        {
            public Vector2 Pos, Vel;
            public float Life, MaxLife, Size;
            public bool Ember;
        }

        sealed class Floater
        {
            public string Text;
            public Vector2 Pos;
            public float Life;
            public Color32 Color;
        }

        PixelCanvas cv;
        PixelCanvas overlay;    // Modern: HUD, floaters and panels over the 3D layer
        PixelCanvas ui;         // where the HUD goes this frame: cv, or the overlay in Modern
        ModernStage stage;
        Buzzer buzzer;
        GameSim sim;            // Classic A/B
        ArcadeSim asim;         // Arcade and Modern (pixel physics)
        GameMode mode;
        bool arcade;            // ArcadeSim is running: Arcade or Modern
        bool modern;
        GameMode demoMode = GameMode.Arcade;
        float demoTime;
        State state = State.Title;
        bool bot = true;
        float botCooldown;
        float stateTime;
        float doorFlash;
        float time;
        readonly List<Particle> particles = new List<Particle>();
        readonly List<Floater> floaters = new List<Floater>();
        readonly System.Random fx = new System.Random();
        int best;
        bool newBest;
        string shotsDir;
        bool tour;              // --tour: the bot plays real games of every mode in turn, for filming; Esc quits
        int tourNext;
        static readonly GameMode[] TourModes = { GameMode.A, GameMode.B, GameMode.Arcade, GameMode.Modern };
        const float TourTitleSeconds = 5f;
        const float TourGameSeconds = 40f;
        const float TourGameOverSeconds = 4f;

        // What the HUD, panels and flashes need, from whichever game is running.
        int Score => arcade ? asim.Score : sim.Score;
        int Misses => arcade ? asim.Misses : sim.Misses;
        int Saved => arcade ? asim.Saved : sim.Saved;
        bool Over => arcade ? asim.Over : sim.Over;
        float MissFlash => arcade ? asim.MissFlash : sim.MissFlash;
        float MilestoneFlash => arcade ? asim.MilestoneFlash : sim.MilestoneFlash;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<FireRescueGame>() == null)
                new GameObject("Fire Rescue").AddComponent<FireRescueGame>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Application.runInBackground = true;

            if (Camera.main == null)
            {
                var camGo = new GameObject("Camera") { tag = "MainCamera" };
                Camera cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                camGo.AddComponent<AudioListener>();
            }
            else if (FindAnyObjectByType<AudioListener>() == null)
            {
                Camera.main.gameObject.AddComponent<AudioListener>();
            }
            Camera.main.cullingMask = 0;   // the frame is drawn in OnGUI; Modern's meshes have their own camera


            cv = new PixelCanvas(Art.W, Art.H);
            overlay = new PixelCanvas(Art.W, Art.H);
            ui = cv;
            stage = new ModernStage();
            Art.Init();
            ArcadeView.Init();
            buzzer = new Buzzer(gameObject);
            buzzer.Muted = PlayerPrefs.GetInt("muted", 0) == 1;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-shots") shotsDir = args[i + 1];
            tour = shotsDir == null && Array.IndexOf(args, "--tour") >= 0;

            ToTitle();
            if (shotsDir != null) StartCoroutine(ShotScript());
        }

        // ---- state changes -------------------------------------------------------------

        void NewSim(GameMode newMode, bool demo)
        {
            mode = newMode;
            arcade = newMode == GameMode.Arcade || newMode == GameMode.Modern;
            modern = newMode == GameMode.Modern;
            stage.Clear();
            stage.Active = modern;
            bot = demo;
            int seed = demo ? 7 : Environment.TickCount;
            Action<Sfx> onSfx = s => { if (!bot || state != State.Title) buzzer.Play(s); if (s == Sfx.Rescue) doorFlash = 1f; };
            Action<string, float, float, Color32> onFloater = (text, x, y, c) => floaters.Add(new Floater { Text = text, Pos = new Vector2(x, y), Life = 1.2f, Color = c });
            if (arcade)
            {
                asim = new ArcadeSim(seed) { OnSfx = onSfx, OnFloater = onFloater };
            }
            else
            {
                sim = new GameSim(newMode, seed) { OnSfx = onSfx, OnFloater = onFloater };
            }
            floaters.Clear();
        }

        void ToTitle()
        {
            state = State.Title;
            stateTime = 0f;
            demoTime = 0f;
            NewSim(demoMode, demo: true);
        }

        void StartGame(GameMode mode)
        {
            NewSim(mode, demo: false);
            state = State.Playing;
            stateTime = 0f;
            newBest = false;
            best = PlayerPrefs.GetInt(BestKey(mode), 0);
            if (arcade) asim.Hold = 0.9f;
            else sim.Freeze = 0.9f;
            buzzer.Play(Sfx.Start);
            if (tour) bot = true;
        }

        static string BestKey(GameMode m) => m == GameMode.A ? "best_a" : m == GameMode.B ? "best_b" : m == GameMode.Modern ? "best_modern" : "best_arcade";

        void EndGame()
        {
            state = State.GameOver;
            stateTime = 0f;
            // The -shots self-play is a bot with a forced score jump: never let it overwrite the player's best.
            if (shotsDir == null && !tour && Score > best)
            {
                best = Score;
                newBest = true;
                PlayerPrefs.SetInt(BestKey(mode), best);
                PlayerPrefs.Save();
            }
        }

        // ---- loop ----------------------------------------------------------------------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            time += Time.deltaTime;
            stateTime += Time.deltaTime;
            if (tour) TourInput();
            else HandleInput();

            if (state == State.Title || state == State.Playing || state == State.GameOver)
            {
                if (bot) RunBot(dt);
                if (arcade) asim.Update(dt);
                else sim.Update(dt);
            }
            if (state == State.Playing && Over) EndGame();
            if (state == State.Title)
            {
                // The attract demo takes turns: Arcade, then Classic B, then Modern, and round again.
                demoTime += dt;
                bool demoDone = Over && (arcade || sim.Freeze <= 0f) && stateTime > 3f;
                if (demoDone || demoTime > 24f)
                {
                    demoMode = demoMode == GameMode.Arcade ? GameMode.B : demoMode == GameMode.B ? GameMode.Modern : GameMode.Arcade;
                    demoTime = 0f;
                    NewSim(demoMode, demo: true);
                }
            }

            doorFlash = Mathf.Max(0f, doorFlash - dt * 3f);
            UpdateParticles(dt);
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                floaters[i].Life -= dt;
                floaters[i].Pos.y -= dt * 14f;
                if (floaters[i].Life <= 0f) floaters.RemoveAt(i);
            }

            Render();
            cv.Upload();
            if (modern)
            {
                overlay.Upload();
                stage.Sync(asim, time);
            }
        }

        /// <summary>
        /// --tour: the title and its attract demo, then a real game of each mode in turn (A, B, Arcade, Modern)
        /// with sound and the bot moving the firemen, each cut off at game over or TourGameSeconds, then round
        /// again. Its scores never touch the bests. Esc, or the pad's Back or Start, quits.
        /// </summary>
        void TourInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton6) || Input.GetKeyDown(KeyCode.JoystickButton7))
            {
                Debug.Log("[FireRescue] tour stopped by a key press");
                Application.Quit();
                return;
            }
            switch (state)
            {
                case State.Title:
                    if (stateTime > TourTitleSeconds) StartGame(TourModes[tourNext++ % TourModes.Length]);
                    break;
                case State.Playing:
                    if (stateTime > TourGameSeconds) EndGame();
                    break;
                case State.GameOver:
                    if (stateTime < TourGameOverSeconds) break;
                    if (tourNext % TourModes.Length == 0) ToTitle();
                    else StartGame(TourModes[tourNext++ % TourModes.Length]);
                    break;
            }
        }

        void RunBot(float dt)
        {
            if (arcade)
            {
                asim.InputDir = 0;
                asim.TargetX = asim.BotTargetX() ?? asim.NetX;
                return;
            }
            botCooldown -= dt;
            if (botCooldown > 0f) return;
            int target = sim.BotTargetZone();
            if (target < 0 || target == sim.Zone) return;
            sim.Move(target > sim.Zone ? 1 : -1);
            botCooldown = 0.07f;
        }

        void HandleInput()
        {
            bool left = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            bool right = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool pause = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            if (Input.GetMouseButtonDown(0))
            {
                if (state == State.Playing && arcade) { }
                else if (state == State.Playing)
                {
                    if (Input.mousePosition.x < Screen.width * 0.5f) left = true;
                    else right = true;
                }
                else confirm = true;
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                buzzer.Muted = !buzzer.Muted;
                PlayerPrefs.SetInt("muted", buzzer.Muted ? 1 : 0);
                buzzer.Play(Sfx.Select);
                floaters.Add(new Floater { Text = buzzer.Muted ? "SOUND OFF" : "SOUND ON", Pos = new Vector2(160, 30), Life = 1f, Color = Art.White });
            }

            switch (state)
            {
                case State.Title:
                    if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) StartGame(GameMode.Modern);
                    else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) StartGame(GameMode.Arcade);
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.B)) StartGame(GameMode.B);
                    else if (confirm || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) StartGame(GameMode.A);
                    else if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                    break;
                case State.Playing:
                    if (pause) { state = State.Paused; buzzer.Play(Sfx.Pause); break; }
                    if (bot) break;
                    if (arcade)
                    {
                        // Arcade: hold to walk the net; or hold the mouse / a finger and it follows.
                        int dir = 0;
                        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) dir--;
                        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) dir++;
                        asim.InputDir = dir;
                        asim.TargetX = dir == 0 && Input.GetMouseButton(0) ? CanvasX(Input.mousePosition.x) : (float?)null;
                        break;
                    }
                    if (left) sim.Move(-1);
                    if (right) sim.Move(1);
                    break;
                case State.Paused:
                    if (pause || confirm) { state = State.Playing; buzzer.Play(Sfx.Pause); }
                    else if (Input.GetKeyDown(KeyCode.Q)) { ToTitle(); buzzer.Play(Sfx.Back); }
                    break;
                case State.GameOver:
                    if (stateTime < 1.0f) break;
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) StartGame(GameMode.A);
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) StartGame(GameMode.B);
                    else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) StartGame(GameMode.Arcade);
                    else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) StartGame(GameMode.Modern);
                    else if (confirm || pause) { ToTitle(); buzzer.Play(Sfx.Back); }
                    break;
            }
        }

        void UpdateParticles(float dt)
        {
            if (fx.NextDouble() < dt * 22)
                particles.Add(new Particle
                {
                    Pos = new Vector2(Art.BuildingX + (float)fx.NextDouble() * Art.BuildingW, Art.BuildingTop - 6),
                    Vel = new Vector2(6f + (float)fx.NextDouble() * 8f, -10f - (float)fx.NextDouble() * 6f),
                    Life = 0f, MaxLife = 3.5f + (float)fx.NextDouble() * 2f, Size = 2f
                });
            if (fx.NextDouble() < dt * 14)
                particles.Add(new Particle
                {
                    Pos = new Vector2(Art.BuildingX + (float)fx.NextDouble() * Art.BuildingW, Art.BuildingTop - 4),
                    Vel = new Vector2(-4f + (float)fx.NextDouble() * 14f, -20f - (float)fx.NextDouble() * 20f),
                    Life = 0f, MaxLife = 0.8f + (float)fx.NextDouble() * 1.2f, Ember = true
                });
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.Life += dt;
                p.Pos += p.Vel * dt;
                if (!p.Ember) p.Size += dt * 2.2f;
                else p.Vel.x += (float)(fx.NextDouble() - 0.5) * 40f * dt;
                if (p.Life >= p.MaxLife) particles.RemoveAt(i);
                else particles[i] = p;
            }
        }

        // ---- drawing -------------------------------------------------------------------

        void Render()
        {
            cv.CopyFrom(Art.Backdrop);
            Art.Stars(cv, time);

            foreach (Particle p in particles)
                if (!p.Ember)
                {
                    float a = 0.32f * (1f - p.Life / p.MaxLife);
                    cv.Circle(Mathf.RoundToInt(p.Pos.x), Mathf.RoundToInt(p.Pos.y), Mathf.RoundToInt(p.Size), Art.C(70, 64, 74), a);
                }

            Art.Flames(cv, time);
            Art.WindowFires(cv, time, !arcade && mode == GameMode.B, classicJumpWindows: !arcade);
            Art.Ambulance(cv, time, doorFlash);

            if (arcade)
            {
                ArcadeView.Draw(cv, asim, time, sprites: !modern);
            }
            else
            {
                // People waiting at the windows.
                DrawWaiting();

                float crewX = Track.ZoneX[sim.Zone];
                Art.Crew(cv, crewX, sim.NetSag);

                foreach (Jumper j in sim.Jumpers) DrawJumper(j);
            }

            foreach (Particle p in particles)
                if (p.Ember)
                {
                    float a = 1f - p.Life / p.MaxLife;
                    cv.Blend(Mathf.RoundToInt(p.Pos.x), Mathf.RoundToInt(p.Pos.y), p.Life < 0.3f ? Art.Yellow : Art.Orange, a);
                }

            ui = modern ? overlay : cv;
            if (modern) overlay.Clear();
            foreach (Floater f in floaters)
                ui.TextCentered(f.Text, Mathf.RoundToInt(f.Pos.x), Mathf.RoundToInt(f.Pos.y), f.Color, 1, true, Mathf.Clamp01(f.Life * 2f));

            if (MissFlash > 0f) ui.RectBlend(0, 0, Art.W, Art.H, Art.Red, MissFlash * 0.35f);
            if (MilestoneFlash > 0f && Mathf.Repeat(time * 6f, 1f) < 0.5f) ui.RectBlend(0, 0, Art.W, Art.H, Art.Yellow, 0.12f);

            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Playing: DrawHud(); if (stateTime < 1.2f) ui.TextCentered("READY!", 160, 70, Art.Yellow, 2); break;
                case State.Paused: DrawHud(); DrawPanel("PAUSED", "ENTER OR P TO GO ON", "Q FOR THE TITLE"); break;
                case State.GameOver: DrawHud(); DrawGameOver(); break;
            }
        }

        void DrawWaiting()
        {
            bool topBusy = false, lowBusy = false;
            foreach (Jumper j in sim.Jumpers)
            {
                if (j.Fallen) continue;
                if (!j.Low && j.Index == 0) topBusy = true;
                if (j.Low && j.Index == Track.LowStart) lowBusy = true;
            }
            // Someone always waits in the jump window, waving, until it is their turn.
            if (!topBusy) WaveAt(Track.TopWindow, 3);
            if (sim.Mode == GameMode.B && !lowBusy) WaveAt(Track.LowWindow, 1);
        }

        void WaveAt(Vector2 p, int shirt)
        {
            PixelSprite s = Art.JumperRot[shirt][0];
            int bob = Mathf.Repeat(time * 2.5f + shirt, 1f) < 0.5f ? 0 : 1;
            cv.Sprite(s, Mathf.RoundToInt(p.x - s.W / 2f), Mathf.RoundToInt(p.y - s.H / 2f) + bob + 1, false, 0.55f);
        }

        void DrawJumper(Jumper j)
        {
            if (j.Fallen)
            {
                float k = 1f - j.FallenTimer / GameSim.MissFreeze; // 0..1
                float x = Track.ZoneX[Mathf.Max(0, j.FallZone)] + 10f;
                float y = Mathf.Lerp(Track.CatchY, Track.GroundY, Mathf.Clamp01(k * 4f));
                PixelSprite lying = Art.JumperRot[j.Shirt][1];
                bool blink = j.FallenTimer < 0.4f && Mathf.Repeat(time * 10f, 1f) < 0.5f;
                if (!blink) cv.SpriteCentered(lying, x, y);
                // Dizzy stars.
                for (int s = 0; s < 3; s++)
                {
                    float a = time * 6f + s * 2.1f;
                    cv.Set(Mathf.RoundToInt(x + 6 + Mathf.Cos(a) * 5f), Mathf.RoundToInt(y - 7 + Mathf.Sin(a) * 2f), Art.Yellow);
                }
                return;
            }

            // A jumper glides toward its next spot over the whole tick and is exactly on it when the tick moves it
            // there, so one reaching a net index is on the net when the sim bounces it (RFR-T18) and leaves at once;
            // one waiting on a net for the crew stays put.
            float lead = sim.Phase;
            if (sim.Freeze > 0f || sim.Settled || j.Pending) lead = 0f;
            Vector2 pos = Vector2.Lerp(Track.Pos(j.Index, j.Low), Track.Pos(j.Index + 1, j.Low), lead);
            int shown = j.Index + (lead > 0.5f ? 1 : 0);
            bool falling = shown <= Track.Catch[0] && !j.Pending;
            int rot = falling ? 0 : shown & 3;
            if (j.Pending) rot = 1;
            PixelSprite sp = Art.JumperRot[j.Shirt][rot];
            // On a net the sprite's lowest pixel rests on the net, whichever way up it is.
            float onNet = Track.ZoneOf(j.Index) >= 0 ? 1f - lead : Track.ZoneOf(j.Index + 1) >= 0 ? lead : 0f;
            pos.y += onNet * (Art.NetY - sp.H / 2f - Track.CatchY);
            cv.SpriteCentered(sp, pos.x, pos.y);
        }

        void DrawHud()
        {
            ui.RectBlend(0, 0, Art.W, 12, Art.C(0, 0, 0), 0.45f);
            ui.Text(mode == GameMode.A ? "GAME A" : mode == GameMode.B ? "GAME B" : modern ? "MODERN" : "ARCADE", 4, 3, Art.Grey);
            ui.Text("SCORE " + Score.ToString("0000"), 222, 3, Art.White);
            ui.Text("MISS", 118, 3, Art.Grey);
            for (int i = 0; i < GameSim.MaxMisses; i++)
            {
                bool on = i < Misses;
                int x = 146 + i * 10;
                ui.Rect(x, 3, 7, 7, on ? Art.Red : Art.C(50, 50, 60));
                if (on) ui.Text("X", x + 1, 3, Art.White, 1, false);
            }
            ui.Text("SAVED " + Saved, 4, 168, Art.Dim, 1, true);
            ui.Text("BEST " + Mathf.Max(best, Score).ToString("0000"), 250, 168, Art.Dim, 1, true);
        }

        void DrawTitle()
        {
            ui.RectBlend(0, 0, Art.W, Art.H, Art.C(0, 0, 10), 0.45f);
            // Title with a heat shimmer.
            const string title = "FIRE RESCUE";
            int tw = ui.TextWidth(title, 3);
            int x0 = 160 - tw / 2;
            for (int i = 0; i < title.Length; i++)
            {
                int dy = Mathf.RoundToInt(Mathf.Sin(time * 4f + i * 0.6f) * 1.5f);
                Color32 c = Color32.Lerp(Art.Yellow, Art.Orange, 0.5f + 0.5f * Mathf.Sin(time * 3f + i));
                ui.Text(title[i].ToString(), x0 + i * 18, 34 + dy, c, 3);
            }
            ui.TextCentered("CATCH THEM. BOUNCE THEM. SAVE THEM.", 160, 62, Art.White);

            bool blink = Mathf.Repeat(stateTime, 1f) < 0.65f;
            if (blink) ui.TextCentered("1 CLASSIC A  2 CLASSIC B  3 ARCADE  4 MODERN", 160, 84, Art.Yellow);
            ui.TextCentered("ARROWS OR A/D MOVE THE NET", 160, 100, Art.Grey);
            ui.TextCentered("P PAUSE   M SOUND   ESC QUIT", 160, 110, Art.Grey);
            ui.TextCentered("BEST A " + PlayerPrefs.GetInt("best_a", 0).ToString("0000") +
                            "  B " + PlayerPrefs.GetInt("best_b", 0).ToString("0000") +
                            "  ARCADE " + PlayerPrefs.GetInt("best_arcade", 0).ToString("0000") +
                            "  MODERN " + PlayerPrefs.GetInt("best_modern", 0).ToString("0000"), 160, 126, Art.White);
            ui.TextCentered("MINDATTIC 2026", 160, 170, Art.Dim, 1);
        }

        void DrawGameOver()
        {
            DrawPanel("GAME OVER", "SCORE " + Score + "   SAVED " + Saved, newBest ? "NEW BEST!" : "BEST " + best);
            if (stateTime > 1.0f && Mathf.Repeat(stateTime, 1f) < 0.65f)
                ui.TextCentered("ENTER: TITLE    1-4: AGAIN", 160, 108, Art.Yellow);
        }

        void DrawPanel(string head, string line1, string line2)
        {
            ui.RectBlend(56, 44, 208, 80, Art.C(10, 8, 20), 0.82f);
            ui.Rect(56, 44, 208, 1, Art.Orange);
            ui.Rect(56, 123, 208, 1, Art.Orange);
            ui.TextCentered(head, 160, 52, Art.Orange, 2);
            ui.TextCentered(line1, 160, 76, Art.White);
            ui.TextCentered(line2, 160, 88, newBest && state == State.GameOver ? Art.Yellow : Art.Grey);
        }

        /// <summary>Where the 320x180 frame sits on screen: the largest quarter-step scale that fits, centred.</summary>
        static Rect FrameRect()
        {
            float scale = Mathf.Min(Screen.width / (float)Art.W, Screen.height / (float)Art.H);
            if (scale >= 1f) scale = Mathf.Floor(scale * 4f) / 4f;
            float w = Art.W * scale, h = Art.H * scale;
            return new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        }

        static float CanvasX(float screenX)
        {
            Rect r = FrameRect();
            return (screenX - r.x) / r.width * Art.W;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || cv == null) return;
            Rect frame = FrameRect();
            GUI.DrawTexture(frame, cv.Tex, ScaleMode.StretchToFill, false);
            if (!modern) return;
            GUI.DrawTexture(frame, stage.Tex, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(frame, overlay.Tex, ScaleMode.StretchToFill, true);
        }

        // ---- self-test screenshots (-shots <dir>) ---------------------------------------

        void Shot(string name)
        {
            Directory.CreateDirectory(shotsDir);
            File.WriteAllBytes(Path.Combine(shotsDir, name + ".png"), cv.Tex.EncodeToPNG());
            Debug.Log("[FireRescue] shot " + name + " mode=" + mode + " score=" + Score + " misses=" + Misses + " saved=" + Saved);
        }

        IEnumerator ShotScript()
        {
            yield return new WaitForSeconds(2.5f);
            Shot("01-title");
            StartGame(GameMode.B);
            bot = true;
            yield return new WaitForSeconds(8f);
            Shot("02-play");
            yield return new WaitForSeconds(12f);
            Shot("03-play-later");
            int before = sim.Score;
            sim.Score = Mathf.Max(sim.Score, 196);
            float t0 = Time.time;
            while (sim.MilestoneFlash <= 0f && Time.time - t0 < 20f) yield return null;
            yield return new WaitForSeconds(0.3f);
            Shot("04-milestone");
            Debug.Log("[FireRescue] bot scored " + before + " before the milestone jump, saved " + sim.Saved + ", misses " + sim.Misses);
            yield return new WaitForSeconds(2.5f);
            bot = false;
            t0 = Time.time;
            while (sim.MissFlash <= 0f && Time.time - t0 < 20f) yield return null;
            yield return new WaitForSeconds(0.35f);
            Shot("05-miss");
            t0 = Time.time;
            while (state != State.GameOver && Time.time - t0 < 30f) yield return null;
            yield return new WaitForSeconds(1.6f);
            Shot("06-gameover");

            // Arcade mode: the bot plays, then lets them fall.
            StartGame(GameMode.Arcade);
            bot = true;
            yield return new WaitForSeconds(9f);
            Shot("07-arcade-play");
            t0 = Time.time;
            while (!HeavyBounce() && Time.time - t0 < 20f) yield return null;
            Shot("08-arcade-bounce");
            asim.SpawnParrot();
            yield return new WaitForSeconds(1.5f);
            Shot("09-arcade-parrot");
            asim.Score = Mathf.Max(asim.Score, 90);   // a busier sky
            yield return new WaitForSeconds(14f);
            Shot("10-arcade-busy");
            Debug.Log("[FireRescue] arcade bot: score " + asim.Score + ", saved " + asim.Saved + ", misses " + asim.Misses);
            bot = false;
            t0 = Time.time;
            while (asim.MissFlash <= 0f && Time.time - t0 < 20f) yield return null;
            yield return new WaitForSeconds(0.5f);
            Shot("11-arcade-miss");
            t0 = Time.time;
            while (state != State.GameOver && Time.time - t0 < 30f) yield return null;
            yield return new WaitForSeconds(1.6f);
            Shot("12-arcade-gameover");

            // Modern mode: the same run with the meshes.
            StartGame(GameMode.Modern);
            bot = true;
            yield return new WaitForSeconds(9f);
            yield return ModernShot("13-modern-play");
            t0 = Time.time;
            while (!HeavyBounce() && Time.time - t0 < 20f) yield return null;
            yield return ModernShot("14-modern-bounce");
            asim.Score = Mathf.Max(asim.Score, 90);
            asim.SpawnParrot();
            yield return new WaitForSeconds(14f);
            yield return ModernShot("15-modern-busy");
            Debug.Log("[FireRescue] modern bot: score " + asim.Score + ", saved " + asim.Saved + ", misses " + asim.Misses);
            bot = false;
            t0 = Time.time;
            while (asim.MissFlash <= 0f && Time.time - t0 < 20f) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return ModernShot("16-modern-miss");
            t0 = Time.time;
            while (state != State.GameOver && Time.time - t0 < 30f) yield return null;
            yield return new WaitForSeconds(1.6f);
            yield return ModernShot("17-modern-gameover");
            Application.Quit();
        }

        /// <summary>A Modern shot at the 3D layer's size: the backdrop canvas, the meshes, then the HUD overlay.</summary>
        IEnumerator ModernShot(string name)
        {
            yield return new WaitForEndOfFrame();
            int w = ModernStage.TexW, h = ModernStage.TexH, k = w / Art.W;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = stage.Tex;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = was;
            Color32[] px = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, c = (y / k) * Art.W + x / k;
                    px[i] = Composite(Composite(cv.Px[c], px[i]), overlay.Px[c]);
                }
            tex.SetPixels32(px);
            Directory.CreateDirectory(shotsDir);
            File.WriteAllBytes(Path.Combine(shotsDir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("[FireRescue] shot " + name + " mode=" + mode + " score=" + Score + " misses=" + Misses + " saved=" + Saved + " bodies=" + asim.Bodies.Count);
        }

        static Color32 Composite(Color32 under, Color32 top)
        {
            Color32 c = Color32.Lerp(under, top, top.a / 255f);
            c.a = 255;
            return c;
        }

        bool HeavyBounce()
        {
            foreach (Body b in asim.Bodies)
                if (b.Phase == BodyPhase.Contact && b.Depth >= 6f && asim.SimTime - b.T0 > b.Dur * 0.4f) return true;
            return false;
        }
    }
}
