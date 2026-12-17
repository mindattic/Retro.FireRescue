using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    /// <summary>
    /// A ragdoll made at run time from a Humanoid's bones: capsules and spheres sized from the bone lengths,
    /// joined by limited CharacterJoints. The hips stay kinematic and follow wherever the sim puts the body, so
    /// landings stay exactly as fair as the sim says, while the head and limbs flop under gravity and against
    /// the trampoline; Limp lets the hips go too. Sizes are in canvas pixels, like everything in the 3D layer.
    /// </summary>
    public sealed class ModernRagdoll
    {
        const float MaxLimbSpeed = 260f;    // px/s relative to the hips: no limb ever flies off

        readonly Rigidbody hips;
        readonly List<Rigidbody> parts = new List<Rigidbody>();
        bool limp;

        public ModernRagdoll(Animator a, float height, Vector3 velocity)
        {
            Transform Bone(HumanBodyBones b) => a.GetBoneTransform(b);
            Transform hipsBone = Bone(HumanBodyBones.Hips), spine = Bone(HumanBodyBones.Spine), head = Bone(HumanBodyBones.Head);
            Transform chest = Bone(HumanBodyBones.Chest) ?? spine;
            Transform neck = Bone(HumanBodyBones.Neck) ?? head;

            float hipWidth = Vector3.Distance(Bone(HumanBodyBones.LeftUpperLeg).position, Bone(HumanBodyBones.RightUpperLeg).position);
            float shoulders = Vector3.Distance(Bone(HumanBodyBones.LeftUpperArm).position, Bone(HumanBodyBones.RightUpperArm).position);

            hips = Part(hipsBone, null, 3f);
            Sphere(hipsBone, Vector3.Lerp(hipsBone.position, spine.position, 0.5f), hipWidth * 0.75f);

            Rigidbody torso = Part(spine, hips, 2.5f);
            Capsule(spine, neck.position, shoulders * 0.4f);
            Limit(spine, 15f, 25f, 15f, neck.position);

            Part(head, torso, 0.8f);
            float headR = height * 0.08f;
            Vector3 up = (head.position - neck.position).normalized;
            if (head == neck) up = (head.position - chest.position).normalized;
            Sphere(head, head.position + up * headR, headR);
            Limit(head, 20f, 30f, 25f, head.position + up * headR);

            Limb(Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.LeftLowerLeg), Bone(HumanBodyBones.LeftFoot), hips, 1f, 0.7f, 0.2f, 55f, 25f);
            Limb(Bone(HumanBodyBones.RightUpperLeg), Bone(HumanBodyBones.RightLowerLeg), Bone(HumanBodyBones.RightFoot), hips, 1f, 0.7f, 0.2f, 55f, 25f);
            Limb(Bone(HumanBodyBones.LeftUpperArm), Bone(HumanBodyBones.LeftLowerArm), Bone(HumanBodyBones.LeftHand), torso, 0.5f, 0.35f, 0.17f, 80f, 50f);
            Limb(Bone(HumanBodyBones.RightUpperArm), Bone(HumanBodyBones.RightLowerArm), Bone(HumanBodyBones.RightHand), torso, 0.5f, 0.35f, 0.17f, 80f, 50f);

            // Its own parts never collide with each other: the joints alone hold the shape.
            var colliders = new List<Collider>();
            foreach (Rigidbody rb in parts) colliders.AddRange(rb.GetComponents<Collider>());
            for (int i = 0; i < colliders.Count; i++)
                for (int j = i + 1; j < colliders.Count; j++)
                    Physics.IgnoreCollision(colliders[i], colliders[j]);

            foreach (Rigidbody rb in parts)
                if (!rb.isKinematic) rb.linearVelocity = velocity;
        }

        Rigidbody Part(Transform bone, Rigidbody parent, float mass)
        {
            Rigidbody rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = parent == null;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 3f;
            rb.solverIterations = 12;
            rb.solverVelocityIterations = 4;
            rb.maxAngularVelocity = 25f;
            rb.maxDepenetrationVelocity = 60f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            parts.Add(rb);
            return rb;
        }

        void Limb(Transform upper, Transform lower, Transform end, Rigidbody parent, float upperMass, float lowerMass, float girth, float swing, float swing2)
        {
            if (upper == null || lower == null || end == null) return;
            float r = Vector3.Distance(upper.position, lower.position) * girth;
            Rigidbody top = Part(upper, parent, upperMass);
            Capsule(upper, lower.position, r);
            Limit(upper, 20f, swing, swing2, lower.position);
            Part(lower, top, lowerMass);
            Capsule(lower, end.position, r * 0.85f);
            Limit(lower, 10f, swing * 0.8f, 10f, end.position);
        }

        static void Capsule(Transform bone, Vector3 endWorld, float radiusWorld)
        {
            Vector3 end = bone.InverseTransformPoint(endWorld);
            Vector3 abs = new Vector3(Mathf.Abs(end.x), Mathf.Abs(end.y), Mathf.Abs(end.z));
            int axis = abs.x > abs.y && abs.x > abs.z ? 0 : abs.y > abs.z ? 1 : 2;
            float r = radiusWorld / Mathf.Max(0.0001f, bone.lossyScale.x);
            CapsuleCollider c = bone.gameObject.AddComponent<CapsuleCollider>();
            c.direction = axis;
            c.center = end * 0.5f;
            c.radius = r;
            c.height = end.magnitude + r;
        }

        static void Sphere(Transform bone, Vector3 centreWorld, float radiusWorld)
        {
            SphereCollider c = bone.gameObject.AddComponent<SphereCollider>();
            c.center = bone.InverseTransformPoint(centreWorld);
            c.radius = radiusWorld / Mathf.Max(0.0001f, bone.lossyScale.x);
        }

        /// <summary>Twists a little about the bone and swings within limits, most freely in the picture's plane.</summary>
        static void Limit(Transform bone, float twist, float swing, float swing2, Vector3 endWorld)
        {
            CharacterJoint j = bone.gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = bone.parent.GetComponentInParent<Rigidbody>();
            Vector3 along = bone.InverseTransformDirection(endWorld - bone.position).normalized;
            Vector3 across = Vector3.Cross(along, bone.InverseTransformDirection(Vector3.forward)).normalized;
            if (across.sqrMagnitude < 0.5f) across = Vector3.Cross(along, Vector3.up).normalized;
            j.axis = along;
            j.swingAxis = across;
            j.lowTwistLimit = new SoftJointLimit { limit = -twist };
            j.highTwistLimit = new SoftJointLimit { limit = twist };
            j.swing1Limit = new SoftJointLimit { limit = swing };
            j.swing2Limit = new SoftJointLimit { limit = swing2 };
            j.enableProjection = true;
            j.projectionDistance = 0.5f;
            j.projectionAngle = 10f;
            j.enablePreprocessing = false;
        }

        /// <summary>Carry the hips to where the sim has the body; keep every limb within reach of them.</summary>
        public void Follow(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            if (limp) return;
            hips.MovePosition(position);
            hips.MoveRotation(rotation);
            foreach (Rigidbody rb in parts)
            {
                if (rb.isKinematic) continue;
                Vector3 rel = rb.linearVelocity - velocity;
                if (rel.sqrMagnitude > MaxLimbSpeed * MaxLimbSpeed) rb.linearVelocity = velocity + rel.normalized * MaxLimbSpeed;
            }
        }

        /// <summary>Let go of the hips too: the whole body drops onto the street.</summary>
        public void Limp(Vector3 velocity)
        {
            if (limp) return;
            limp = true;
            hips.isKinematic = false;
            hips.linearVelocity = velocity;
        }
    }
}
