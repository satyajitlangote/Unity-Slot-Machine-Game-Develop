using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Applies the player settings this project needs for a WebGL build that can be
    /// hosted from any static server (GitHub Pages, a plain folder, python -m http.server).
    /// </summary>
    public static class WebGlBuildSettings
    {
        private const int CanvasWidth = 1920;
        private const int CanvasHeight = 1080;

        [MenuItem("Slot Game/5. Apply WebGL Player Settings")]
        public static void Apply()
        {
            // Disabled compression = plain .wasm/.js/.data files, no server headers required.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;

            // The loader file requests this size; the canvas still scales responsively.
            PlayerSettings.defaultWebScreenWidth = CanvasWidth;
            PlayerSettings.defaultWebScreenHeight = CanvasHeight;

            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.decompressionFallback = false;

            AssetDatabase.SaveAssets();
            Debug.Log("Slot Game: WebGL player settings applied (compression Disabled, canvas " +
                      CanvasWidth + "x" + CanvasHeight + ").");
        }
    }
}
