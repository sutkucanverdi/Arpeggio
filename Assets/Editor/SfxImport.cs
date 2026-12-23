using UnityEditor;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>Blows must sound at once: effects are unpacked when the game starts.</summary>
    public class SfxImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Sfx/")) return;
            var a = (AudioImporter)assetImporter; a.loadInBackground = false; var s = a.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.9f; s.preloadAudioData = true; a.defaultSampleSettings = s;
        }
    }
}
