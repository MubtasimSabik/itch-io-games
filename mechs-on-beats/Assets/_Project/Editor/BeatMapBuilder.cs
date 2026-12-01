using System.IO;
using NeonRhythmBrawl.Core;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Audio pipeline step: finds every song's beats (BeatTracker) and stores them in a BeatMap asset per track
    /// (Data/Audio/BeatMaps/), which BeatClock follows at runtime on every platform.
    /// Re-running keeps each map's hand-tuned offset, bpm hint and downbeat shift.
    /// "Export Click Previews" writes each song with a click on every detected beat (higher click on the
    /// downbeat) to _SourcePacks/BeatCheck/, to check the result by ear.
    /// </summary>
    public static class BeatMapBuilder
    {
        private const string MusicFolder = "Assets/_Project/Audio/Music";
        private const string MapFolder = "Assets/_Project/Data/Audio/BeatMaps";

        // Seed hints for new maps (tempos measured 2026-12-02); stops half/double-speed picks.
        private static readonly (string clip, float bpm)[] KnownTempos =
        {
            ("neon_pump_130bpm_loop", 130f),
            ("background_1", 140f),
            ("background_2", 156f),
        };

        [MenuItem("NRB/Audio/Analyze Music Beats")]
        public static void AnalyzeAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder }))
                Analyze(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)));
            AssetDatabase.SaveAssets();
        }

        public static BeatMap MapFor(AudioClip clip, bool create)
        {
            string path = $"{MapFolder}/{clip.name}_BeatMap.asset";
            var map = AssetDatabase.LoadAssetAtPath<BeatMap>(path);
            if (map != null || !create) return map;

            BuilderUtils.EnsureFolder(MapFolder);
            map = ScriptableObject.CreateInstance<BeatMap>();
            var so = new SerializedObject(map);
            foreach (var (name, bpm) in KnownTempos)
                if (name == clip.name) so.FindProperty("bpmHint").floatValue = bpm;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(map, path);
            return map;
        }

        public static BeatMap Analyze(AudioClip clip)
        {
            var map = MapFor(clip, true);
            float[] mono = LoadMono(clip, out int rate);
            if (mono == null) return map;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = BeatTracker.Analyze(mono, rate, map.BpmHint, map.BeatsPerBar, map.Steadiness);
            map.SetAnalysis(clip, result.Beats, result.Downbeat, (float)result.Bpm, (float)result.IntervalSpreadMs);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);

            Debug.Log($"[NRB] {clip.name}: {result.Beats.Length} beats, {result.Bpm:0.0} bpm (hint {map.BpmHint:0}, steadiness {map.Steadiness:0}), " +
                      $"first beat {result.Beats[0] * 1000:0} ms, downbeat = beat {result.Downbeat}, " +
                      $"tempo spread ±{result.IntervalSpreadMs:0.0} ms, {sw.ElapsedMilliseconds} ms.", map);
            return map;
        }

        [MenuItem("NRB/Audio/Export Click Previews")]
        public static void ExportClickPreviews()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "_SourcePacks", "BeatCheck"));
            Directory.CreateDirectory(folder);
            foreach (var guid in AssetDatabase.FindAssets("t:BeatMap", new[] { MapFolder }))
            {
                var map = AssetDatabase.LoadAssetAtPath<BeatMap>(AssetDatabase.GUIDToAssetPath(guid));
                if (map == null || !map.IsValid || map.Clip == null) continue;
                float[] mono = LoadMono(map.Clip, out int rate);
                if (mono == null) continue;

                // Song at 60% under the clicks so both stay audible.
                for (int i = 0; i < mono.Length; i++) mono[i] *= 0.6f;
                var beats = map.Beats;
                for (int b = 0; b < beats.Length; b++)
                {
                    bool downbeat = ((b - map.Downbeat) % map.BeatsPerBar + map.BeatsPerBar) % map.BeatsPerBar == 0;
                    AddClick(mono, rate, beats[b] + map.OffsetMs * 0.001, downbeat ? 2000f : 1200f);
                }
                string file = Path.Combine(folder, map.Clip.name + "_clicks.wav");
                WriteWav(file, mono, rate);
                Debug.Log("[NRB] Wrote " + file);
            }
            EditorUtility.RevealInFinder(folder);
        }

        // ---------- Audio I/O ----------

        /// <summary>
        /// Decoded samples, mixed to mono. GetData needs a decompressed clip, so streaming/compressed imports are
        /// switched to Decompress On Load for the read and restored afterwards.
        /// </summary>
        private static float[] LoadMono(AudioClip clip, out int rate)
        {
            rate = 0;
            string path = AssetDatabase.GetAssetPath(clip);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var original = importer.defaultSampleSettings;
            bool switched = original.loadType != AudioClipLoadType.DecompressOnLoad;
            try
            {
                if (switched)
                {
                    var temp = original;
                    temp.loadType = AudioClipLoadType.DecompressOnLoad;
                    importer.defaultSampleSettings = temp;
                    importer.SaveAndReimport();
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
                clip.LoadAudioData();
                int channels = clip.channels;
                rate = clip.frequency;
                var data = new float[clip.samples * channels];
                if (!clip.GetData(data, 0))
                {
                    Debug.LogError($"[NRB] Couldn't read samples of {clip.name}.", clip);
                    return null;
                }
                var mono = new float[clip.samples];
                for (int i = 0; i < mono.Length; i++)
                {
                    float s = 0;
                    for (int c = 0; c < channels; c++) s += data[i * channels + c];
                    mono[i] = s / channels;
                }
                return mono;
            }
            finally
            {
                if (switched)
                {
                    importer.defaultSampleSettings = original;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void AddClick(float[] buffer, int rate, double time, float hz)
        {
            int start = (int)(time * rate);
            int length = (int)(0.03 * rate);
            for (int i = 0; i < length; i++)
            {
                int idx = start + i;
                if (idx < 0 || idx >= buffer.Length) continue;
                float t = (float)i / rate;
                buffer[idx] += 0.5f * Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * 120f);
            }
        }

        private static void WriteWav(string file, float[] mono, int rate)
        {
            using var stream = new FileStream(file, FileMode.Create);
            using var w = new BinaryWriter(stream);
            int bytes = mono.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(bytes);
            foreach (float s in mono) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
        }
    }
}
