using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace DuiNative.Binary;

public sealed class DuiPackFormatException : IOException
{
    public DuiPackFormatException(string code, string message)
        : base(code + ": " + message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class DuiPackManifest
{
    public int FormatVersion { get; set; }
    public string Id { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public int RuntimeApiVersion { get; set; }
    public int ComponentApiVersion { get; set; }
    public string[] Views { get; set; } = Array.Empty<string>();
    public string[] Resources { get; set; } = Array.Empty<string>();
    public string CreatedUtc { get; set; } = string.Empty;
}

public sealed class DuiPack : IDisposable
{
    private readonly Stream _stream;
    private readonly ZipArchive _archive;

    internal DuiPack(Stream stream, ZipArchive archive, DuiPackManifest manifest)
    {
        _stream = stream;
        _archive = archive;
        Manifest = manifest;
    }

    public DuiPackManifest Manifest { get; }

    public DuiDocument OpenView(string archivePath)
    {
        var entry = _archive.GetEntry(archivePath) ??
            throw new FileNotFoundException("View not found in pack.", archivePath);
        using (var stream = entry.Open())
        {
            return DuibReader.Read(stream);
        }
    }

    public byte[] ReadResource(string archivePath, int maximumBytes = 32 * 1024 * 1024)
    {
        var entry = _archive.GetEntry(archivePath) ??
            throw new FileNotFoundException("Resource not found in pack.", archivePath);
        if (entry.Length > maximumBytes)
        {
            throw new InvalidDataException("Resource exceeds configured size limit.");
        }

        using (var input = entry.Open())
        using (var output = new MemoryStream())
        {
            input.CopyTo(output);
            return output.ToArray();
        }
    }

    public void Dispose()
    {
        _archive.Dispose();
        _stream.Dispose();
    }
}

public static class DuiPackReader
{
    public static DuiPack Open(string path)
    {
        var stream = File.OpenRead(path);
        try
        {
            var archive = new ZipArchive(stream, ZipArchiveMode.Read, false);
            var entry = archive.GetEntry("manifest.json") ??
                throw new DuiPackFormatException("DUIPACK0001", "manifest.json is missing.");
            DuiPackManifest? manifest;
            using (var manifestStream = entry.Open())
            {
                manifest = JsonSerializer.Deserialize<DuiPackManifest>(
                    manifestStream,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            if (manifest == null || string.IsNullOrWhiteSpace(manifest.Id))
            {
                throw new DuiPackFormatException("DUIPACK0002", "Invalid manifest.");
            }

            if (manifest.FormatVersion != DuiBinaryVersions.Format)
                throw new DuiPackFormatException("DUIPACK0003", "Unsupported format version " + manifest.FormatVersion + ".");
            if (manifest.RuntimeApiVersion != DuiBinaryVersions.RuntimeApi)
                throw new DuiPackFormatException(
                    "DUIPACK0004",
                    "Pack requires runtime API " + manifest.RuntimeApiVersion +
                    ", but this host supports " + DuiBinaryVersions.RuntimeApi + ".");
            if (manifest.ComponentApiVersion != DuiBinaryVersions.ComponentApi)
                throw new DuiPackFormatException(
                    "DUIPACK0005",
                    "Pack requires component API " + manifest.ComponentApiVersion +
                    ", but this host supports " + DuiBinaryVersions.ComponentApi + ".");

            return new DuiPack(stream, archive, manifest);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
