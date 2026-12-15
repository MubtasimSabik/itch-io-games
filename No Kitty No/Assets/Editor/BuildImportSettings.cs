using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Applies the project's import and player settings for the Windows and WebGL builds.
/// Run it again after adding new art or audio so new assets follow the same rules.
///
/// Textures: every texture is block-compressed (uncompressed, every 1536x1536 canvas costs 9 MB).
/// Windows keeps each texture's current max size, so it looks the same. WebGL gets a smaller max size
/// for character, prop and UI art, keeping the download and browser memory small enough for phones.
///
/// Music: streamed from disk on Windows instead of decompressed into memory (a 3-minute track is
/// about 36 MB of PCM), and encoded at a lower Vorbis quality. Short sound effects are left alone.
/// </summary>
public static class BuildImportSettings
{
    const string WebGL = "WebGL";

    // WebGL max texture size by folder. Full-screen backgrounds keep their size so they stay sharp on screen.
    const int WebBackgroundMax = 2048;
    const int WebSpriteMax = 1024;

    const float MusicQuality = 0.7f;
    // The only audio in the project is the music track, which sits at the top of Assets/Assets.
    const string MusicFolder = "Assets/Assets/";

    [MenuItem("Tools/No Kitty No/Apply Build Import Settings")]
    public static void Apply()
    {
        var changedTextures = new List<string>();
        var changedAudio = new List<string>();

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/TextMesh Pro/")) continue;
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                if (ApplyTexture(importer, path))
                {
                    importer.SaveAndReimport();
                    changedTextures.Add(path);
                }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
                if (ApplyMusic(importer))
                {
                    importer.SaveAndReimport();
                    changedAudio.Add(path);
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        var playerChanged = ApplyPlayerSettings();

        Debug.Log($"[BuildImportSettings] Textures changed: {changedTextures.Count}, music changed: {changedAudio.Count}, " +
                  $"player settings changed: {playerChanged}\n" +
                  string.Join("\n", changedTextures) + "\n" + string.Join("\n", changedAudio));
    }

    static bool ApplyTexture(TextureImporter importer, string path)
    {
        var changed = false;

        if (importer.textureCompression == TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Compressed;
            changed = true;
        }

        var isBackground = path.Contains("/Backgrounds/");
        var webMax = Mathf.Min(importer.maxTextureSize, isBackground ? WebBackgroundMax : WebSpriteMax);

        var web = importer.GetPlatformTextureSettings(WebGL);
        if (!web.overridden || web.maxTextureSize != webMax ||
            web.format != TextureImporterFormat.Automatic ||
            web.textureCompression != TextureImporterCompression.Compressed || web.crunchedCompression)
        {
            web.overridden = true;
            web.maxTextureSize = webMax;
            web.format = TextureImporterFormat.Automatic;
            web.textureCompression = TextureImporterCompression.Compressed;
            web.crunchedCompression = false;
            importer.SetPlatformTextureSettings(web);
            changed = true;
        }

        return changed;
    }

    static bool ApplyMusic(AudioImporter importer)
    {
        var changed = false;

        var s = importer.defaultSampleSettings;
        if (s.loadType != AudioClipLoadType.Streaming || s.compressionFormat != AudioCompressionFormat.Vorbis ||
            !Mathf.Approximately(s.quality, MusicQuality))
        {
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = MusicQuality;
            importer.defaultSampleSettings = s;
            changed = true;
        }

        if (!importer.loadInBackground)
        {
            importer.loadInBackground = true;
            changed = true;
        }

        // Browsers can't stream from disk; keep music compressed in memory and decode while playing.
        // The WebGL override keeps Unity's own WebGL defaults for the rest: it requires a fixed sample rate
        // (44.1 kHz) and rejects "preserve sample rate".
        var web = importer.GetOverrideSampleSettings(WebGL);
        if (!importer.ContainsSampleSettingsOverride(WebGL) || web.loadType != AudioClipLoadType.CompressedInMemory ||
            !Mathf.Approximately(web.quality, MusicQuality))
        {
            web.loadType = AudioClipLoadType.CompressedInMemory;
            web.compressionFormat = AudioCompressionFormat.AAC;
            web.quality = MusicQuality;
            if (importer.SetOverrideSampleSettings(WebGL, web)) changed = true;
            else Debug.LogWarning($"[BuildImportSettings] WebGL audio override rejected for {importer.assetPath}");
        }

        return changed;
    }

    static bool ApplyPlayerSettings()
    {
        // itch.io serves the Brotli build files without a Content-Encoding header,
        // so the loader has to decompress them itself.
        if (PlayerSettings.WebGL.decompressionFallback) return false;
        PlayerSettings.WebGL.decompressionFallback = true;
        AssetDatabase.SaveAssets();
        return true;
    }
}
