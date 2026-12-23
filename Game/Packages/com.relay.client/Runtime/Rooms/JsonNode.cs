using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Relay.Client.Rooms
{
    /// <summary>
    /// Reads and writes the JSON of the service with what .NET Standard brings along: JSON as XML nodes. Unity needs no package for it, and nothing here goes by
    /// reflection, which Unity's compiler to C++ could cut away. All of it throws FormatException for something that is not there or not of the right kind.
    /// </summary>
    internal readonly struct JsonNode
    {
        private const int Deepest = 16;
        private const long LatestMs = 10L * 365 * 24 * 3600 * 1000;

        private readonly XElement _node;

        private JsonNode(XElement node) => _node = node;

        public static JsonNode Parse(byte[] text)
        {
            try
            {
                using var reader = JsonReaderWriterFactory.CreateJsonReader(text, new XmlDictionaryReaderQuotas { MaxDepth = Deepest });
                return new JsonNode(XElement.Load(reader));
            }
            // Any kind: for some broken texts the reader itself fails, with IndexOutOfRangeException. Not even the message goes on, because what was sent could be in it.
            catch (Exception) { throw new FormatException(); }
        }

        /// <summary>One flat object. What is null is left out.</summary>
        public static byte[] Write(params (string Name, object? Value)[] fields)
        {
            using var stream = new MemoryStream();
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), ownsStream: false))
            {
                writer.WriteStartElement("root");
                writer.WriteAttributeString("type", "object");
                foreach (var (name, value) in fields)
                {
                    if (value == null) continue;
                    writer.WriteStartElement(name);
                    writer.WriteAttributeString("type", value is string ? "string" : "number");
                    writer.WriteString(Convert.ToString(value, CultureInfo.InvariantCulture));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return stream.ToArray();
        }

        public string Text(string name) => TextOrNull(name) ?? throw new FormatException();

        public string? TextOrNull(string name) => Get(name, "string")?.Value;

        public long Long(string name) => LongOrNull(name) ?? throw new FormatException();

        public long? LongOrNull(string name) => Get(name, "number") is XElement node ? LongOf(node) : (long?)null;

        /// <summary>A moment on the clock of the service. That begins at 0 when it starts, so what lies years ahead is nonsense, and nobody has to calculate with it.</summary>
        public long Moment(string name) => MomentOrNull(name) ?? throw new FormatException();

        public long? MomentOrNull(string name) => LongOrNull(name) is long value ? value >= 0 && value <= LatestMs ? value : throw new FormatException() : (long?)null;

        public int Whole(string name, int least, int most) => Long(name) is long value && value >= least && value <= most ? (int)value : throw new FormatException();

        public bool Bool(string name) => (Get(name, "boolean") ?? throw new FormatException()).Value == "true";

        public T Enum<T>(string name) where T : struct, Enum => EnumOrNull<T>(name) ?? throw new FormatException();

        /// <summary>By name only. A name that this game does not know is no answer it could show.</summary>
        public T? EnumOrNull<T>(string name) where T : struct, Enum
        {
            if (TextOrNull(name) is not string text) return null;
            return System.Enum.IsDefined(typeof(T), text) ? System.Enum.Parse<T>(text) : throw new FormatException();
        }

        /// <summary>A match number. It is text, because it has 20 digits.</summary>
        public ulong MatchId(string name) => MatchIdOrNull(name) ?? throw new FormatException();

        public ulong? MatchIdOrNull(string name)
        {
            if (TextOrNull(name) is not string text) return null;
            return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong value) ? value : throw new FormatException();
        }

        public JsonNode? ObjectOrNull(string name) => Get(name, "object") is XElement node ? new JsonNode(node) : (JsonNode?)null;

        public T[] List<T>(string name, Func<JsonNode, T> read) => Items(name, "object").Select(n => read(new JsonNode(n))).ToArray();

        public int[] Numbers(string name) => Items(name, "number").Select(n => LongOf(n) is long v && v >= int.MinValue && v <= int.MaxValue ? (int)v : throw new FormatException()).ToArray();

        private IEnumerable<XElement> Items(string name, string kind)
        {
            var items = (Get(name, "array") ?? throw new FormatException()).Elements().ToArray();
            return items.All(i => KindOf(i) == kind) ? items : throw new FormatException();
        }

        private XElement? Get(string name, string kind)
        {
            var node = KindOf(_node) == "object" ? _node.Element(name) : null;
            if (node == null) throw new FormatException();
            string found = KindOf(node);
            return found == "null" ? null : found == kind ? node : throw new FormatException();
        }

        private static string KindOf(XElement node) => (string?)node.Attribute("type") ?? "string";

        private static long LongOf(XElement node) =>
            long.TryParse(node.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value) ? value : throw new FormatException();
    }

    internal static class Hex
    {
        private const int SecretLetters = 64;

        /// <summary>Sessions and tokens are 32 random bytes.</summary>
        public static bool IsSecret(string text) => text.Length == SecretLetters && text.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f' || c >= 'A' && c <= 'F');

        public static byte[] Bytes(string text)
        {
            if (!IsSecret(text)) throw new FormatException();
            var bytes = new byte[SecretLetters / 2];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = byte.Parse(text.Substring(2 * i, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            return bytes;
        }
    }
}
