using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FireRescue.EditorTools
{
    /// <summary>
    /// Import settings for Modern mode's third-party meshes: the Quaternius people (feet already fixed by
    /// Tools/fix_quaternius_feet.py) become Humanoid so one set of clips drives them all; the animals and the
    /// parrot stay Generic. Every clip loops. Logs whether each avatar came out valid.
    /// </summary>
    public class ThirdPartyModelImporter : AssetPostprocessor
    {
        const string Root = "Assets/ThirdParty/";
        const string People = "Assets/ThirdParty/Quaternius/People/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = assetPath.StartsWith(People) ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            importer.clipAnimations = importer.defaultClipAnimations.Select(c => { c.loopTime = true; return c; }).ToArray();
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported.Where(p => p.StartsWith(People)))
            {
                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                    Debug.LogError("[FireRescue] humanoid avatar invalid: " + path);
                else
                    Debug.Log("[FireRescue] humanoid avatar ok: " + path);
            }
        }
    }
}
