using UnityEditor;
using UnityEngine;

namespace Deck.EditorTools
{
    // Réglages d'import des sons rangés sous Resources/Audio :
    // musiques en streaming, voix off compressées en mémoire et en mono,
    // bruitages décompressés au chargement (latence nulle).
    public sealed class AudioImportSettings : AssetPostprocessor
    {
        const string Root = "Assets/_Project/Resources/Audio/";

        void OnPreprocessAudio()
        {
            string p = assetPath.Replace("\\", "/");
            if (!p.StartsWith(Root)) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;

            if (p.StartsWith(Root + "Musique/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                s.preloadAudioData = false;
                imp.forceToMono = false;
                imp.loadInBackground = true;
            }
            else if (p.StartsWith(Root + "VoixOff/"))
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
                imp.forceToMono = true;
                imp.loadInBackground = true;
            }
            else if (p.StartsWith(Root + "Sons/"))
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                imp.forceToMono = false;
            }
            else return;

            imp.defaultSampleSettings = s;
        }
    }
}
