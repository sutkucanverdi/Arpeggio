using UnityEditor;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>Blows must sound at once: effects are unpacked when the game starts. Region themes stay packed and load in the background.</summary>
    public class SfxImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            bool theme = assetPath.StartsWith("Assets/Resources/Music/Region_") || assetPath.StartsWith("Assets/Resources/Music/Voice_") || assetPath.StartsWith("Assets/Resources/Music/Concert_"); if (!theme && !assetPath.StartsWith("Assets/Resources/Sfx/")) return;
            var a = (AudioImporter)assetImporter;
            if (theme) { a.loadInBackground = true; var t = a.defaultSampleSettings; t.loadType = AudioClipLoadType.CompressedInMemory; t.compressionFormat = AudioCompressionFormat.Vorbis; t.quality = 0.85f; t.preloadAudioData = true; a.defaultSampleSettings = t; return; }
            a.loadInBackground = false; var s = a.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.9f; s.preloadAudioData = true; a.defaultSampleSettings = s;
        }
    }
}
