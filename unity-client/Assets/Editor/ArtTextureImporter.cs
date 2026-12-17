#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MindArena.Editor
{
    /// <summary>
    /// Ensures all dark-fantasy RPG art sprites under Assets/Resources/Art/ import cleanly
    /// without NPOT stretching, mipmap blur, or alpha premultiply halos on Android & Desktop.
    /// </summary>
    public sealed class ArtTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string norm = assetPath.Replace('\\', '/');
            if (!norm.Contains("/Resources/Art/")) return;

            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;

            // Configure 9-slice borders for scalable UI frames & buttons
            if (norm.EndsWith("/ui_panel_frame.png"))
                imp.spriteBorder = new Vector4(68f, 68f, 68f, 68f);
            else if (norm.EndsWith("/ui_button_frame.png") || norm.EndsWith("/ui_button_gold.png"))
                imp.spriteBorder = new Vector4(64f, 34f, 64f, 34f);
        }
    }
}
#endif
