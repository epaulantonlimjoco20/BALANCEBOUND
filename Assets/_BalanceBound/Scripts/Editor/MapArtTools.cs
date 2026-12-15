using BalanceBound.Core;
using UnityEditor;
using UnityEngine;

namespace BalanceBound.Editor
{
    public static class MapArtTools
    {
        [MenuItem("BalanceBound/Maps/Prepare map backgrounds")]
        public static void Prepare()
        {
            for (int i = 1; i < MapCatalog.Count; i++)
            {
                string path = "Assets/_BalanceBound/Art/Maps/Resources/Maps/" + MapCatalog.All[i].Key + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new System.InvalidOperationException("Missing map PNG: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            for (int i = 0; i < MapCatalog.Count; i++)
                if (MapCatalog.Background(i) == null) throw new System.InvalidOperationException("Unimported map " + i);
        }
    }
}
