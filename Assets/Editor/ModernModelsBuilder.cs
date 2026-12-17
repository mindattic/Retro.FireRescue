using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FireRescue.EditorTools
{
    /// <summary>Points Resources/ModernModels.asset at the third-party meshes and clips Modern mode loads.</summary>
    public static class ModernModelsBuilder
    {
        const string AssetPath = "Assets/Resources/ModernModels.asset";
        const string People = "Assets/ThirdParty/Quaternius/People/";
        const string Animals = "Assets/ThirdParty/Quaternius/Animals/";

        static readonly string[] Men = { "BusinessMan", "Suit", "CasualCharacter", "HoodieCharacter", "Punk", "BeachCharacter", "Farmer" };
        static readonly string[] Women = { "AnimatedWoman2", "AnimatedWoman3", "WomanCasual", "WomanInDress" };

        [MenuItem("Fire Rescue/Ensure Modern Models")]
        public static void Ensure()
        {
            var models = AssetDatabase.LoadAssetAtPath<ModernModels>(AssetPath);
            if (models == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                models = ScriptableObject.CreateInstance<ModernModels>();
                AssetDatabase.CreateAsset(models, AssetPath);
            }
            models.Men = Men.Select(n => Model(People + n + ".fbx")).ToArray();
            models.Women = Women.Select(n => Model(People + n + ".fbx")).ToArray();
            models.Dog = Model(Animals + "ShibaInu.fbx");
            models.Cat = Model(Animals + "Cat.fbx");
            models.Parrot = Model("Assets/ThirdParty/PolyByGoogle/Parrot.fbx");
            models.Firefighter = Model(People + "Worker.fbx");
            models.Idle = Clip(People + "Worker.fbx", "Idle");
            models.Walk = Clip(People + "Worker.fbx", "Walk");
            models.Wave = Clip(People + "Worker.fbx", "Wave");
            models.DogIdle = Clip(Animals + "ShibaInu.fbx", "Idle");
            models.DogGallop = Clip(Animals + "ShibaInu.fbx", "Gallop");
            models.CatRun = Clip(Animals + "Cat.fbx", "Run");
            EditorUtility.SetDirty(models);
            AssetDatabase.SaveAssets();
        }

        static GameObject Model(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogError("[FireRescue] missing model " + path);
            return go;
        }

        static AnimationClip Clip(string path, string name)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__") && c.name.EndsWith("|" + name));
            if (clip == null) Debug.LogError("[FireRescue] missing clip " + name + " in " + path);
            return clip;
        }
    }
}
