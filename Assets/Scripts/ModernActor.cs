using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace FireRescue
{
    /// <summary>
    /// One Modern mode mesh standing in for one ArcadeSim body: placed at its Pos and Angle (world x = canvas x,
    /// world y = -canvas y), squashed like the sprite, and playing the clip its phase calls for. People animate
    /// while they wait in the windows; once they jump they become ragdolls whose hips follow the sim, and once
    /// they have fallen they go limp on the street.
    /// </summary>
    public sealed class ModernActor
    {
        // Sizes in canvas pixels: people by height, animals by their longest side.
        const float AdultHeight = 25f, BabyScale = 0.45f, BabyHead = 1.6f;
        const float DogSize = 11f, CatSize = 10f, ParrotSize = 8f;
        const float WindowW = 12f, WindowH = 17f;    // what fits inside a 13x18 window

        static readonly Color[] ParrotColours = { new Color(0.27f, 0.78f, 0.35f), new Color(0.24f, 0.59f, 0.9f), new Color(0.98f, 0.78f, 0.2f) };
        static int serial;
        static readonly Dictionary<Material, Material> matte = new Dictionary<Material, Material>();

        readonly Transform root, spin, yaw;
        readonly Renderer[] renderers;
        readonly Animator animator;
        readonly GameObject model;
        ModernRagdoll ragdoll;
        Transform hipsTarget;               // where the hips ride on the sim's body, once the ragdoll has them
        Vector2 lastPos;
        float lastTime = -1f;
        readonly Kind kind;
        readonly float width, height;    // in canvas pixels, at full size
        readonly float depth;
        PlayableGraph graph;
        AnimationClipPlayable playable;
        AnimationClip current;
        float lastX;
        bool facingLeft;

        public ModernActor(Body b, ModernModels models, Transform parent)
        {
            kind = b.Kind;
            root = new GameObject(kind + " " + serial).transform;
            root.SetParent(parent, false);
            spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);
            yaw = new GameObject("Yaw").transform;
            yaw.SetParent(spin, false);
            depth = -(serial++ % 8) * 4f;   // keep overlapping meshes from cutting into each other

            model = Object.Instantiate(PrefabFor(b, models), yaw, false);
            renderers = model.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Matte(mats[i]);
                r.sharedMaterials = mats;
            }
            model.transform.localPosition = -bounds.center;
            if (kind == Kind.Parrot)
            {
                // The parrot's texture did not survive the conversion: give it one of the pixel parrots' colours.
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", ParrotColours[b.Variant % ParrotColours.Length]);
                foreach (Renderer r in renderers) r.SetPropertyBlock(tint);
            }

            bool person = kind <= Kind.Baby;
            float target = kind == Kind.Dog ? DogSize : kind == Kind.Cat ? CatSize : kind == Kind.Parrot ? ParrotSize : AdultHeight;
            if (kind == Kind.Baby) target *= BabyScale;
            float measured = person ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float scale = target / Mathf.Max(0.0001f, measured);
            yaw.localScale = Vector3.one * scale;
            height = bounds.size.y * scale;
            width = (person ? height * 0.45f : Mathf.Max(bounds.size.x, bounds.size.z) * scale);

            animator = model.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                if (animator.isHuman) ShapeBones(kind);
            }
            lastX = b.Pos.x;
            lastPos = b.Pos;
        }

        /// <summary>
        /// The models' colours came from glTF, where they are linear, but were imported as if sRGB, so they
        /// render far too dark: share one corrected copy of each material instead.
        /// </summary>
        public static Material Matte(Material src)
        {
            if (src == null) return null;
            if (matte.TryGetValue(src, out Material m)) return m;
            m = new Material(src) { name = src.name + " (matte)" };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor").gamma);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            matte[src] = m;
            return m;
        }

        static GameObject PrefabFor(Body b, ModernModels m)
        {
            switch (b.Kind)
            {
                case Kind.Man:
                case Kind.BigMan: return m.Men[b.Variant % m.Men.Length];
                case Kind.Woman:
                case Kind.BigWoman: return m.Women[b.Variant % m.Women.Length];
                case Kind.Baby: return (b.Variant & 1) == 0 ? m.Men[2] : m.Women[2];
                case Kind.Dog: return m.Dog;
                case Kind.Cat: return m.Cat;
                default: return m.Parrot;
            }
        }

        /// <summary>Babies get a big head; larger people a broader body (bone x/z run across it).</summary>
        void ShapeBones(Kind k)
        {
            if (k == Kind.Baby)
            {
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (head != null) head.localScale = Vector3.one * BabyHead;
            }
            else if (k == Kind.BigMan || k == Kind.BigWoman)
            {
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Transform spineBone = animator.GetBoneTransform(HumanBodyBones.Spine);
                if (hips != null) hips.localScale = new Vector3(1.3f, 1f, 1.3f);
                if (spineBone != null) spineBone.localScale = new Vector3(1.1f, 1f, 1.1f);
            }
        }

        public void Pose(ArcadeSim m, Body b, float time, ModernModels models)
        {
            float tau = m.SimTime - b.T0;
            bool waiting = b.Phase == BodyPhase.Waiting;
            bool visible = !(b.Phase == BodyPhase.Fallen && b.FallenTimer < 0.4f && Mathf.Repeat(time * 10f, 1f) < 0.5f);
            foreach (Renderer r in renderers) r.enabled = visible;

            float dx = b.Pos.x - lastX;
            if (Mathf.Abs(dx) > 0.01f) facingLeft = dx < 0f;
            lastX = b.Pos.x;

            float fit = 1f;
            if (waiting) fit = Mathf.Min(1f, WindowW / width, WindowH / height) * Mathf.Clamp01(tau / 0.2f);
            float bob = kind == Kind.Parrot && b.Phase == BodyPhase.Flying ? Mathf.Sin(time * 25f) * 0.6f : 0f;
            root.localPosition = new Vector3(b.Pos.x, -b.Pos.y + bob, depth);
            root.localScale = new Vector3(b.SquashX * fit, b.SquashY * fit, fit);

            float angle = kind == Kind.Parrot ? 0f : b.Angle;
            if (waiting && tau > ArcadeSim.Wait - 0.25f) angle = 0.25f;   // crouch to jump
            spin.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);

            bool person = kind <= Kind.Baby;
            float turn;
            if (person) turn = waiting ? 180f : 180f + ((b.Variant & 1) == 0 ? -25f : 25f);
            else if (waiting) turn = 135f;
            else turn = facingLeft ? -110f : 110f;
            yaw.localRotation = Quaternion.Euler(0f, turn, 0f);

            Vector3 velocity = Vector3.zero;
            if (lastTime >= 0f && time > lastTime) velocity = new Vector3(b.Pos.x - lastPos.x, lastPos.y - b.Pos.y, 0f) / (time - lastTime);
            lastPos = b.Pos;
            lastTime = time;

            if (animator == null) return;
            if (animator.isHuman && !waiting)
            {
                if (ragdoll == null) StartRagdoll(velocity);
                if (b.Phase == BodyPhase.Fallen) ragdoll.Limp(velocity);
                else ragdoll.Follow(hipsTarget.position, hipsTarget.rotation, velocity);
                return;
            }
            bool still = waiting || b.Phase == BodyPhase.Fallen;
            switch (kind)
            {
                case Kind.Dog: Play(still ? models.DogIdle : models.DogGallop, 1f); break;
                case Kind.Cat: Play(models.CatRun, still ? 0f : 1f); break;
                case Kind.Parrot: break;
                default: Play(tau > ArcadeSim.Wait - 0.25f ? models.Idle : models.Wave, 1f); break;   // waiting
            }
        }

        /// <summary>
        /// The jump: the clip stops, the mesh leaves the posed hierarchy (at full size, unsquashed) for the cast's
        /// own space, and a marker left on the hips' spot under the posed hierarchy is what the ragdoll's hips follow.
        /// </summary>
        void StartRagdoll(Vector3 velocity)
        {
            Vector3 squash = root.localScale;
            root.localScale = Vector3.one;
            if (graph.IsValid()) graph.Destroy();
            animator.enabled = false;
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            hipsTarget = new GameObject("Hips Target").transform;
            hipsTarget.SetParent(yaw, false);
            hipsTarget.SetPositionAndRotation(hips.position, hips.rotation);
            model.transform.SetParent(root.parent, true);
            ragdoll = new ModernRagdoll(animator, height, velocity);
            root.localScale = squash;
        }

        void Play(AnimationClip clip, float speed)
        {
            if (clip == null) return;
            if (clip != current)
            {
                if (graph.IsValid()) graph.Destroy();
                playable = AnimationPlayableUtilities.PlayClip(animator, clip, out graph);
                current = clip;
            }
            playable.SetSpeed(speed);
        }

        public void Destroy()
        {
            if (graph.IsValid()) graph.Destroy();
            Object.Destroy(model);
            Object.Destroy(root.gameObject);
        }
    }
}
