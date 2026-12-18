using System;
using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    public enum GameMode { A, B, Arcade, Modern }

    public enum Sfx { Tick, Move, Bounce, Rescue, Miss, Milestone, Start, GameOver, Pause, Boing, BoingHeavy, BoingLight, Bark, Meow, Squawk, LastMiss, Back, Select }

    /// <summary>
    /// The fixed path every jumper follows, one index per game tick: out of a window, down onto
    /// the left net, two bounces to the middle and right nets, then into the ambulance.
    /// </summary>
    public static class Track
    {
        public const int Rescued = 22;                       // reaching this index = in the ambulance
        public static readonly int[] Catch = { 4, 11, 18 };  // the net arrivals, zones 0..2
        public static readonly float[] ZoneX = { 100f, 165f, 230f };
        public const float CatchY = 144f;                    // jumper centre when on the net
        public const float GroundY = 153f;                   // jumper centre when lying on the ground
        public static readonly Vector2 TopWindow = new Vector2(54f, 42f);
        public static readonly Vector2 LowWindow = new Vector2(54f, 90f);
        public const int LowStart = 2;                       // the low window joins the path here
        public static readonly Vector2 Door = new Vector2(272f, 132f);

        public static int ZoneOf(int index) => Array.IndexOf(Catch, index);

        public static Vector2 Pos(int i, bool low)
        {
            if (i <= Catch[0])
            {
                Vector2 from = low ? LowWindow : TopWindow;
                float t = low ? Mathf.Clamp01((i - LowStart) / (float)(Catch[0] - LowStart)) : i / (float)Catch[0];
                float x = Mathf.Lerp(from.x, ZoneX[0], Mathf.Sqrt(t));
                float y = Mathf.Lerp(from.y, CatchY, t * t);
                return new Vector2(x, y);
            }
            if (i <= Catch[1]) return Arc(new Vector2(ZoneX[0], CatchY), new Vector2(ZoneX[1], CatchY), (i - Catch[0]) / 7f, 84f);
            if (i <= Catch[2]) return Arc(new Vector2(ZoneX[1], CatchY), new Vector2(ZoneX[2], CatchY), (i - Catch[1]) / 7f, 84f);
            return Arc(new Vector2(ZoneX[2], CatchY), Door, (i - Catch[2]) / (float)(Rescued - Catch[2]), 40f);
        }

        static Vector2 Arc(Vector2 a, Vector2 b, float t, float height)
            => new Vector2(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t) - height * 4f * t * (1f - t));
    }

    public sealed class Jumper
    {
        public int Index;
        public int Prev;
        public bool Low;
        public int Shirt;
        public bool Pending;        // on a net index, waiting (briefly) for the net to be there
        public float PendingTimer;
        public bool Fallen;
        public float FallenTimer;
        public int FallZone;
    }

    /// <summary>The rules: ticks, fair spawning, catches, misses, milestones. No drawing here.</summary>
    public sealed class GameSim
    {
        public const int MaxMisses = 3;
        public const float MissFreeze = 1.4f;
        public const float MilestoneFreeze = 2.0f;

        public readonly GameMode Mode;
        public int Score;
        public int Misses;
        public int Saved;
        public bool Over;
        public int Zone = 1;
        public float TickTimer;
        public float TickInterval;
        public float Freeze;
        public float NetSag;
        public float MilestoneFlash;
        public float MissFlash;
        public int TickCount;
        public bool Settled;        // a freeze began this tick: hold jumpers at their landed spots until the next tick
        public readonly List<Jumper> Jumpers = new List<Jumper>();

        public Action<Sfx> OnSfx;
        public Action<string, float, float, Color32> OnFloater;

        readonly System.Random rng;
        int ticksSinceSpawn = 99;
        bool sfxThisTick;

        public GameSim(GameMode mode, int seed)
        {
            Mode = mode;
            rng = new System.Random(seed);
            TickInterval = Interval();
            ticksSinceSpawn = 0;
        }

        public float Phase => TickInterval <= 0f ? 0f : Mathf.Clamp01(TickTimer / TickInterval);

        float Interval()
        {
            float start = Mode == GameMode.A ? 0.42f : 0.37f;
            return Mathf.Max(0.18f, start - Score * 0.0011f);
        }

        int MaxActive()
        {
            int baseN = Mode == GameMode.A ? 1 : 2;
            int cap = Mode == GameMode.A ? 4 : 5;
            return Mathf.Min(cap, baseN + Score / 25);
        }

        int MinGap() => Mathf.Max(2, (Mode == GameMode.A ? 4 : 3) - Score / 150);

        float SpawnChance() => Mathf.Min(0.70f, 0.42f + Score * 0.0012f);

        int Alive()
        {
            int n = 0;
            foreach (Jumper j in Jumpers) if (!j.Fallen) n++;
            return n;
        }

        void Emit(Sfx s)
        {
            if (s != Sfx.Tick) sfxThisTick = true;
            OnSfx?.Invoke(s);
        }

        public void Move(int dir)
        {
            if (Over) return;
            int nz = Mathf.Clamp(Zone + dir, 0, 2);
            if (nz == Zone) return;
            Zone = nz;
            Emit(Sfx.Move);
            foreach (Jumper j in Jumpers)
                if (j.Pending && Track.ZoneOf(j.Index) == Zone) CatchJumper(j);
        }

        public void Update(float dt)
        {
            NetSag = Mathf.Max(0f, NetSag - dt);
            MilestoneFlash = Mathf.Max(0f, MilestoneFlash - dt);
            MissFlash = Mathf.Max(0f, MissFlash - dt);

            for (int i = Jumpers.Count - 1; i >= 0; i--)
            {
                Jumper j = Jumpers[i];
                if (!j.Fallen) continue;
                j.FallenTimer -= dt;
                if (j.FallenTimer <= 0f) Jumpers.RemoveAt(i);
            }

            if (Over) return;
            if (Freeze > 0f)
            {
                Freeze -= dt;
                return;
            }

            for (int i = 0; i < Jumpers.Count; i++)
            {
                Jumper j = Jumpers[i];
                if (!j.Pending) continue;
                j.PendingTimer -= dt;
                if (Track.ZoneOf(j.Index) == Zone) CatchJumper(j);
                else if (j.PendingTimer <= 0f) MissJumper(j);
                if (Over || Freeze > 0f) return;
            }

            TickTimer += dt;
            if (TickTimer >= TickInterval)
            {
                TickTimer -= TickInterval;
                Tick();
            }
        }

        void Tick()
        {
            TickCount++;
            sfxThisTick = false;
            Settled = false;
            TickInterval = Interval();

            // A jumper still pending at the next tick is resolved now.
            foreach (Jumper j in Jumpers)
                if (j.Pending)
                {
                    if (Track.ZoneOf(j.Index) == Zone) CatchJumper(j);
                    else MissJumper(j);
                    if (Over) return;
                }

            for (int i = Jumpers.Count - 1; i >= 0; i--)
            {
                Jumper j = Jumpers[i];
                if (j.Fallen) continue;
                j.Prev = j.Index;
                j.Index++;
                if (j.Index >= Track.Rescued)
                {
                    Jumpers.RemoveAt(i);
                    Saved++;
                    Emit(Sfx.Rescue);
                    OnFloater?.Invoke("SAVED!", Track.Door.x - 4f, Track.Door.y - 18f, new Color32(140, 255, 160, 255));
                    continue;
                }
                int zone = Track.ZoneOf(j.Index);
                if (zone >= 0)
                {
                    j.Pending = true;
                    j.PendingTimer = TickInterval * 0.45f;
                    if (zone == Zone) CatchJumper(j);
                }
            }

            TrySpawn();
            if (!sfxThisTick && Alive() > 0) Emit(Sfx.Tick);
        }

        void CatchJumper(Jumper j)
        {
            j.Pending = false;
            Score++;
            NetSag = 0.16f;
            Emit(Sfx.Bounce);
            if (Score == 200 || Score == 500 || (Score > 500 && Score % 500 == 0))
            {
                bool hadMisses = Misses > 0;
                Misses = 0;
                Freeze = MilestoneFreeze;
                Settled = true;
                MilestoneFlash = MilestoneFreeze;
                Emit(Sfx.Milestone);
                OnFloater?.Invoke(hadMisses ? "MISSES CLEARED!" : "BONUS!", 165f, 70f, new Color32(255, 230, 90, 255));
            }
        }

        void MissJumper(Jumper j)
        {
            j.Pending = false;
            j.Fallen = true;
            j.FallenTimer = MissFreeze;
            j.FallZone = Track.ZoneOf(j.Index);
            Misses++;
            Freeze = MissFreeze;
            Settled = true;
            MissFlash = 0.5f;
            OnFloater?.Invoke("OUCH!", Track.ZoneX[Mathf.Max(0, j.FallZone)], 118f, new Color32(255, 90, 70, 255));
            if (Misses >= MaxMisses)
            {
                Over = true;
                Emit(Sfx.GameOver);
            }
            else
            {
                Emit(Misses == MaxMisses - 1 ? Sfx.LastMiss : Sfx.Miss);
            }
        }

        void TrySpawn()
        {
            ticksSinceSpawn++;
            int alive = Alive();
            bool force = alive == 0 && ticksSinceSpawn >= 2;
            if (!force)
            {
                if (alive >= MaxActive()) return;
                if (ticksSinceSpawn < MinGap()) return;
                if (rng.NextDouble() > SpawnChance()) return;
            }

            bool tryLowFirst = Mode == GameMode.B && rng.NextDouble() < 0.5;
            bool[] order = Mode == GameMode.B ? new[] { tryLowFirst, !tryLowFirst } : new[] { false };
            foreach (bool low in order)
            {
                int start = low ? Track.LowStart : 0;
                if (!IsFair(start)) continue;
                Jumpers.Add(new Jumper { Index = start, Prev = start, Low = low, Shirt = rng.Next(6) });
                ticksSinceSpawn = 0;
                return;
            }
        }

        /// <summary>
        /// A new jumper is allowed only if, against every jumper already falling, no two net
        /// arrivals share a tick and there is at least one tick per zone the net has to cross.
        /// </summary>
        bool IsFair(int start)
        {
            foreach (Jumper j in Jumpers)
            {
                if (j.Fallen) continue;
                if (j.Index == start || j.Index == start + 1) return false;
                foreach (int ca in Track.Catch)
                {
                    if (ca <= start) continue;
                    int a = ca - start, za = Track.ZoneOf(ca);
                    foreach (int cb in Track.Catch)
                    {
                        int b;
                        if (cb > j.Index) b = cb - j.Index;
                        else if (cb == j.Index && j.Pending) b = 0;
                        else continue;
                        int zb = Track.ZoneOf(cb);
                        if (a == b) return false;
                        if (Mathf.Abs(a - b) < Mathf.Abs(za - zb)) return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Where a perfect player would want the net next, for the attract-mode demo.</summary>
        public int BotTargetZone()
        {
            int best = int.MaxValue, zone = -1;
            foreach (Jumper j in Jumpers)
            {
                if (j.Fallen) continue;
                foreach (int c in Track.Catch)
                {
                    int t;
                    if (c > j.Index) t = c - j.Index;
                    else if (c == j.Index && j.Pending) t = 0;
                    else continue;
                    if (t < best) { best = t; zone = Track.ZoneOf(c); }
                }
            }
            return zone;
        }
    }
}
