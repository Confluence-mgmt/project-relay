using System;
using System.Text;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Reads the files of Tools/unity/bake.py, low byte first. A file that is too short or too long is refused.</summary>
    internal sealed class ByteReader
    {
        private readonly byte[] file;
        private int at;

        public ByteReader(byte[] file, string mark)
        {
            this.file = file ?? throw new ArgumentNullException(nameof(file));
            if (file.Length < mark.Length || Encoding.ASCII.GetString(file, 0, mark.Length) != mark) throw new ArgumentException($"This is no {mark} file.");
            at = mark.Length;
        }

        public byte Byte() => file[Skip(1)];
        public short Short() => BitConverter.ToInt16(file, Skip(2));
        public int Int() => BitConverter.ToInt32(file, Skip(4));
        public float Float() => BitConverter.ToSingle(file, Skip(4));

        public string Text()
        {
            int length = Byte();
            return Encoding.UTF8.GetString(file, Skip(length), length);
        }

        public Vector3 Vector() => new Vector3(Float(), Float(), Float());

        public Vector3[] Vectors(int count)
        {
            var all = new Vector3[count];
            for (int i = 0; i < count; i++) all[i] = Vector();
            return all;
        }

        public short[] Shorts(int count)
        {
            var all = new short[count];
            Buffer.BlockCopy(file, Skip(count * 2), all, 0, count * 2);
            return all;
        }

        public void End()
        {
            if (at != file.Length) throw new ArgumentException("The file is longer than what is in it.");
        }

        private int Skip(int bytes)
        {
            int from = at;
            if (bytes < 0 || from + bytes > file.Length) throw new ArgumentException("The file is cut off.");
            at += bytes;
            return from;
        }
    }
}
