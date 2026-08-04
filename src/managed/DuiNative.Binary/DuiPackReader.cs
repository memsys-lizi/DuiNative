using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace DuiNative.Binary;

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
                throw new InvalidDataException("DUIPACK0001: manifest.json is missing.");
            DuiPackManifest? manifest;
            using (var manifestStream = entry.Open())
            {
                manifest = JsonSerializer.Deserialize<DuiPackManifest>(
                    manifestStream,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            if (manifest == null || manifest.FormatVersion != 1 || string.IsNullOrWhiteSpace(manifest.Id))
            {
                throw new InvalidDataException("DUIPACK0002: invalid manifest.");
            }

            return new DuiPack(stream, archive, manifest);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
