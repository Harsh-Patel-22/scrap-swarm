using UnityEditor;
using UnityEngine;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Applies the project's sprite import settings to every texture under Art/Kenney, so they live in
    /// code (reviewable, repeatable) instead of being clicked in the Inspector one file at a time.
    /// Runs on every import of those files, so a manual Inspector change there is overwritten on purpose.
    /// </summary>
    public class KenneySpriteImporter : AssetPostprocessor
    {
        private const string KenneyArtFolder = "Assets/_Project/Art/Kenney/";
        private const int PixelsPerUnit = 100;

        // Bump this whenever the rules below change: Unity then reimports the affected textures.
        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(KenneyArtFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Sprite;
            if (importer.spriteImportMode == SpriteImportMode.None)
            {
                // Only set when unset, so a texture sliced later as a sprite sheet (Multiple) keeps its slices.
                importer.spriteImportMode = SpriteImportMode.Single;
            }

            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed; // "Normal Quality"
            importer.alphaIsTransparency = true;

            // An orthographic 2D camera at a fixed zoom never samples smaller mips, so they would only waste memory.
            importer.mipmapEnabled = false;

            // Tiled sprites need a Full Rect mesh; the default Tight mesh can't be tiled by a SpriteRenderer.
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = IsTiled(assetPath) ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
        }

        private static bool IsTiled(string path)
        {
            // The tileable space backgrounds are the only Kenney art the game repeats across the arena.
            return path.Contains("/Backgrounds/");
        }
    }
}
