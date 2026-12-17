using UnityEngine;

namespace FireRescue
{
    /// <summary>
    /// Modern mode's meshes and clips (Assets/ThirdParty, see THIRD_PARTY.md), gathered into
    /// Resources/ModernModels.asset by the build so the game can load them at run time.
    /// </summary>
    public sealed class ModernModels : ScriptableObject
    {
        public GameObject[] Men;
        public GameObject[] Women;
        public GameObject Dog, Cat, Parrot;
        public GameObject Firefighter;              // Worker.fbx, recoloured at run time
        public AnimationClip Idle, Walk, Wave;      // Worker.fbx's Humanoid clips: every person shares them
        public AnimationClip DogIdle, DogGallop, CatRun;

        public static ModernModels Load() => Resources.Load<ModernModels>("ModernModels");
    }
}
