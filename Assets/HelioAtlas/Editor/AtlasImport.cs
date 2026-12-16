// SPDX-License-Identifier: GPL-3.0-only

using System.IO;
using UnityEditor;
using UnityEngine;

namespace HelioAtlas.Editor
{
    public sealed class AtlasImport : AssetPostprocessor
    {
        private const string Root = "Assets/HelioAtlas/Resources/Atlas/";

        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(Root + "UI/"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.alphaIsTransparency = true;
                ui.textureCompression = TextureImporterCompression.Uncompressed;
                ui.npotScale = TextureImporterNPOTScale.None;
                ui.filterMode = FilterMode.Trilinear;
                ui.wrapMode = TextureWrapMode.Clamp;
            }
            if (!assetPath.StartsWith(Root + "Maps/"))
            {
                return;
            }

            string key = Path.GetFileNameWithoutExtension(assetPath);
            var texture = (TextureImporter)assetImporter;
            bool terrain = key.StartsWith("height");
            bool scalar = key == "clouds" || key == "ocean" || key == "nightKorea" || terrain;
            texture.textureType = key == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            texture.alphaSource = key == "ring" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            texture.alphaIsTransparency = false;
            texture.isReadable = false;
            texture.sRGBTexture = !scalar && key != "normal";
            texture.wrapModeU = key == "ring" || key == "nightKorea" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            texture.wrapModeV = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = key == "ring" ? 1 : key == "nightKorea" ? 8 : 4;
            texture.mipmapEnabled = true;
            texture.streamingMipmaps = key != "ring" && key != "stars";
            texture.maxTextureSize = 8192;
            texture.textureCompression = TextureImporterCompression.Compressed;
            texture.npotScale = key == "b5" ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;
            var standalone = texture.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 8192;
            standalone.format = terrain ? TextureImporterFormat.R16 :
                key == "nightKorea" ? TextureImporterFormat.R8 :
                key == "normal" ? TextureImporterFormat.BC5 :
                key == "ring" ? TextureImporterFormat.RGBA32 :
                scalar ? TextureImporterFormat.BC4 : TextureImporterFormat.DXT1;
            texture.SetPlatformTextureSettings(standalone);
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root + "Shapes/"))
            {
                return;
            }
            var model = (ModelImporter)assetImporter;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.globalScale = 1;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.importTangents = ModelImporterTangents.None;
        }
    }
}
