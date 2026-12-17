using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    /// <summary>
    /// Modern mode's 3D layer: an orthographic camera mapped 1:1 onto the 320x180 canvas (world x = canvas x,
    /// world y = -canvas y) renders one posed mesh per ArcadeSim body, plus the crew and trampoline, into a
    /// transparent texture, which the game draws between the pixel backdrop and the pixel HUD.
    /// </summary>
    public sealed class ModernStage
    {
        public const int TexW = 1280, TexH = 720;

        public readonly RenderTexture Tex;
        readonly GameObject root;
        readonly Transform cast;
        readonly ModernModels models;
        readonly Dictionary<Body, ModernActor> actors = new Dictionary<Body, ModernActor>();
        readonly List<Body> gone = new List<Body>();
        ModernCrew crew;
        float lastTime;
        Vector3 savedGravity;
        float savedStep;

        public ModernStage()
        {
            models = ModernModels.Load();
            if (models == null) Debug.LogError("[FireRescue] Resources/ModernModels.asset is missing");
            root = new GameObject("Modern Stage");
            cast = new GameObject("Cast").transform;
            cast.SetParent(root.transform, false);

            Tex = new RenderTexture(new RenderTextureDescriptor(TexW, TexH, RenderTextureFormat.ARGB32, 24) { sRGB = true, msaaSamples = 4 })
            {
                name = "ModernStage",
                filterMode = FilterMode.Bilinear
            };

            var camGo = new GameObject("Modern Camera");
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.position = new Vector3(Art.W / 2f, -Art.H / 2f, -200f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Art.H / 2f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowHDR = false;
            cam.targetTexture = Tex;

            // Light from the front, above and left; a generous ambient so small figures read against the night.
            var lightGo = new GameObject("Modern Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            Light sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.6f;
            sun.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(1.05f, 1.02f, 1.1f);

            // The street the fallen ragdolls lie on.
            var street = new GameObject("Street");
            street.transform.SetParent(root.transform, false);
            street.AddComponent<BoxCollider>().size = new Vector3(Art.W * 2f, 20f, 200f);
            street.transform.localPosition = new Vector3(Art.W / 2f, -(Art.Ground + 1) - 10f, 0f);

            root.SetActive(false);
        }

        /// <summary>
        /// While it shows, the ragdolls fall under the sim's own gravity in canvas pixels, stepped at the frame
        /// rate so fast limbs don't pass through the trampoline; the other modes keep Unity's defaults.
        /// </summary>
        public bool Active
        {
            get => root.activeSelf;
            set
            {
                if (root.activeSelf == value) return;
                root.SetActive(value);
                if (value)
                {
                    savedGravity = Physics.gravity;
                    savedStep = Time.fixedDeltaTime;
                    Time.fixedDeltaTime = 1f / 60f;
                }
                else
                {
                    Physics.gravity = savedGravity;
                    Time.fixedDeltaTime = savedStep;
                }
            }
        }

        /// <summary>Make, pose and retire meshes so there is exactly one per body in the sim.</summary>
        public void Sync(ArcadeSim m, float time)
        {
            if (models == null) return;
            Physics.gravity = new Vector3(0f, -ArcadeSim.G * m.Speed * m.Speed, 0f);
            if (crew == null) crew = ModernCrew.Create(root.transform, models);
            crew.Sync(m, Mathf.Clamp(time - lastTime, 0f, 0.1f));
            lastTime = time;
            foreach (Body b in m.Bodies)
            {
                if (!actors.TryGetValue(b, out ModernActor a)) actors[b] = a = new ModernActor(b, models, cast);
                a.Pose(m, b, time, models);
            }
            gone.Clear();
            foreach (Body b in actors.Keys)
                if (!m.Bodies.Contains(b)) gone.Add(b);
            foreach (Body b in gone)
            {
                actors[b].Destroy();
                actors.Remove(b);
            }
        }

        public void Clear()
        {
            foreach (ModernActor a in actors.Values) a.Destroy();
            actors.Clear();
        }
    }
}
