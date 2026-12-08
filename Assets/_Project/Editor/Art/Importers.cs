using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.U2D.Sprites;
using UnityEditor;
using UnityEngine;

public class PixelArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Art")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 16;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        bool footPivot = assetPath.Contains("/Hero/") || assetPath.Contains("/Enemies/") || assetPath.Contains("/Bosses/");
        if (footPivot && importer.spriteImportMode != SpriteImportMode.Multiple)
        {
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        }
        importer.SetTextureSettings(settings);

        if (assetPath.Contains("/UI/Panels/"))
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            int b = n.StartsWith("Button_") || n.StartsWith("Tab_") || n == "Shop_Frame" || n == "Detail_Panel" || n == "Header_Wood" ? 24
                : n.StartsWith("Card_") || n.StartsWith("Slot_") ? 14
                : n == "Stamina_Frame" ? 12 : 0;
            importer.spriteBorder = new Vector4(b, b, b, b);
        }
    }
}

public static class SpriteSlicer
{
    static readonly Regex StripRegex = new Regex(@"s[t]?rip_(\d+)");

    [MenuItem("Tools/Game/Slice Strips In Selection")]
    static void SliceStrips()
    {
        int done = 0;
        foreach (var path in SelectedTexturePaths())
        {
            if (SliceStrip(path)) done++;
        }
        Debug.Log("Đã cắt " + done + " strip");
    }

    [MenuItem("Tools/Game/Slice Grid 16x16 In Selection")]
    static void SliceGrid16()
    {
        foreach (var path in SelectedTexturePaths())
            Slice(path, 16, 16, new Vector2(0.5f, 0.5f));
    }

    public static int StripCount(string path)
    {
        var match = StripRegex.Match(Path.GetFileNameWithoutExtension(path));
        return match.Success ? int.Parse(match.Groups[1].Value) : 0;
    }

    public static bool SliceStrip(string path, Vector2? pivotOverride = null)
    {
        int count = StripCount(path);
        if (count <= 0) return false;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) return false;
        var pivot = pivotOverride ?? DefaultPivot(path);
        Slice(path, tex.width / count, tex.height, pivot);
        return true;
    }

    public static void SliceAllStripsIn(string folder)
    {
        int done = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            if (SliceStrip(AssetDatabase.GUIDToAssetPath(guid))) done++;
        }
        Debug.Log("[SpriteSlicer] " + folder + ": cắt " + done + " strip");
    }

    static List<string> SelectedTexturePaths()
    {
        var result = new List<string>();
        foreach (var obj in Selection.objects)
        {
            var path = AssetDatabase.GetAssetPath(obj);
            if (AssetDatabase.IsValidFolder(path))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { path }))
                    result.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            else if (obj is Texture2D)
            {
                result.Add(path);
            }
        }
        return result;
    }

    public static void Slice(string path, int cellW, int cellH, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (importer == null || tex == null || cellW <= 0 || cellH <= 0) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        string baseName = Path.GetFileNameWithoutExtension(path);
        int columns = tex.width / cellW;
        int rows = tex.height / cellH;

        var oldIds = new Dictionary<string, GUID>();
        foreach (var old in provider.GetSpriteRects()) oldIds[old.name] = old.spriteID;

        var rects = new List<SpriteRect>();
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                var rect = new SpriteRect();
                rect.name = baseName + "_" + (r * columns + c);
                rect.rect = new Rect(c * cellW, tex.height - (r + 1) * cellH, cellW, cellH);
                rect.alignment = SpriteAlignment.Custom;
                rect.pivot = pivot;
                rect.spriteID = oldIds.TryGetValue(rect.name, out var id) ? id : GUID.Generate();
                rects.Add(rect);
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
        {
            var pairs = new List<SpriteNameFileIdPair>();
            foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            nameIds.SetNameFileIdPairs(pairs);
        }
        provider.Apply();
        importer.SaveAndReimport();

        if (!PivotIs(path, pivot))
            Debug.LogWarning("[SpriteSlicer] Pivot chưa đúng sau khi cắt: " + path);
    }

    public static bool PivotIs(string path, Vector2 expected)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (o is Sprite s)
            {
                var p = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                return (p - expected).sqrMagnitude < 0.0001f;
            }
        }
        return false;
    }

    public static Vector2 DefaultPivot(string path)
    {
        bool foot = path.Contains("/Hero/") || path.Contains("/Enemies/");
        return foot ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
    }
}
