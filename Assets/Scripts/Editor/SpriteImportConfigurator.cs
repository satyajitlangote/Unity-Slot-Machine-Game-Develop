using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Makes every PNG under <c>Assets/Sprites</c> a Sprite (2D and UI) and slices the
    /// button sheets into named state sprites, so a Button can swap
    /// Normal / Highlighted / Pressed / Disabled images directly.
    ///
    /// Slicing is done through <see cref="ISpriteEditorDataProvider"/> because the old
    /// <c>TextureImporter.spritesheet</c> property was removed in Unity 2021.2.
    /// </summary>
    public static class SpriteImportConfigurator
    {
        /// <summary>Folder this tool owns. The postprocessor uses the same prefix.</summary>
        public const string SpriteFolder = "Assets/Sprites/";

        /// <summary>State order used by all arrow / X sheets (top row to bottom row).</summary>
        private static readonly string[] ButtonStates = { "Normal", "Highlighted", "Pressed", "Disabled" };

        /// <summary>Row order of the two column sheet.</summary>
        private static readonly string[] ConfirmStates = { "Normal", "Highlighted", "Pressed" };

        [MenuItem("Slot Game/Sprites/Configure and Slice Now")]
        public static void ConfigureAll()
        {
            string[] files = Directory.GetFiles(SpriteFolder, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string file in files)
            {
                ConfigureTexture(file.Replace('\\', '/'));
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Slot Game: sprite import settings applied and button sheets sliced (" + files.Length + " PNGs).");
        }

        private static void ConfigureTexture(string assetPath)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                return;
            }

            // Baseline: everything in this folder is UI art.
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;

            string fileName = Path.GetFileName(assetPath);

            // Two columns (Yes / No) over three state rows.
            if (fileName == "Yes_No_Btn.png")
            {
                SliceGrid(importer, assetPath, new[] { "Yes", "No" }, ConfirmStates);
                return;
            }

            // One column of four state rows, named by what the button does.
            if (fileName == "slot_machine_buttons-02.png")
            {
                SliceGrid(importer, assetPath, new[] { "Close" }, ButtonStates);
                return;
            }

            if (fileName == "slot_machine_buttons-03.png")
            {
                SliceGrid(importer, assetPath, new[] { "ArrowRight" }, ButtonStates);
                return;
            }

            if (fileName == "slot_machine_buttons-04.png")
            {
                SliceGrid(importer, assetPath, new[] { "ArrowLeft" }, ButtonStates);
                return;
            }

            importer.SaveAndReimport();
        }

        /// <summary>Splits a texture into an even grid of columns x rows and names every cell.</summary>
        private static void SliceGrid(TextureImporter importer, string assetPath, string[] columnNames, string[] rowStates)
        {
            Vector2Int size = ReadPngSize(assetPath);
            int cellWidth = size.x / columnNames.Length;
            int cellHeight = size.y / rowStates.Length;

            if (cellWidth <= 0 || cellHeight <= 0)
            {
                Debug.LogError("Slot Game: cannot slice '" + assetPath + "' (" + size.x + "x" + size.y + ").");
                return;
            }

            var rects = new List<SpriteRect>(columnNames.Length * rowStates.Length);

            for (int row = 0; row < rowStates.Length; row++)
            {
                for (int col = 0; col < columnNames.Length; col++)
                {
                    // Sprite rects have a bottom-left origin, so rows are counted from the bottom.
                    float x = col * cellWidth;
                    float y = size.y - (row + 1) * cellHeight;

                    rects.Add(new SpriteRect
                    {
                        name = columnNames[col] + "_" + rowStates[row],
                        rect = new Rect(x, y, cellWidth, cellHeight),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = GUID.Generate() // required, otherwise every cell shares id 0
                    });
                }
            }

            ApplySpriteRects(importer, rects);
        }

        private static void ApplySpriteRects(TextureImporter importer, List<SpriteRect> rects)
        {
            importer.spriteImportMode = SpriteImportMode.Multiple;

            var factory = new SpriteDataProviderFactories();
            factory.Init();

            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(rects.ToArray());

            var nameFileIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var pairs = new List<SpriteNameFileIdPair>(rects.Count);
            foreach (SpriteRect rect in rects)
            {
                pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
            }

            nameFileIds.SetNameFileIdPairs(pairs);
            provider.Apply();

            importer.SaveAndReimport();
        }

        /// <summary>Reads width/height straight from the PNG header, so no texture has to be readable.</summary>
        private static Vector2Int ReadPngSize(string assetPath)
        {
            byte[] header = File.ReadAllBytes(assetPath);
            if (header.Length < 24)
            {
                return Vector2Int.zero;
            }

            int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
            int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
            return new Vector2Int(width, height);
        }
    }

    /// <summary>
    /// Safety net for art imported later: anything that lands in Assets/Sprites becomes a
    /// Sprite automatically. Slicing still needs the menu above (or the scene builder).
    /// </summary>
    public class SpriteTypePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpriteImportConfigurator.SpriteFolder, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            if (importer.textureType == TextureImporterType.Sprite)
            {
                return; // never fight with the slicing tool
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
        }
    }
}
