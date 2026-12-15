using System;
using System.Collections.Generic;
using System.IO;
using BalanceBound.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalanceBound.Editor
{
    public static class MedievalThemeTools
    {
        private const string Root = "Assets/_BalanceBound/Art/Medieval/Resources/Medieval/";

        [MenuItem("BalanceBound/Art/Prepare medieval theme")]
        public static void Prepare()
        {
            Slice("Atlas", 887, new[] {
                Rect("Logo", 120, 14, 688, 354), Rect("StoneBall", 893, 87, 271, 264),
                Rect("BlueHeart", 1215, 178, 165, 157), Rect("GreenHeart", 1388, 178, 176, 157),
                Rect("Cursor", 1586, 181, 99, 134), Rect("Timber", 21, 375, 1733, 96),
                Rect("Button", 25, 486, 844, 144, new Vector4(40, 36, 40, 36)),
                Rect("ButtonSelected", 902, 486, 855, 144, new Vector4(40, 36, 40, 36)),
                Rect("Frame", 36, 637, 1227, 222, new Vector4(60, 50, 60, 50)),
                Rect("TimerFrame", 1301, 669, 441, 171, new Vector4(50, 40, 50, 40)) });
            Slice("NightArena", 941, new[] { Rect("NightArena", 0, 0, 1672, 941), Rect("MoonStone", 290, 845, 1110, 77) });
            Slice("SunsetMenu", 941, new[] { Rect("SunsetMenu", 0, 0, 1672, 941) });
            Slice("Guide", 941, new[] { Rect("GuideMove", 8, 574, 324, 255), Rect("GuideJump", 341, 574, 324, 255),
                Rect("GuideLand", 675, 574, 324, 255), Rect("GuideBalance", 1009, 574, 324, 255), Rect("GuideFall", 1342, 574, 322, 255) });
            var probe = new System.Text.StringBuilder();
            foreach (string sheet in new[] { "Atlas", "Guide", "NightArena", "SunsetMenu" })
            {
                probe.AppendLine(sheet + " import:");
                foreach (var item in AssetDatabase.LoadAllAssetsAtPath(Root + sheet + ".png")) probe.AppendLine(item.GetType().Name + ":" + item.name);
                probe.AppendLine(sheet + " Resources:");
                foreach (var item in Resources.LoadAll<Sprite>("Medieval/" + sheet)) probe.AppendLine(item.name);
            }
            File.WriteAllText("Documentation/QA/ThemeImport.txt", probe.ToString());
            var font = AssetImporter.GetAtPath("Assets/_BalanceBound/Art/Fonts/Resources/Fonts/BalancePixel.ttf") as TrueTypeFontImporter;
            if (font != null) { font.includeFontData = true; font.fontSize = 24; font.SaveAndReimport(); }
            SaveScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Prepared inspected medieval sprites, backgrounds and scene presentation.");
        }

        private static SpriteRect Rect(string name, int x, int y, int width, int height, Vector4 border = default)
        {
            return new SpriteRect { name = name, rect = new Rect(x, y, width, height), pivot = Vector2.one * 0.5f,
                alignment = SpriteAlignment.Center, border = border,
                spriteID = new GUID(Hash128.Compute("BalanceBound.Medieval." + name).ToString()) };
        }

        private static void Slice(string name, int imageHeight, SpriteRect[] rects)
        {
            var importer = AssetImporter.GetAtPath(Root + name + ".png") as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing theme image " + name);
            importer.textureType = TextureImporterType.Sprite;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            // Import the Sprite texture type before initializing its data provider,
            // including when this is a previously unimported reference PNG.
            importer.SaveAndReimport();
            var factories = new SpriteDataProviderFactories(); factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var pairs = new List<SpriteNameFileIdPair>();
            foreach (var rect in rects)
            {
                rect.rect = new Rect(rect.rect.x, imageHeight - rect.rect.yMax, rect.rect.width, rect.rect.height);
                pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply(); importer.SaveAndReimport();
        }

        private static void SaveScenes()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before styling saved scenes.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var art = new MedievalArt();
            try
            {
                foreach (string name in new[] { SceneCatalog.MainMenu, SceneCatalog.PlayerSetup, SceneCatalog.Gameplay })
                {
                    var scene = EditorSceneManager.OpenScene(SceneCatalog.SceneDirectory + name + ".unity", OpenSceneMode.Single);
                    Camera camera = null;
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        if (root.GetComponent<MedievalBackdrop>() != null) { UnityEngine.Object.DestroyImmediate(root); continue; }
                        if (root.TryGetComponent<Camera>(out var found)) { camera = found; continue; }
                        if (root.name == "Foundation" || root.GetComponent<ScenePreview>() != null) continue;
                        root.SetActive(false);
                    }
                    if (camera == null) throw new InvalidOperationException("Scene needs its saved camera.");
                    camera.transform.position = new Vector3(0, name == SceneCatalog.Gameplay ? 0.8f : 0, -10);
                    var background = new GameObject("Medieval backdrop", typeof(SpriteRenderer), typeof(MedievalBackdrop));
                    background.GetComponent<MedievalBackdrop>().Configure(camera, art[name == SceneCatalog.Gameplay ? "NightArena" : "SunsetMenu"]);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }
    }
}
