using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-click helpers. Use the menu "Slot Game" at the top of the Unity Editor.
    /// </summary>
    public static class SlotSetupTools
    {
        private struct SymbolDefinition
        {
            public string File;
            public string Name;
            public int Payout;
            public int Weight;

            public SymbolDefinition(string file, string name, int payout, int weight)
            {
                File = file;
                Name = name;
                Payout = payout;
                Weight = weight;
            }
        }

        [MenuItem("Slot Game/1. Create Project Folders")]
        public static void CreateFolders()
        {
            string[] folders = { "Scripts", "Prefabs", "Animations", "UI", "Sounds", "Sprites", "Scenes", "ScriptableObjects" };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder("Assets/" + folder))
                {
                    AssetDatabase.CreateFolder("Assets", folder);
                }
            }
            AssetDatabase.Refresh();
            Debug.Log("Slot Game: folders ready.");
        }

        [MenuItem("Slot Game/2. Create Symbol Data Assets")]
        public static void CreateSymbolAssets()
        {
            CreateFolders();

            // sprite file, display name, payout multiplier, weight.
            // Expected return to player (RTP) with these numbers is about 97%.
            SymbolDefinition[] definitions =
            {
                new SymbolDefinition("slot-symbol1", "Seven", 50, 5),
                new SymbolDefinition("slot-symbol3", "Bell",  20, 15),
                new SymbolDefinition("slot-symbol2", "Cherry", 10, 30),
                new SymbolDefinition("slot-symbol4", "Bar",    5, 50),
            };

            foreach (SymbolDefinition def in definitions)
            {
                string spritePath = "Assets/Sprites/" + def.File + ".png";
                string assetPath = "Assets/ScriptableObjects/" + def.Name + ".asset";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite == null)
                {
                    Debug.LogWarning("Sprite not found: " + spritePath + " (set Texture Type = Sprite (2D and UI))");
                    continue;
                }

                SymbolData data = AssetDatabase.LoadAssetAtPath<SymbolData>(assetPath);
                bool isNew = data == null;
                if (isNew)
                {
                    data = ScriptableObject.CreateInstance<SymbolData>();
                }

                data.Configure(def.Name, sprite, def.Payout, def.Weight);

                if (isNew)
                {
                    AssetDatabase.CreateAsset(data, assetPath);
                }
                else
                {
                    EditorUtility.SetDirty(data); // re-running the tool refreshes, never overwrites
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Slot Game: symbol assets created in Assets/ScriptableObjects.");
        }
    }
}
