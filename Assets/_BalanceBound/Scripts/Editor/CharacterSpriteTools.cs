using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace BalanceBound.Editor
{
    public static class CharacterSpriteTools
    {
        public const string SheetPath = "Assets/_BalanceBound/Art/Characters/Resources/CHARACTERS.png";
        public const string SlicesPath = "Assets/_BalanceBound/Art/Characters/SpriteSlices.json";

        [Serializable]
        public sealed class SliceDocument
        {
            public int width, height;
            public Slice[] frames;
        }

        [Serializable]
        public sealed class Slice
        {
            public string name, state, spriteId;
            public int player, x, y, width, height;
            public float pivotX, pivotY;
        }

        public static SliceDocument ReadSlices()
        {
            return JsonUtility.FromJson<SliceDocument>(File.ReadAllText(SlicesPath));
        }

        [MenuItem("BalanceBound/Art/Reapply inspected character crops")]
        public static void ReapplyCrops()
        {
            var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing character sheet importer.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Slice[] slices = ReadSlices().frames;
            var rects = new SpriteRect[slices.Length];
            var names = new List<SpriteNameFileIdPair>(slices.Length);
            for (int i = 0; i < slices.Length; i++)
            {
                Slice s = slices[i];
                rects[i] = new SpriteRect
                {
                    name = s.name,
                    rect = new Rect(s.x, s.y, s.width, s.height),
                    pivot = new Vector2(s.pivotX, s.pivotY),
                    alignment = SpriteAlignment.Custom,
                    spriteID = new GUID(s.spriteId)
                };
                names.Add(new SpriteNameFileIdPair(s.name, rects[i].spriteID));
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(names);
            provider.Apply();
            importer.SaveAndReimport();
            Debug.Log("Applied 30 inspected, non-grid sprite crops. Source pixels are unchanged.");
        }
    }
}
