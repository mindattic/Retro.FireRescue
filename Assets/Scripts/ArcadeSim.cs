using System;
using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    public enum Kind { Man, Woman, BigMan, BigWoman, Baby, Dog, Cat, Parrot }

    public enum BodyPhase { Waiting, Air, Contact, ToAmbulance, Falling, Fallen, Flying }

    /// <summary>One person (or pet) in Arcade mode. Every phase is exact projectile motion from (P0, V0) at time T0.</summary>
    public sealed class Body
    {
        public Kind Kind;
        public int Variant;
        public int Window;
        public BodyPhase Phase;
        public float T0;            // sim time the phase began
        public Vector2 P0, V0;      // phase start position and velocity
        public float Dur;           // Air / ToAmbulance: time to the touchdown; Contact: time on the net
        public float A0, A1;        // spin across the phase, start and end angle
        public Vector2 Pos;
        public float Angle;
        public float SquashX = 1f, SquashY = 1f;
        public float Vb, Vx;        // this body's bounce speed and drift
        public float Depth;         // how far it pushes the net down
        public Vector2 Leap;        // the first jump's velocity out of the window
        public float FallenTimer;
        public float Spin = 1f;     // +1 or -1
        public readonly List<Vector2> Events = new List<Vector2>(); // predicted net touchdowns: (sim time, x)
        public readonly Vector2[] Trail = new Vector2[9];
        public int TrailCount;
        public float TrailTimer;
    }

    /// <summary>
    /// Arcade mode rules: gravity, a trampoline net that moves continuously, and fair spawning. A body is let
    /// out only if, against every touchdown already coming, each of its own touchdowns can be reached at the
    /// net's speed: the same promise Classic makes with ticks, made with predicted landing times and places.
    /// </summary>
    public sealed class ArcadeSim
    {
        public const float G = 220f;
        public const float NetY = Art.NetY;
        public const float NetMinX = 92f, NetMaxX = 238f;
        public const float Reach = 17f;              // a touchdown this close to the net's centre is caught
        public const float NetSpeed = 170f;          // px per sim second
        public const float AmbulanceX = NetMaxX + Reach; // landings beyond the net's reach go to the paramedics
        public const float DoorX = 263f;
        public const float Wait = 0.9f;              // time in the window before jumping
        public const float FallenTime = 1.4f;
        public const int MaxMisses = 3;

        public int Score;
        public int Misses;
        public int Saved;
        public bool Over;
        public float Hold;
        public float NetX = 165f;
        public float NetVel;
        public float Dip, DipVel, DipX;
        public float MilestoneFlash;
        public float MissFlash;
        public float SimTime;
        public int InputDir;
        public float? TargetX;
        public readonly List<Body> Bodies = new List<Body>();

        public Action<Sfx> OnSfx;
        public Action<string, float, float, Color32> OnFloater;

        readonly System.Random rng;
        float spawnTimer = 0.4f;
        float idle;
        Body contact;

        struct Spec
        {
            public float Vb, Vx, Contact, Radius, Mass, Rest;
            public int Flips, FirstFlips;
            public int Weight;
        }

        static readonly Dictionary<Kind, Spec> Specs = new Dictionary<Kind, Spec>
        {
            // Rest is the angle it lies at on the net (people on their backs, the dog legs-up, the cat on its feet).
            [Kind.Man]      = new Spec { Vb = 178f, Vx = 40f, Contact = 0.13f, Radius = 4.5f, Mass = 1.0f, Rest = Mathf.PI / 2f, Flips = 1, FirstFlips = 0, Weight = 22 },
            [Kind.Woman]    = new Spec { Vb = 184f, Vx = 38f, Contact = 0.13f, Radius = 4.5f, Mass = 0.9f, Rest = Mathf.PI / 2f, Flips = 1, FirstFlips = 0, Weight = 22 },
            [Kind.BigMan]   = new Spec { Vb = 142f, Vx = 50f, Contact = 0.17f, Radius = 6.5f, Mass = 1.8f, Rest = Mathf.PI / 2f, Flips = 0, FirstFlips = 0, Weight = 10 },
            [Kind.BigWoman] = new Spec { Vb = 146f, Vx = 48f, Contact = 0.17f, Radius = 6.5f, Mass = 1.7f, Rest = Mathf.PI / 2f, Flips = 0, FirstFlips = 0, Weight = 10 },
            [Kind.Baby]     = new Spec { Vb = 206f, Vx = 33f, Contact = 0.10f, Radius = 3.5f, Mass = 0.4f, Rest = Mathf.PI / 2f, Flips = 2, FirstFlips = 1, Weight = 8 },
            [Kind.Dog]      = new Spec { Vb = 168f, Vx = 44f, Contact = 0.12f, Radius = 3.5f, Mass = 0.8f, Rest = Mathf.PI,      Flips = 1, FirstFlips = 0, Weight = 10 },
            [Kind.Cat]      = new Spec { Vb = 196f, Vx = 36f, Contact = 0.11f, Radius = 3.0f, Mass = 0.6f, Rest = 0f,            Flips = 1, FirstFlips = 1, Weight = 10 },
        };

        public static float RadiusOf(Kind k) => k == Kind.Parrot ? 3f : Specs[k].Radius;
        public static float RestAngleOf(Kind k) => k == Kind.Parrot ? 0f : Specs[k].Rest;

        public ArcadeSim(int seed)
        {
            rng = new System.Random(seed);
        }

        public float Speed => Mathf.Min(1.6f, 1f + Score * 0.003f);
        int MaxActive() => Mathf.Min(6, 1 + Score / 15);
        float SpawnChance() => Mathf.Min(0.85f, 0.5f + Score * 0.003f);

        void Emit(Sfx s) => OnSfx?.Invoke(s);

        public static Vector2 WindowCentre(int w)
        {
            RectInt r = Art.Windows[w];
            return new Vector2(r.x + r.width / 2f, r.y + r.height / 2f + 1f);
        }

        // ---- update ------------------------------------------------------------------

        public void Update(float dt)
        {
            MilestoneFlash = Mathf.Max(0f, MilestoneFlash - dt);
            MissFlash = Mathf.Max(0f, MissFlash - dt);
            for (int i = Bodies.Count - 1; i >= 0; i--)
            {
                Body b = Bodies[i];
                if (b.Phase != BodyPhase.Fallen) continue;
                b.FallenTimer -= dt;
                if (b.FallenTimer <= 0f) Bodies.RemoveAt(i);
            }
            if (Over) { NetVel = 0f; return; }
            if (Hold > 0f) { Hold -= dt; return; }

            float sdt = dt * Speed;
            SimTime += sdt;

            // The net: held keys, or straight toward the pointer / the demo's target.
            float old = NetX, step = NetSpeed * sdt;
            if (TargetX.HasValue) NetX = Mathf.MoveTowards(NetX, Mathf.Clamp(TargetX.Value, NetMinX, NetMaxX), step);
            else NetX = Mathf.Clamp(NetX + InputDir * step, NetMinX, NetMaxX);
            NetVel = dt > 0f ? (NetX - old) / dt : 0f;

            for (int i = Bodies.Count - 1; i >= 0; i--)
            {
                if (i >= Bodies.Count) continue;
                Step(Bodies[i], i);
                if (Over) break;
            }

            // The net's spring: driven by whoever is on it, free (and wobbling) otherwise.
            if (contact == null)
            {
                DipVel += (-520f * Dip - 13f * DipVel) * sdt;
                Dip = Mathf.Clamp(Dip + DipVel * sdt, -5f, 12f);
            }

            if (!Over) TrySpawn(sdt);
        }

        void Step(Body b, int index)
        {
            float tau = SimTime - b.T0;
            Spec sp = b.Kind == Kind.Parrot ? default : Specs[b.Kind];
            switch (b.Phase)
            {
                case BodyPhase.Waiting:
                    b.Pos = WindowCentre(b.Window);
                    b.Angle = 0f;
                    if (tau < Wait) break;
                    if (b.Kind == Kind.Parrot)
                    {
                        b.Phase = BodyPhase.Flying;
                        b.T0 += Wait;
                        b.P0 = b.Pos;
                        Emit(Sfx.Squawk);
                        OnFloater?.Invoke("SQUAWK!", b.Pos.x + 14f, b.Pos.y - 10f, new Color32(120, 230, 120, 255));
                        break;
                    }
                    b.Phase = BodyPhase.Air;
                    b.T0 += Wait;
                    b.P0 = b.Pos;
                    b.V0 = b.Leap;
                    b.Dur = FirstFall(b.P0.y, b.V0.y, sp.Radius);
                    b.A0 = 0f;
                    b.A1 = sp.Rest + 2f * Mathf.PI * sp.FirstFlips * b.Spin;
                    Step(b, index);
                    break;

                case BodyPhase.Air:
                case BodyPhase.ToAmbulance:
                    Fly(b, tau);
                    b.Angle = Mathf.Lerp(b.A0, b.A1, Mathf.Clamp01(tau / b.Dur));
                    if (sp.Flips == 0) b.Angle += Mathf.Sin(tau * 11f) * 0.22f; // the big ones wobble
                    float stretch = Mathf.Clamp01(1f - tau / 0.25f) * 0.18f;
                    b.SquashX = 1f - stretch * 0.5f;
                    b.SquashY = 1f + stretch;
                    Sample(b);
                    if (b.Phase == BodyPhase.ToAmbulance)
                    {
                        if (b.Pos.x >= DoorX || tau >= b.Dur) Rescue(b, index);
                    }
                    else if (tau >= b.Dur) Touchdown(b, sp);
                    break;

                case BodyPhase.Contact:
                {
                    float k = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tau / b.Dur));
                    Dip = b.Depth * k;
                    DipVel = b.Depth * Mathf.PI / b.Dur * Mathf.Cos(Mathf.PI * Mathf.Clamp01(tau / b.Dur));
                    DipX = Mathf.Clamp(b.P0.x - NetX, -14f, 14f);
                    b.Pos = new Vector2(b.P0.x, NetY - sp.Radius + Dip);
                    b.Angle = sp.Rest;
                    b.SquashX = 1f + 0.28f * k;
                    b.SquashY = 1f - 0.32f * k;
                    b.TrailCount = 0;
                    if (tau < b.Dur) break;
                    contact = null;
                    Launch(b, sp);
                    break;
                }

                case BodyPhase.Falling:
                    Fly(b, tau);
                    b.Angle = Mathf.Lerp(b.A0, b.A1, Mathf.Clamp01(tau / 0.3f));
                    b.SquashX = b.SquashY = 1f;
                    float lie = Art.Ground + 1f - LyingHalfHeight(b.Kind);
                    if (b.Pos.y >= lie)
                    {
                        b.Pos.y = lie;
                        b.Phase = BodyPhase.Fallen;
                        b.FallenTimer = FallenTime;
                        b.TrailCount = 0;
                    }
                    break;

                case BodyPhase.Flying:
                    b.Pos = b.P0 + new Vector2(72f * tau, -34f * tau + 3f * Mathf.Sin(tau * 9f));
                    if (b.Pos.x > Art.W + 12f || b.Pos.y < -12f) Bodies.RemoveAt(index);
                    break;
            }
        }

        static void Fly(Body b, float tau) =>
            b.Pos = b.P0 + b.V0 * tau + new Vector2(0f, 0.5f * G * tau * tau);

        void Sample(Body b)
        {
            b.TrailTimer -= Time.deltaTime;
            if (b.TrailTimer > 0f) return;
            b.TrailTimer = 0.035f;
            for (int i = b.Trail.Length - 1; i > 0; i--) b.Trail[i] = b.Trail[i - 1];
            b.Trail[0] = b.Pos;
            b.TrailCount = Mathf.Min(b.TrailCount + 1, b.Trail.Length);
        }

        static float LyingHalfHeight(Kind k) => RadiusOf(k);

        /// <summary>Time from the window to the net: solve y0 + vy t + g t^2 / 2 = NetY - r.</summary>
        static float FirstFall(float y0, float vy, float r)
        {
            float drop = NetY - r - y0;
            return (-vy + Mathf.Sqrt(vy * vy + 2f * G * drop)) / G;
        }

        void Touchdown(Body b, Spec sp)
        {
            float tTouch = b.T0 + b.Dur;
            Vector2 at = b.P0 + b.V0 * b.Dur + new Vector2(0f, 0.5f * G * b.Dur * b.Dur);
            float vy = b.V0.y + G * b.Dur;
            if (b.Events.Count > 0) b.Events.RemoveAt(0);

            if (Mathf.Abs(at.x - NetX) <= Reach)
            {
                b.Phase = BodyPhase.Contact;
                b.T0 = tTouch;
                b.P0 = at;
                b.Dur = sp.Contact;
                b.Depth = Mathf.Clamp(vy * sp.Mass * 0.035f, 3f, 11f);
                contact = b;
                Score++;
                Emit(BounceSfx(b.Kind));
                Milestone();
                return;
            }

            // Nobody there: past the net and onto the pavement.
            b.Phase = BodyPhase.Falling;
            b.T0 = tTouch;
            b.P0 = at;
            b.V0 = new Vector2(b.V0.x * 0.4f, vy);
            b.A0 = b.Angle;
            b.A1 = RestAngleOf(b.Kind);
            b.Events.Clear();
            Misses++;
            MissFlash = 0.5f;
            OnFloater?.Invoke(b.Kind == Kind.Cat ? "HISS!" : b.Kind == Kind.Dog ? "YELP!" : "OUCH!", at.x, 118f, new Color32(255, 90, 70, 255));
            if (Misses >= MaxMisses)
            {
                Over = true;
                Emit(Sfx.GameOver);
            }
            else Emit(Misses == MaxMisses - 1 ? Sfx.LastMiss : Sfx.Miss);
        }

        void Launch(Body b, Spec sp)
        {
            float x = b.P0.x;
            b.T0 += b.Dur;
            b.P0 = new Vector2(x, NetY - sp.Radius);
            b.V0 = new Vector2(b.Vx, -b.Vb);
            b.Dur = 2f * b.Vb / G;
            b.Phase = x + b.Vx * b.Dur > AmbulanceX ? BodyPhase.ToAmbulance : BodyPhase.Air;
            b.A0 = sp.Rest;
            b.A1 = sp.Rest + 2f * Mathf.PI * sp.Flips * b.Spin;
            b.SquashX = b.SquashY = 1f;
        }

        void Rescue(Body b, int index)
        {
            Bodies.RemoveAt(index);
            Saved++;
            Emit(Sfx.Rescue);
            string text;
            switch (b.Kind)
            {
                case Kind.Baby: text = "BABY SAFE!"; break;
                case Kind.Dog: text = "GOOD DOG!"; break;
                case Kind.Cat: text = "PURR..."; break;
                default: text = "SAVED!"; break;
            }
            OnFloater?.Invoke(text, DoorX + 4f, 112f, new Color32(140, 255, 160, 255));
        }

        static Sfx BounceSfx(Kind k)
        {
            switch (k)
            {
                case Kind.BigMan:
                case Kind.BigWoman: return Sfx.BoingHeavy;
                case Kind.Baby: return Sfx.BoingLight;
                case Kind.Dog: return Sfx.Bark;
                case Kind.Cat: return Sfx.Meow;
                default: return Sfx.Boing;
            }
        }

        void Milestone()
        {
            if (Score == 200 || Score == 500 || (Score > 500 && Score % 500 == 0))
            {
                bool hadMisses = Misses > 0;
                Misses = 0;
                MilestoneFlash = GameSim.MilestoneFreeze;
                Emit(Sfx.Milestone);
                OnFloater?.Invoke(hadMisses ? "MISSES CLEARED!" : "BONUS!", 165f, 70f, new Color32(255, 230, 90, 255));
            }
        }

        // ---- spawning ----------------------------------------------------------------

        int Alive()
        {
            int n = 0;
            foreach (Body b in Bodies)
                if (b.Kind != Kind.Parrot && b.Phase != BodyPhase.Falling && b.Phase != BodyPhase.Fallen) n++;
            return n;
        }

        void TrySpawn(float sdt)
        {
            spawnTimer -= sdt;
            int alive = Alive();
            idle = alive == 0 ? idle + sdt : 0f;
            bool force = alive == 0 && idle > 0.6f;
            if (!force)
            {
                if (spawnTimer > 0f) return;
                spawnTimer = 0.55f;
                if (alive >= MaxActive()) return;
                if (rng.NextDouble() > SpawnChance()) return;
            }
            spawnTimer = 0.55f;

            if (!force && rng.NextDouble() < 0.06) { SpawnParrot(); return; }
            for (int attempt = 0; attempt < 5; attempt++)
            {
                Body c = Candidate(PickKind());
                if (c == null) return;
                if (!IsFair(c)) continue;
                Bodies.Add(c);
                idle = 0f;
                return;
            }
        }

        /// <summary>Puts a parrot in a free window now (the -shots self-play uses it too).</summary>
        public void SpawnParrot()
        {
            int w = FreeWindow();
            if (w < 0) return;
            Bodies.Add(new Body { Kind = Kind.Parrot, Variant = rng.Next(3), Window = w, Phase = BodyPhase.Waiting, T0 = SimTime, Pos = WindowCentre(w) });
        }

        Kind PickKind()
        {
            int total = 0;
            foreach (var kv in Specs) total += kv.Value.Weight;
            int roll = rng.Next(total);
            foreach (var kv in Specs)
            {
                if (roll < kv.Value.Weight) return kv.Key;
                roll -= kv.Value.Weight;
            }
            return Kind.Man;
        }

        int FreeWindow()
        {
            for (int tries = 0; tries < 12; tries++)
            {
                int w = rng.Next(Art.Windows.Count);
                bool busy = false;
                foreach (Body b in Bodies)
                    if (b.Phase == BodyPhase.Waiting && b.Window == w) busy = true;
                if (!busy) return w;
            }
            return -1;
        }

        float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        Body Candidate(Kind kind)
        {
            int w = FreeWindow();
            if (w < 0) return null;
            Spec sp = Specs[kind];
            var b = new Body
            {
                Kind = kind,
                Variant = rng.Next(64),
                Window = w,
                Phase = BodyPhase.Waiting,
                T0 = SimTime,
                Pos = WindowCentre(w),
                Vb = sp.Vb * Range(0.95f, 1.05f),
                Vx = sp.Vx * Range(0.95f, 1.05f),
                Spin = rng.NextDouble() < 0.8 ? 1f : -1f,
            };
            Vector2 p = b.Pos;
            float vy = -Range(35f, 80f);
            float t1 = FirstFall(p.y, vy, sp.Radius);
            float target = Range(NetMinX + 4f, NetMinX + 50f);
            b.Leap = new Vector2((target - p.x) / t1, vy);

            // The touchdowns it will make if every one is caught (exactly what Step will do).
            float t = SimTime + Wait + t1, x = target;
            while (true)
            {
                b.Events.Add(new Vector2(t, x));
                float air = 2f * b.Vb / G;
                t += sp.Contact + air;
                x += b.Vx * air;
                if (x > AmbulanceX) break;
            }
            return b;
        }

        bool IsFair(Body c)
        {
            float speed = NetSpeed * 0.75f; // leave a human margin
            foreach (Body b in Bodies)
                foreach (Vector2 f in b.Events)          // events are (sim time, x)
                {
                    if (f.x < SimTime) continue;
                    foreach (Vector2 e in c.Events)
                    {
                        float dt = Mathf.Abs(e.x - f.x), dx = Mathf.Abs(e.y - f.y);
                        if (dt < 0.2f) return false;
                        if (Mathf.Max(0f, dx - Reach) > speed * dt) return false;
                    }
                }
            return true;
        }

        /// <summary>The x of the next touchdown, for the attract demo (and the -shots self-play).</summary>
        public float? BotTargetX()
        {
            float best = float.MaxValue;
            float? x = null;
            foreach (Body b in Bodies)
            {
                if (b.Events.Count == 0) continue;
                Vector2 e = b.Events[0];
                if (e.x < best) { best = e.x; x = e.y; }
            }
            return x;
        }
    }
}
