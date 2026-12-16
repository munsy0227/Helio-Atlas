// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HelioAtlas
{
    internal sealed class Optics
    {
        private readonly Bloom bloom;
        private readonly ColorAdjustments grade;
        private readonly Vignette vignette;
        private readonly FilmGrain grain;
        private readonly UniversalAdditionalCameraData urp;
        private readonly float bloomStrength;
        private readonly float grainStrength;
        private readonly float exposure;
        private readonly int iterations;
        private float bloomScale = 1;
        private bool high;

        public int BloomLevel { get; private set; } = 2;

        public Optics(Transform parent, Camera camera)
        {
            urp = camera.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.dithering = true;
            urp.renderShadows = false;
            urp.requiresDepthTexture = false;
            urp.requiresColorTexture = false;
            camera.allowHDR = true;
            var volume = parent.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = Resources.Load<VolumeProfile>("Atlas/Observatory");
            var profile = volume.profile;
            if (!profile.TryGet(out bloom) || !profile.TryGet(out grade)
                || !profile.TryGet(out vignette) || !profile.TryGet(out grain))
            {
                throw new System.InvalidOperationException("Missing Observatory volume settings.");
            }
            bloomStrength = bloom.intensity.value;
            iterations = bloom.maxIterations.value;
            exposure = grade.postExposure.value;
            grainStrength = grain.intensity.value;
        }

        public void SetQuality(Fidelity quality)
        {
            high = quality != Fidelity.Performance;
            urp.antialiasing = high ? AntialiasingMode.SubpixelMorphologicalAntiAliasing :
                AntialiasingMode.FastApproximateAntialiasing;
            urp.antialiasingQuality = AntialiasingQuality.High;
            bloom.highQualityFiltering.value = high;
            bloom.maxIterations.value = high ? iterations : Mathf.Min(iterations, 5);
            grain.intensity.value = high ? grainStrength : 0;
        }

        public void SetBloom(int level)
        {
            BloomLevel = Mathf.Clamp(level, 0, 3);
            bloomScale = BloomLevel switch
            {
                0 => 0,
                1 => .48f,
                3 => 1.67f,
                _ => 1
            };
        }

        public void Update(float detail, float sunSize)
        {
            // A large Sun requires shorter exposure. UI is rendered after this pass.
            float closeSun = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.105f, .38f, sunSize));
            grade.postExposure.value = exposure + .24f * (1 - detail) - .42f * closeSun;
            bloom.intensity.value = bloomStrength * bloomScale * (1 - .47f * detail - .18f * closeSun);
            vignette.center.value = Vector2.Lerp(new Vector2(.5f,.5f), new Vector2(.36f,.43f), detail);
        }

#if ATLAS_REVIEW
        public void SetPostProcessing(bool enabled)
        {
            urp.renderPostProcessing = enabled;
        }
#endif
    }
}
