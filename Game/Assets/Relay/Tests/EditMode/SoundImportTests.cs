using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Relay.Game.Tests
{
    /// <summary>What only Unity itself can say about the sounds: that it took the files and their settings as they are meant. Not in the cloud.</summary>
    public class SoundImportTests
    {
        [Test]
        public void Every_sound_is_ready_in_memory_and_untouched()
        {
            foreach (SoundDef sound in SoundTable.Sounds)
                for (int take = 1; take <= sound.Takes; take++)
                {
                    string name = $"{SoundPlayer.Folder}{sound.Name}_{take}";
                    var clip = Resources.Load<AudioClip>(name);
                    Assert.IsNotNull(clip, name);
                    Assert.AreEqual((1, 48_000), (clip.channels, clip.frequency), name);
                    var importer = (AudioImporter)AssetImporter.GetAtPath($"Assets/Relay/Resources/{name}.wav");
                    AudioImporterSampleSettings read = importer.defaultSampleSettings;
                    Assert.AreEqual((AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.PCM, true), (read.loadType, read.compressionFormat, read.preloadAudioData), name);
                    Assert.IsFalse(importer.forceToMono || importer.loadInBackground, name);
                }
        }
    }
}
