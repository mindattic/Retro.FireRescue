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
        Buzzer buzzer;
        GameSim sim;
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

            cv = new PixelCanvas(Art.W, Art.H);
            Art.Init();
            buzzer = new Buzzer(gameObject);
            buzzer.Muted = PlayerPrefs.GetInt("muted", 0) == 1;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-shots") shotsDir = args[i + 1];

            ToTitle();
            if (shotsDir != null) StartCoroutine(ShotScript());
        }

        // ---- state changes -------------------------------------------------------------

        void NewSim(GameMode mode, bool demo)
        {
            sim = new GameSim(mode, demo ? 7 : Environment.TickCount);
            bot = demo;
            sim.OnSfx = s => { if (!bot || state != State.Title) buzzer.Play(s); if (s == Sfx.Rescue) doorFlash = 1f; };
            sim.OnFloater = (text, x, y, c) => floaters.Add(new Floater { Text = text, Pos = new Vector2(x, y), Life = 1.2f, Color = c });
            floaters.Clear();
        }

        void ToTitle()
        {
            state = State.Title;
            stateTime = 0f;
            NewSim(GameMode.B, demo: true);
        }

        void StartGame(GameMode mode)
        {
            NewSim(mode, demo: false);
            state = State.Playing;
            stateTime = 0f;
            newBest = false;
            best = PlayerPrefs.GetInt(BestKey(mode), 0);
            sim.Freeze = 0.9f;
            buzzer.Play(Sfx.Start);
        }

        static string BestKey(GameMode m) => m == GameMode.A ? "best_a" : "best_b";

        void EndGame()
        {
            state = State.GameOver;
            stateTime = 0f;
            // The -shots self-play is a bot with a forced score jump: never let it overwrite the player's best.
            if (shotsDir == null && sim.Score > best)
            {
                best = sim.Score;
                newBest = true;
                PlayerPrefs.SetInt(BestKey(sim.Mode), best);
                PlayerPrefs.Save();
            }
        }

        // ---- loop ----------------------------------------------------------------------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            time += Time.deltaTime;
            stateTime += Time.deltaTime;
            HandleInput();

            if (state == State.Title || state == State.Playing || state == State.GameOver)
            {
                if (bot) RunBot(dt);
                sim.Update(dt);
            }
            if (state == State.Playing && sim.Over) EndGame();
            if (state == State.Title && sim.Over && sim.Freeze <= 0f && stateTime > 3f) NewSim(GameMode.B, demo: true);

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
        }

        void RunBot(float dt)
        {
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
                if (state == State.Playing)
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
                floaters.Add(new Floater { Text = buzzer.Muted ? "SOUND OFF" : "SOUND ON", Pos = new Vector2(160, 30), Life = 1f, Color = Art.White });
            }

            switch (state)
            {
                case State.Title:
                    if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.B)) StartGame(GameMode.B);
                    else if (confirm || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) StartGame(GameMode.A);
                    else if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                    break;
                case State.Playing:
                    if (pause) { state = State.Paused; buzzer.Play(Sfx.Pause); break; }
                    if (bot) break;
                    if (left) sim.Move(-1);
                    if (right) sim.Move(1);
                    break;
                case State.Paused:
                    if (pause || confirm) { state = State.Playing; buzzer.Play(Sfx.Pause); }
                    else if (Input.GetKeyDown(KeyCode.Q)) ToTitle();
                    break;
                case State.GameOver:
                    if (stateTime < 1.0f) break;
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) StartGame(GameMode.A);
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) StartGame(GameMode.B);
                    else if (confirm || pause) ToTitle();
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
            Art.WindowFires(cv, time, sim.Mode == GameMode.B);
            Art.Ambulance(cv, time, doorFlash);

            // People waiting at the windows.
            DrawWaiting();

            float crewX = Track.ZoneX[sim.Zone];
            Art.Crew(cv, crewX, sim.NetSag);

            foreach (Jumper j in sim.Jumpers) DrawJumper(j);

            foreach (Particle p in particles)
                if (p.Ember)
                {
                    float a = 1f - p.Life / p.MaxLife;
                    cv.Blend(Mathf.RoundToInt(p.Pos.x), Mathf.RoundToInt(p.Pos.y), p.Life < 0.3f ? Art.Yellow : Art.Orange, a);
                }

            foreach (Floater f in floaters)
                cv.TextCentered(f.Text, Mathf.RoundToInt(f.Pos.x), Mathf.RoundToInt(f.Pos.y), f.Color, 1, true, Mathf.Clamp01(f.Life * 2f));

            if (sim.MissFlash > 0f) cv.RectBlend(0, 0, Art.W, Art.H, Art.Red, sim.MissFlash * 0.35f);
            if (sim.MilestoneFlash > 0f && Mathf.Repeat(time * 6f, 1f) < 0.5f) cv.RectBlend(0, 0, Art.W, Art.H, Art.Yellow, 0.12f);

            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Playing: DrawHud(); if (stateTime < 1.2f) cv.TextCentered("READY!", 160, 70, Art.Yellow, 2); break;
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

            float tween = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sim.Phase / 0.3f));
            if (sim.Freeze > 0f || sim.Settled) tween = 1f;
            Vector2 a0 = Track.Pos(j.Prev, j.Low), a1 = Track.Pos(j.Index, j.Low);
            Vector2 pos = Vector2.Lerp(a0, a1, tween);
            bool falling = j.Index <= Track.Catch[0] && !j.Pending;
            int rot = falling ? 0 : (j.Index + (tween > 0.5f ? 1 : 0)) & 3;
            if (j.Pending) rot = 1;
            PixelSprite sp = Art.JumperRot[j.Shirt][rot];
            cv.SpriteCentered(sp, pos.x, pos.y);
        }

        void DrawHud()
        {
            cv.RectBlend(0, 0, Art.W, 12, Art.C(0, 0, 0), 0.45f);
            cv.Text(sim.Mode == GameMode.A ? "GAME A" : "GAME B", 4, 3, Art.Grey);
            cv.Text("SCORE " + sim.Score.ToString("0000"), 222, 3, Art.White);
            cv.Text("MISS", 118, 3, Art.Grey);
            for (int i = 0; i < GameSim.MaxMisses; i++)
            {
                bool on = i < sim.Misses;
                int x = 146 + i * 10;
                cv.Rect(x, 3, 7, 7, on ? Art.Red : Art.C(50, 50, 60));
                if (on) cv.Text("X", x + 1, 3, Art.White, 1, false);
            }
            cv.Text("SAVED " + sim.Saved, 4, 168, Art.Dim, 1, true);
            cv.Text("BEST " + Mathf.Max(best, sim.Score).ToString("0000"), 250, 168, Art.Dim, 1, true);
        }

        void DrawTitle()
        {
            cv.RectBlend(0, 0, Art.W, Art.H, Art.C(0, 0, 10), 0.45f);
            // Title with a heat shimmer.
            const string title = "FIRE RESCUE";
            int tw = cv.TextWidth(title, 3);
            int x0 = 160 - tw / 2;
            for (int i = 0; i < title.Length; i++)
            {
                int dy = Mathf.RoundToInt(Mathf.Sin(time * 4f + i * 0.6f) * 1.5f);
                Color32 c = Color32.Lerp(Art.Yellow, Art.Orange, 0.5f + 0.5f * Mathf.Sin(time * 3f + i));
                cv.Text(title[i].ToString(), x0 + i * 18, 34 + dy, c, 3);
            }
            cv.TextCentered("CATCH THEM. BOUNCE THEM. SAVE THEM.", 160, 62, Art.White);

            bool blink = Mathf.Repeat(stateTime, 1f) < 0.65f;
            if (blink) cv.TextCentered("PRESS 1 FOR GAME A  -  2 FOR GAME B", 160, 84, Art.Yellow);
            cv.TextCentered("ARROWS OR A/D MOVE THE NET", 160, 100, Art.Grey);
            cv.TextCentered("P PAUSE   M SOUND   ESC QUIT", 160, 110, Art.Grey);
            cv.TextCentered("BEST A " + PlayerPrefs.GetInt("best_a", 0).ToString("0000") +
                            "    BEST B " + PlayerPrefs.GetInt("best_b", 0).ToString("0000"), 160, 126, Art.White);
            cv.TextCentered("MINDATTIC 2026", 160, 170, Art.Dim, 1);
        }

        void DrawGameOver()
        {
            DrawPanel("GAME OVER", "SCORE " + sim.Score + "   SAVED " + sim.Saved, newBest ? "NEW BEST!" : "BEST " + best);
            if (stateTime > 1.0f && Mathf.Repeat(stateTime, 1f) < 0.65f)
                cv.TextCentered("ENTER: TITLE    1 OR 2: AGAIN", 160, 108, Art.Yellow);
        }

        void DrawPanel(string head, string line1, string line2)
        {
            cv.RectBlend(56, 44, 208, 80, Art.C(10, 8, 20), 0.82f);
            cv.Rect(56, 44, 208, 1, Art.Orange);
            cv.Rect(56, 123, 208, 1, Art.Orange);
            cv.TextCentered(head, 160, 52, Art.Orange, 2);
            cv.TextCentered(line1, 160, 76, Art.White);
            cv.TextCentered(line2, 160, 88, newBest && state == State.GameOver ? Art.Yellow : Art.Grey);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || cv == null) return;
            float scale = Mathf.Min(Screen.width / (float)Art.W, Screen.height / (float)Art.H);
            if (scale >= 1f) scale = Mathf.Floor(scale * 4f) / 4f;
            float w = Art.W * scale, h = Art.H * scale;
            GUI.DrawTexture(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), cv.Tex, ScaleMode.StretchToFill, false);
        }

        // ---- self-test screenshots (-shots <dir>) ---------------------------------------

        void Shot(string name)
        {
            Directory.CreateDirectory(shotsDir);
            File.WriteAllBytes(Path.Combine(shotsDir, name + ".png"), cv.Tex.EncodeToPNG());
            Debug.Log("[FireRescue] shot " + name + " score=" + sim.Score + " misses=" + sim.Misses + " saved=" + sim.Saved);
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
            Application.Quit();
        }
    }
}
