using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The voices of the game. It makes all of them once and then only uses them again, so a fight costs no new memory. It knows nothing of heroes:
    /// what sounds, how loud and when, <see cref="SoundBook"/> says.
    /// </summary>
    public sealed class SoundPlayer
    {
        public const string Folder = "Sound/";

        /// <summary>The owner of what nobody takes back, such as a hit.</summary>
        public const int Nobody = 0;

        private const int MostWaiting = 128;

        // Whoever comes this much too late is not heard at all: half a punch is worse than none.
        private const double LatestSeconds = 0.12;
        private const double FadeSeconds = 0.06;
        private const double LongestFrame = 0.05; // a window that hung does not look half its silence ahead
        private const float OpenHertz = 17_000f;

        private struct Voice
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public Sound Sound;
            public int Owner;
            public float Gain;
            public double Began, Ends, Fades; // Fades: when it began to go. Never, when it is not told to
            public bool IsUsed;
        }

        private struct Order
        {
            public Sound Sound;
            public int Owner, Take;
            public double At, Moment; // Moment: when it should be heard, At: when its file starts
            public float Gain, Side, Hertz, Pitch;
        }

        private readonly GameObject holder;
        private readonly AudioClip[][] clips; // null in it: the file is missing
        private readonly Voice[] voices = new Voice[SoundTable.AtOnce];
        private readonly Order[] waiting = new Order[MostWaiting];
        private readonly int[] lastTake;
        private readonly System.Random chance = new System.Random(89);
        private int waitingCount;
        private double now, ducked = double.NegativeInfinity;

        /// <summary>Loads everything, so that no file is read in the middle of a fight.</summary>
        public SoundPlayer(Transform parent)
        {
            holder = new GameObject("Sounds");
            holder.transform.SetParent(parent, false);
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = new GameObject("Voice " + (i + 1));
                voice.transform.SetParent(holder.transform, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f; // how far away it is, we work out ourselves: the camera hangs 50 m over the ground
                AudioLowPassFilter filter = voice.AddComponent<AudioLowPassFilter>();
                filter.enabled = false;
                voices[i] = new Voice { Source = source, Filter = filter };
            }
            clips = new AudioClip[SoundTable.Sounds.Length][];
            lastTake = new int[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                SoundDef sound = SoundTable.Sounds[i];
                lastTake[i] = -1;
                clips[i] = new AudioClip[sound.Takes];
                for (int take = 0; take < sound.Takes; take++)
                {
                    clips[i][take] = Resources.Load<AudioClip>($"{Folder}{sound.Name}_{take + 1}");
                    if (clips[i][take] == null) Debug.LogError($"{Folder}{sound.Name}_{take + 1} is not in this build, so it is not heard.");
                }
            }
        }

        /// <summary>How loud the player wants each kind, from 0 to 1: the sliders of the settings. All of it until somebody says so.</summary>
        public Func<SoundGroup, float> Loudness { get; set; } = _ => 1f;

        /// <summary>How many sound now. For tests.</summary>
        public int Count
        {
            get
            {
                int count = 0;
                foreach (Voice voice in voices) count += voice.IsUsed ? 1 : 0;
                return count;
            }
        }

        /// <summary>What time it is. Say it before anything is played in a frame: everything counts from here.</summary>
        /// <param name="seconds">Of the window. It may never go back.</param>
        public void Tell(double seconds) => now = seconds;

        /// <summary>Lets something be heard, at once or a little later.</summary>
        /// <param name="inSeconds">When its moment is, from now. Less than nothing: it is already over by so much.</param>
        /// <param name="gain">From 0 to 1, without the sound's own volume.</param>
        /// <param name="owner">Who can take it back, see <see cref="Stop"/>.</param>
        /// <param name="take">Which one of a sound that goes in order, from 0. Else it is chosen here.</param>
        public void Play(Sound sound, double inSeconds = 0, float gain = 1f, float side = 0f, float hertz = SoundTable.DullNear, int owner = Nobody, int take = 0)
        {
            SoundDef def = SoundTable.Sounds[(int)sound];
            if (gain < 0.001f || inSeconds < -LatestSeconds || waitingCount == waiting.Length) return;
            float pitch = (float)Math.Pow(2, (chance.NextDouble() * 2 - 1) * def.Pitch / 12);
            // Its own start is before its moment. When there is no time left for that, the moment waits rather than lose its beginning.
            waiting[waitingCount++] = new Order
            {
                Sound = sound,
                Owner = owner,
                Take = def.InOrder ? Math.Min(def.Takes - 1, take) : Choose((int)sound, def.Takes),
                At = now + inSeconds - def.Mark / 1000 / pitch,
                Moment = now + inSeconds,
                Gain = gain * (float)Math.Pow(10, def.Volume / 20),
                Side = side,
                Hertz = hertz,
                Pitch = pitch,
            };
        }

        // Never the same one twice in a row.
        private int Choose(int sound, int takes)
        {
            int take = takes == 1 ? 0 : lastTake[sound] < 0 ? chance.Next(takes) : (lastTake[sound] + 1 + chance.Next(takes - 1)) % takes;
            return lastTake[sound] = take;
        }

        /// <summary>What this owner began goes away within a moment, and what he had yet to begin is not heard.</summary>
        /// <param name="isPlayingToo">False: what has begun goes on.</param>
        public void Stop(int owner, bool isPlayingToo = true)
        {
            for (int i = waitingCount - 1; i >= 0; i--)
                if (waiting[i].Owner == owner) waiting[i] = waiting[--waitingCount];
            for (int i = 0; i < voices.Length && isPlayingToo; i++)
                if (voices[i].IsUsed && voices[i].Owner == owner) voices[i].Fades = Math.Min(voices[i].Fades, now);
        }

        /// <summary>Silence at once: another match.</summary>
        public void Silence()
        {
            waitingCount = 0;
            ducked = double.NegativeInfinity;
            for (int i = 0; i < voices.Length; i++) End(ref voices[i]);
        }

        /// <summary>Call it every frame, after everything that wants to be heard.</summary>
        /// <param name="seconds">Of the window. It may never go back.</param>
        /// <param name="frame">How long a frame lasts: what is due before the middle of it begins now.</param>
        public void Update(double seconds, double frame)
        {
            now = seconds;
            for (int i = 0; i < voices.Length; i++)
                if (voices[i].IsUsed && (now >= voices[i].Ends || now >= voices[i].Fades + FadeSeconds)) End(ref voices[i]);
            for (int i = 0; i < waitingCount; i++)
            {
                if (waiting[i].At > now + Math.Min(frame, LongestFrame) / 2) continue;
                Order order = waiting[i];
                waiting[i--] = waiting[--waitingCount];
                // Its time passed while the window hung.
                if (now <= order.Moment + LatestSeconds) Begin(order);
            }
            float left = SoundMix.Duck(now - ducked);
            for (int i = 0; i < voices.Length; i++)
            {
                ref Voice voice = ref voices[i];
                if (!voice.IsUsed) continue;
                SoundDef def = SoundTable.Sounds[(int)voice.Sound];
                float fade = now < voice.Fades ? 1f : (float)Math.Max(0, 1 - (now - voice.Fades) / FadeSeconds);
                voice.Source.volume = voice.Gain * fade * (def.Ducks || def.Group != SoundGroup.Fight ? 1f : left) * Loudness(def.Group);
            }
        }

        private void Begin(in Order order)
        {
            SoundDef def = SoundTable.Sounds[(int)order.Sound];
            AudioClip clip = clips[(int)order.Sound][order.Take];
            if (clip == null || !TryFree(order.Sound, def, out int free)) return;
            ref Voice voice = ref voices[free];
            End(ref voice);
            voice.Sound = order.Sound;
            voice.Owner = order.Owner;
            voice.Gain = order.Gain;
            voice.Began = now;
            voice.Ends = now + clip.length / order.Pitch;
            voice.Fades = double.PositiveInfinity;
            voice.IsUsed = true;
            voice.Source.clip = clip;
            voice.Source.pitch = order.Pitch;
            voice.Source.panStereo = order.Side;
            voice.Filter.enabled = order.Hertz < OpenHertz;
            voice.Filter.cutoffFrequency = order.Hertz;
            if (def.Ducks) ducked = now;
            voice.Source.volume = 0f; // Update sets it in this very call
            voice.Source.Play();
        }

        // One that is silent, or the oldest of its own kind when there are enough of those, or the oldest of the least important ones. None when
        // everything that sounds matters more.
        private bool TryFree(Sound sound, SoundDef def, out int free)
        {
            free = -1;
            int same = 0, oldest = -1, silent = -1;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].IsUsed)
                {
                    silent = i;
                    continue;
                }
                if (voices[i].Sound == sound)
                {
                    same++;
                    if (oldest < 0 || voices[i].Began < voices[oldest].Began) oldest = i;
                }
                if (free < 0 || Rank(i) > Rank(free) || Rank(i) == Rank(free) && voices[i].Began < voices[free].Began) free = i;
            }
            if (same >= def.Most) free = oldest;
            else if (silent >= 0) free = silent;
            return same >= def.Most || silent >= 0 || Rank(free) >= def.Rank;
        }

        private int Rank(int voice) => SoundTable.Sounds[(int)voices[voice].Sound].Rank;

        private static void End(ref Voice voice)
        {
            if (voice.IsUsed) voice.Source.Stop();
            voice.IsUsed = false;
        }

        public void Destroy() => UnityEngine.Object.Destroy(holder);
    }
}
