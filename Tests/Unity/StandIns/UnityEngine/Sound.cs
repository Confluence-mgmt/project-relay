using System;
using System.Collections.Generic;
using UnityStandIns;

namespace UnityStandIns
{
    /// <summary>A sound that was started.</summary>
    public readonly struct PlayedSound
    {
        internal PlayedSound(string clip, double at, UnityEngine.AudioSource source, float pitch, float side, float hertz)
        {
            Clip = clip;
            At = at;
            Source = source;
            Pitch = pitch;
            Side = side;
            Hertz = hertz;
        }

        /// <summary>The file, without the folder.</summary>
        public string Clip { get; }

        /// <summary>In seconds of the window.</summary>
        public double At { get; }

        public UnityEngine.AudioSource Source { get; }
        public float Pitch { get; }
        public float Side { get; }

        /// <summary>Of its low-pass. Very high without one.</summary>
        public float Hertz { get; }
    }
}

namespace UnityEngine
{
    /// <summary>A .wav of the project's Resources folder, read for its length alone.</summary>
    public sealed class AudioClip : Object
    {
        private float seconds;
        private string file;
        internal AudioClip() { }

        /// <summary>Only Unity knows these.</summary>
        public int channels => throw new NotSupportedException();
        public int frequency => throw new NotSupportedException();

        internal string File => file ??= name.Substring(name.LastIndexOf('/') + 1);

        public float length
        {
            get
            {
                if (seconds > 0f) return seconds;
                byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Resources.Folder(), name + ".wav"));
                return seconds = (float)BitConverter.ToInt32(bytes, 40) / BitConverter.ToInt32(bytes, 28);
            }
        }
    }

    public sealed class AudioListener : Behaviour { }

    public sealed class AudioLowPassFilter : Behaviour
    {
        public bool enabled { get; set; } = true;
        public float cutoffFrequency { get; set; } = 5007.7f;
    }

    /// <summary>It makes no sound. What was started is in <see cref="Played"/>, until a test empties it.</summary>
    public sealed class AudioSource : Behaviour
    {
        /// <summary>For tests. With room, so that writing it down costs no memory in the middle of a measurement.</summary>
        public static readonly List<PlayedSound> Played = new List<PlayedSound>(1 << 16);

        private double ends;
        private float loudness = 1f;
        public AudioClip clip { get; set; }
        public bool playOnAwake { get; set; } = true;
        public float spatialBlend { get; set; }
        public float pitch { get; set; } = 1f;
        public float panStereo { get; set; }

        /// <summary>As in Unity, it takes no more than 1.</summary>
        public float volume { get => loudness; set => loudness = Math.Max(0f, Math.Min(1f, value)); }
        public bool isPlaying => Engine.Seconds < ends;

        public void Play()
        {
            if (clip == null) throw new InvalidOperationException("Nothing to play.");
            ends = Engine.Seconds + clip.length / pitch;
            AudioLowPassFilter filter = GetComponent<AudioLowPassFilter>();
            Played.Add(new PlayedSound(clip.File, Engine.Seconds, this, pitch, panStereo, filter != null && filter.enabled ? filter.cutoffFrequency : 22_000f));
        }

        public void Stop() => ends = 0;
    }
}
