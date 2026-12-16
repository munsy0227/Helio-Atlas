// SPDX-License-Identifier: GPL-3.0-only

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HelioAtlas.Editor
{
    // Keep post-processing variants in the standalone build and expose the defaults in the Inspector.
    internal static class OpticsProfile
    {
        private const string Path = "Assets/HelioAtlas/Resources/Atlas/Observatory.asset";

        public static void Ensure()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(Path))
            {
                return;
            }
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Path);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = .81f;
            bloom.intensity.value = .64f;
            bloom.scatter.value = .79f;
            bloom.highQualityFiltering.value = true;
            bloom.maxIterations.value = 7;
            bloom.clamp.value = 16;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var grade = profile.Add<ColorAdjustments>(true);
            grade.contrast.value = 5;
            grade.saturation.value = 4;
            grade.postExposure.value = .15f;
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = .19f;
            vignette.smoothness.value = .55f;
            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.value = .055f;
            grain.response.value = .79f;

            foreach (var item in profile.components)
            {
                item.name = item.GetType().Name;
                AssetDatabase.AddObjectToAsset(item, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }
    }
}
