using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace FireRescue
{
    /// <summary>
    /// Modern mode's crew: two firefighters (the Worker mesh in tan with a red helmet) where the pixel
    /// crew stand, walking with the net and reaching for its ends, and the trampoline between them, a strip mesh
    /// whose middle dips around where the sim says it was hit.
    /// </summary>
    public sealed class ModernCrew : MonoBehaviour
    {
        const float Height = 19f;           // canvas pixels, feet to helmet
        const float Span = 17f;             // the trampoline runs from NetX - Span to NetX + Span
        const float Stand = 20.5f;          // each firefighter's centre from NetX: the pixel crew's 9 px sprites at NetX-25 and NetX+16
        const float Depth = 12f;            // behind the jumpers
        const float WalkPace = 70f;         // net speed (px/s) at which Walk plays at its own speed
        const int Pads = 6;                 // boxes along the cloth for the ragdolls' limbs to land on

        static readonly Color Tan = new Color32(196, 150, 64, 255), Trousers = new Color32(150, 112, 46, 255), Helmet = new Color32(210, 40, 35, 255);

        sealed class Man
        {
            public Transform Root, Yaw;
            public Animator Animator;
            public PlayableGraph Graph;
            public AnimationClipPlayable Playable;
            public AnimationClip Clip;
            public float Phase;
            public Transform UpperL, LowerL, HandL, UpperR, LowerR, HandR;
        }

        readonly Man[] men = new Man[2];
        ModernModels models;
        Transform net;
        readonly Transform[] pads = new Transform[Pads];
        Mesh mesh;
        readonly Vector3[] verts = new Vector3[(2 * (int)Span + 1) * 2 + 8];
        float netX, sink;
        static readonly Dictionary<Material, Material> recoloured = new Dictionary<Material, Material>();

        public static ModernCrew Create(Transform parent, ModernModels models)
        {
            var go = new GameObject("Crew");
            go.transform.SetParent(parent, false);
            ModernCrew crew = go.AddComponent<ModernCrew>();
            crew.models = models;
            for (int i = 0; i < 2; i++) crew.men[i] = crew.MakeMan(i);
            crew.MakeNet();
            return crew;
        }

        Man MakeMan(int side)
        {
            var man = new Man();
            man.Root = new GameObject(side == 0 ? "Firefighter L" : "Firefighter R").transform;
            man.Root.SetParent(transform, false);
            man.Yaw = new GameObject("Yaw").transform;
            man.Yaw.SetParent(man.Root, false);

            GameObject model = Instantiate(models.Firefighter, man.Yaw, false);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Recolour(mats[i]);
                r.sharedMaterials = mats;
            }
            model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            // A little broader than the mesh, to stand as solid as the pixel crew.
            man.Yaw.localScale = new Vector3(1.3f, 1f, 1.3f) * (Height / Mathf.Max(0.0001f, bounds.size.y));
            // Facing the net and half toward us.
            man.Yaw.localRotation = Quaternion.Euler(0f, side == 0 ? 125f : -125f, 0f);

            man.Animator = model.GetComponentInChildren<Animator>();
            man.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            man.Animator.applyRootMotion = false;
            man.UpperL = man.Animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            man.LowerL = man.Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            man.HandL = man.Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            man.UpperR = man.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            man.LowerR = man.Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            man.HandR = man.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            return man;
        }

        /// <summary>The hi-vis vest becomes a tan coat, the trousers go a darker tan and the hard hat (and the vest's bands) red.</summary>
        static Material Recolour(Material src)
        {
            if (src == null) return null;
            if (recoloured.TryGetValue(src, out Material m)) return m;
            m = ModernActor.Matte(src);
            string n = src.name;
            Color? c = n.StartsWith("Worker_Yellow") ? Helmet : n.StartsWith("Worker_Vest") ? Tan
                : n.StartsWith("Brown") || n.StartsWith("LightBrown") ? Trousers : (Color?)null;
            if (c.HasValue)
            {
                m = new Material(m) { name = src.name + " (firefighter)" };
                m.SetColor("_BaseColor", c.Value);
            }
            recoloured[src] = m;
            return m;
        }

        void MakeNet()
        {
            net = new GameObject("Trampoline").transform;
            net.SetParent(transform, false);
            mesh = new Mesh { name = "Trampoline" };
            mesh.MarkDynamic();

            int cols = 2 * (int)Span + 1;
            var uv = new Vector2[verts.Length];
            var normals = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) normals[i] = Vector3.back;
            var mat = new List<int>();
            for (int i = 0; i < cols; i++)
            {
                uv[2 * i] = new Vector2(i * 0.5f, 1f);
                uv[2 * i + 1] = new Vector2(i * 0.5f, 0f);
                if (i == cols - 1) continue;
                int a = 2 * i;
                mat.AddRange(new[] { a, a + 2, a + 1, a + 2, a + 3, a + 1 });
            }
            var posts = new List<int>();
            for (int p = 0; p < 2; p++)
            {
                int a = cols * 2 + p * 4;
                posts.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            }
            PlaceNet(0f, 0f);
            mesh.vertices = verts;
            mesh.uv = uv;
            mesh.normals = normals;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(mat, 0);
            mesh.SetTriangles(posts, 1);
            mesh.bounds = new Bounds(new Vector3(0f, -Art.NetY, 0f), new Vector3(2f * Span + 4f, 40f, 4f));

            // Red and white like the pixel net: a white top edge over alternating red and white.
            var stripes = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            stripes.SetPixels32(new Color32[] { new Color32(205, 40, 40, 255), new Color32(245, 245, 245, 255), new Color32(245, 245, 245, 255), new Color32(245, 245, 245, 255) });
            stripes.Apply();
            Material basis = ModernActor.Matte(models.Firefighter.GetComponentInChildren<Renderer>().sharedMaterial);
            var cloth = new Material(basis) { name = "Trampoline" };
            cloth.SetColor("_BaseColor", Color.white);
            cloth.SetTexture("_BaseMap", stripes);
            cloth.SetFloat("_Cull", 0f);
            var frame = new Material(basis) { name = "Trampoline Frame" };
            frame.SetColor("_BaseColor", new Color32(60, 60, 64, 255));
            frame.SetTexture("_BaseMap", null);
            frame.SetFloat("_Cull", 0f);

            net.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            net.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { cloth, frame };

            // Deep enough front to back to catch a limb at any jumper's depth, thick enough not to be tunnelled.
            for (int i = 0; i < Pads; i++)
            {
                pads[i] = new GameObject("Pad " + i).transform;
                pads[i].SetParent(net, false);
                pads[i].gameObject.AddComponent<BoxCollider>().size = new Vector3(2f * Span / Pads, 8f, 80f);
            }
        }

        static float Sag(float x, float dipX, float dip)
        {
            float dx = x - dipX;
            float span = dx < 0f ? dipX + Span : Span - dipX;
            float f = Mathf.Clamp01(1f - Mathf.Abs(dx) / Mathf.Max(1f, span));
            return dip * f * f * (3f - 2f * f);
        }

        /// <summary>The cloth pinned at both ends, pushed down (or springing up) around where it was hit, as the pixel net is.</summary>
        void PlaceNet(float dipX, float dip)
        {
            int cols = 2 * (int)Span + 1;
            for (int i = 0; i < cols; i++)
            {
                float x = i - Span;
                float y = -(Art.NetY + Sag(x, dipX, dip));
                verts[2 * i] = new Vector3(x, y, 0f);
                verts[2 * i + 1] = new Vector3(x, y - 2f, 0f);
            }
            for (int p = 0; p < 2; p++)
            {
                float x = p == 0 ? -Span - 1f : Span;
                int a = cols * 2 + p * 4;
                verts[a] = new Vector3(x, -Art.NetY + 0.5f, -0.1f);
                verts[a + 1] = new Vector3(x + 1f, -Art.NetY + 0.5f, -0.1f);
                verts[a + 2] = new Vector3(x, -Art.NetY - 2.5f, -0.1f);
                verts[a + 3] = new Vector3(x + 1f, -Art.NetY - 2.5f, -0.1f);
            }
        }

        public void Sync(ArcadeSim m, float dt)
        {
            netX = m.NetX;
            sink = Mathf.MoveTowards(sink, m.Dip > 4f ? Mathf.Clamp((m.Dip - 4f) * 0.25f, 0f, 1.2f) : 0f, dt * 12f);
            net.localPosition = new Vector3(netX, 0f, Depth);
            PlaceNet(m.DipX, m.Dip);
            mesh.vertices = verts;
            for (int i = 0; i < Pads; i++)
            {
                float x = -Span + (i + 0.5f) * 2f * Span / Pads;
                pads[i].localPosition = new Vector3(x, -(Art.NetY + Sag(x, m.DipX, m.Dip)) - 4f, -Depth - 14f);
            }

            float speed = Mathf.Abs(m.NetVel);
            for (int i = 0; i < 2; i++)
            {
                Man man = men[i];
                man.Root.localPosition = new Vector3(netX + (i == 0 ? -Stand : Stand), -Art.Ground - sink, Depth);
                if (speed > 1f)
                {
                    // Facing each other, so one of them walks backwards.
                    float facing = i == 0 ? 1f : -1f;
                    man.Phase += dt * Mathf.Clamp(speed / WalkPace, 0.6f, 2.5f) * Mathf.Sign(m.NetVel) * facing;
                    Play(man, models.Walk, man.Phase);
                }
                else
                {
                    man.Phase += dt;
                    Play(man, models.Idle, man.Phase);
                }
            }
        }

        static void Play(Man man, AnimationClip clip, float phase)
        {
            if (clip == null) return;
            if (clip != man.Clip)
            {
                if (man.Graph.IsValid()) man.Graph.Destroy();
                man.Playable = AnimationPlayableUtilities.PlayClip(man.Animator, clip, out man.Graph);
                man.Playable.SetSpeed(0);
                man.Clip = clip;
            }
            man.Playable.SetTime(Mathf.Repeat(phase, clip.length));
        }

        /// <summary>After the clip has posed them: both arms reach for the trampoline's end on their side.</summary>
        void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                Man man = men[i];
                if (man == null) continue;
                float end = i == 0 ? -Span - 0.5f : Span + 0.5f;
                Vector3 grip = transform.TransformPoint(new Vector3(netX + end, -Art.NetY - 0.5f - sink * 0.5f, Depth));
                Reach(man.UpperL, man.LowerL, man.HandL, grip + transform.forward * 1.2f);
                Reach(man.UpperR, man.LowerR, man.HandR, grip - transform.forward * 1.2f);
            }
        }

        static void Reach(Transform upper, Transform lower, Transform hand, Vector3 target)
        {
            if (upper == null || lower == null || hand == null) return;
            // Straighten the elbow a little, then swing the shoulder so the hand points at the grip.
            Vector3 fore = hand.position - lower.position, arm = lower.position - upper.position;
            lower.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(fore, arm), 0.6f) * lower.rotation;
            upper.rotation = Quaternion.FromToRotation(hand.position - upper.position, target - upper.position) * upper.rotation;
        }

        void OnDestroy()
        {
            foreach (Man man in men)
                if (man != null && man.Graph.IsValid()) man.Graph.Destroy();
        }
    }
}
