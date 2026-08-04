using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace DuiNative.Binary;

public sealed class DuibReadOptions
{
    public int MaximumFileBytes { get; set; } = 64 * 1024 * 1024;
    public int MaximumChunkCount { get; set; } = 64;
    public int MaximumNodeCount { get; set; } = 100_000;
    public int MaximumTreeDepth { get; set; } = 512;
    public ushort SupportedRuntimeApiVersion { get; set; } = DuiBinaryVersions.RuntimeApi;
    public ushort SupportedComponentApiVersion { get; set; } = DuiBinaryVersions.ComponentApi;
}

public sealed class DuibFormatException : IOException
{
    public DuibFormatException(string code, string message)
        : base(code + ": " + message)
    {
        Code = code;
    }

    public string Code { get; }
}

public static class DuibReader
{
    private static readonly byte[] Magic = { 0x44, 0x55, 0x49, 0x42 };
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    public static DuiDocument Read(string path, DuibReadOptions? options = null)
    {
        using (var stream = File.OpenRead(path))
        {
            return Read(stream, options);
        }
    }

    public static DuiDocument Read(Stream stream, DuibReadOptions? options = null)
    {
        options = options ?? new DuibReadOptions();
        if (!stream.CanRead)
        {
            throw new ArgumentException("Stream must be readable.", nameof(stream));
        }

        if (stream.CanSeek && stream.Length > options.MaximumFileBytes)
        {
            throw new DuibFormatException("DUIB0010", "File exceeds configured size limit.");
        }

        using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
        {
            var magic = ReadExact(reader, 4, "DUIB0001");
            for (var index = 0; index < Magic.Length; index++)
            {
                if (magic[index] != Magic[index])
                {
                    throw new DuibFormatException("DUIB0001", "Invalid DUIB header.");
                }
            }

            var formatVersion = reader.ReadUInt16();
            var runtimeApiVersion = reader.ReadUInt16();
            var componentApiVersion = reader.ReadUInt16();
            reader.ReadUInt16();
            var chunkCount = reader.ReadUInt32();
            if (formatVersion != DuiBinaryVersions.Format)
            {
                throw new DuibFormatException("DUIB0002", "Unsupported format version " + formatVersion + ".");
            }

            if (runtimeApiVersion != options.SupportedRuntimeApiVersion)
            {
                throw new DuibFormatException(
                    "DUIB0018",
                    "View requires runtime API " + runtimeApiVersion +
                    ", but this host supports " + options.SupportedRuntimeApiVersion +
                    ". Update the shared host or rebuild the view with a matching compiler.");
            }

            if (componentApiVersion != options.SupportedComponentApiVersion)
            {
                throw new DuibFormatException(
                    "DUIB0019",
                    "View requires component API " + componentApiVersion +
                    ", but this host supports " + options.SupportedComponentApiVersion +
                    ". Update the shared host or rebuild the view with a matching compiler.");
            }

            if (chunkCount > options.MaximumChunkCount)
            {
                throw new DuibFormatException("DUIB0003", "Unreasonable chunk count.");
            }

            var chunks = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            for (var index = 0; index < chunkCount; index++)
            {
                var id = Encoding.ASCII.GetString(ReadExact(reader, 4, "DUIB0004"));
                var length = reader.ReadUInt32();
                var expectedCrc = reader.ReadUInt32();
                if (length > options.MaximumFileBytes)
                {
                    throw new DuibFormatException("DUIB0005", "Invalid chunk length for " + id + ".");
                }

                var payload = ReadExact(reader, checked((int)length), "DUIB0005");
                if (Crc32.Compute(payload) != expectedCrc)
                {
                    throw new DuibFormatException("DUIB0006", "Checksum mismatch for " + id + ".");
                }

                if (chunks.ContainsKey(id))
                {
                    throw new DuibFormatException("DUIB0011", "Duplicate chunk " + id + ".");
                }
                chunks.Add(id, payload);
            }

            if (stream.CanSeek && stream.Position != stream.Length)
            {
                throw new DuibFormatException("DUIB0007", "Trailing data.");
            }

            var meta = Deserialize<MetaChunk>(chunks, "META");
            var nodes = Deserialize<DuiNodeData[]>(chunks, "NODE");
            var styles = Deserialize<DuiStyleRuleData[]>(chunks, "STYL");
            ValidateNodes(nodes, meta.Roots, options);
            return new DuiDocument
            {
                FormatVersion = formatVersion,
                RuntimeApiVersion = runtimeApiVersion,
                ComponentApiVersion = componentApiVersion,
                SourceFile = meta.SourceFile,
                ViewName = meta.ViewName,
                SourceHash = meta.SourceHash,
                Roots = meta.Roots,
                LocalStates = meta.LocalStates,
                Nodes = nodes,
                Styles = styles
            };
        }
    }

    private static T Deserialize<T>(IReadOnlyDictionary<string, byte[]> chunks, string id)
    {
        if (!chunks.TryGetValue(id, out var payload))
        {
            throw new DuibFormatException("DUIB0008", "Missing " + id + " chunk.");
        }

        try
        {
            var result = JsonSerializer.Deserialize<T>(payload, JsonOptions);
            return result ?? throw new DuibFormatException("DUIB0008", "Empty " + id + " chunk.");
        }
        catch (JsonException exception)
        {
            throw new DuibFormatException("DUIB0008", "Invalid " + id + " JSON: " + exception.Message);
        }
    }

    private static byte[] ReadExact(BinaryReader reader, int length, string code)
    {
        var bytes = reader.ReadBytes(length);
        if (bytes.Length != length)
        {
            throw new DuibFormatException(code, "Unexpected end of file.");
        }

        return bytes;
    }

    private static void ValidateNodes(
        IReadOnlyList<DuiNodeData> nodes,
        IReadOnlyList<int> roots,
        DuibReadOptions options)
    {
        if (nodes.Count > options.MaximumNodeCount)
        {
            throw new DuibFormatException("DUIB0012", "Node count exceeds configured limit.");
        }

        for (var index = 0; index < nodes.Count; index++)
        {
            var node = nodes[index];
            if (node.Id != index)
            {
                throw new DuibFormatException("DUIB0013", "Node ids must be dense and ordered.");
            }

            foreach (var child in node.Children)
            {
                if (child < 0 || child >= nodes.Count || nodes[child].ParentId != node.Id)
                {
                    throw new DuibFormatException("DUIB0014", "Invalid child relationship.");
                }
            }
        }

        var visiting = new byte[nodes.Count];
        foreach (var root in roots)
        {
            ValidateDepth(root, nodes, visiting, 0, options.MaximumTreeDepth);
        }
    }

    private static void ValidateDepth(
        int nodeId,
        IReadOnlyList<DuiNodeData> nodes,
        byte[] visiting,
        int depth,
        int maximumDepth)
    {
        if (nodeId < 0 || nodeId >= nodes.Count)
        {
            throw new DuibFormatException("DUIB0015", "Invalid root node.");
        }

        if (depth > maximumDepth)
        {
            throw new DuibFormatException("DUIB0016", "Tree depth exceeds configured limit.");
        }

        if (visiting[nodeId] == 1)
        {
            throw new DuibFormatException("DUIB0017", "Node cycle detected.");
        }

        if (visiting[nodeId] == 2)
        {
            return;
        }

        visiting[nodeId] = 1;
        foreach (var child in nodes[nodeId].Children)
        {
            ValidateDepth(child, nodes, visiting, depth + 1, maximumDepth);
        }

        visiting[nodeId] = 2;
    }

    private sealed class MetaChunk
    {
        public string SourceFile { get; set; } = string.Empty;
        public string ViewName { get; set; } = string.Empty;
        public string SourceHash { get; set; } = string.Empty;
        public int[] Roots { get; set; } = Array.Empty<int>();
        public DuiLocalStateData[] LocalStates { get; set; } = Array.Empty<DuiLocalStateData>();
    }
}
