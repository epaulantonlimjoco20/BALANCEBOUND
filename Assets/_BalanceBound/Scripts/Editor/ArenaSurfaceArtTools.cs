using System;
using System.Collections.Generic;
using System.IO;
using BalanceBound.Core;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace BalanceBound.Editor
{
    public static class ArenaSurfaceArtTools
    {
        [Serializable] public sealed class Crop { public int x, y, width, height; }
        [Serializable] public sealed class Entry { public string map; public int textureHeight; public Crop beam, support; public float walkingRow; }
        [Serializable] public sealed class Manifest { public Entry[] atlases; }

        [MenuItem("BalanceBound/Maps/Prepare arena surfaces")]
        public static void Prepare()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText("Documentation/ArenaSurfaceSlices.json"));
            if (manifest.atlases.Length != MapCatalog.Count) throw new InvalidOperationException("Every arena requires a beam and support atlas.");
            foreach (var entry in manifest.atlases)
            {
                string path = "Assets/_BalanceBound/Art/ArenaSurfaces/Resources/ArenaSurfaces/" + entry.map + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing surface PNG: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = 100;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                var factories = new SpriteDataProviderFactories(); factories.Init();
                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var beam = Slice(entry, entry.beam, "Beam", new Vector2(0.5f, 1 - (entry.walkingRow - entry.beam.y) / entry.beam.height));
                var support = Slice(entry, entry.support, "Support", Vector2.one * 0.5f);
                provider.SetSpriteRects(new[] { beam, support });
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new List<SpriteNameFileIdPair> {
                    new SpriteNameFileIdPair(beam.name, beam.spriteID), new SpriteNameFileIdPair(support.name, support.spriteID) });
                provider.Apply(); importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        private static SpriteRect Slice(Entry entry, Crop crop, string name, Vector2 pivot)
        {
            return new SpriteRect { name = name, rect = new Rect(crop.x, entry.textureHeight - crop.y - crop.height, crop.width, crop.height),
                alignment = SpriteAlignment.Custom, pivot = pivot,
                spriteID = new GUID(Hash128.Compute("BalanceBound.Surface." + entry.map + "." + name).ToString()) };
        }
    }
}
