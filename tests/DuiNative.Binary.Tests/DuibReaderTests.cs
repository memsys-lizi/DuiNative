using System.IO;
using System.IO.Compression;
using System.Text.Json;
using DuiNative.Binary;
using Xunit;

namespace DuiNative.Tests;

public sealed class DuibReaderTests
{
    [Fact]
    public void ReadsFileProducedByTypeScriptCompiler()
    {
        using var stream = FixtureData.OpenValid();
        var document = DuibReader.Read(stream);

        Assert.Equal((ushort)1, document.FormatVersion);
        Assert.Equal("Fixture", document.ViewName);
        Assert.Equal(2, document.Nodes.Count);
        Assert.Equal("Page", document.Nodes[0].Type);
        Assert.Equal("model.title", document.Nodes[0].Properties[0].Value.Program[0].Path);
        Assert.Equal("binary", document.Nodes[1].Properties[0].Value.Program[2].Op);
    }

    [Fact]
    public void RejectsTamperedChunk()
    {
        var bytes = FixtureData.ValidBytes();
        bytes[^1] ^= 0xff;
        using var stream = new MemoryStream(bytes, false);

        var exception = Assert.Throws<DuibFormatException>(() => DuibReader.Read(stream));
        Assert.Equal("DUIB0006", exception.Code);
    }

    [Fact]
    public void RejectsUnreasonableNodeLimit()
    {
        using var stream = FixtureData.OpenValid();
        var exception = Assert.Throws<DuibFormatException>(() =>
            DuibReader.Read(stream, new DuibReadOptions { MaximumNodeCount = 1 }));
        Assert.Equal("DUIB0012", exception.Code);
    }

    [Fact]
    public void RejectsViewBuiltForNewerRuntimeApi()
    {
        var bytes = FixtureData.ValidBytes();
        bytes[6] = 2;
        using var stream = new MemoryStream(bytes, false);

        var exception = Assert.Throws<DuibFormatException>(() => DuibReader.Read(stream));
        Assert.Equal("DUIB0018", exception.Code);
        Assert.Contains("Update the shared host", exception.Message);
    }

    [Fact]
    public void RejectsViewBuiltForNewerComponentApi()
    {
        var bytes = FixtureData.ValidBytes();
        bytes[8] = 2;
        using var stream = new MemoryStream(bytes, false);

        var exception = Assert.Throws<DuibFormatException>(() => DuibReader.Read(stream));
        Assert.Equal("DUIB0019", exception.Code);
    }

    [Fact]
    public void RejectsPackBuiltForDifferentRuntimeApi()
    {
        var file = Path.Combine(Path.GetTempPath(), "duinative-pack-" + System.Guid.NewGuid() + ".duipack");
        try
        {
            using (var output = File.Create(file))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
            using (var entry = archive.CreateEntry("manifest.json").Open())
            {
                JsonSerializer.Serialize(entry, new DuiPackManifest
                {
                    FormatVersion = 1,
                    RuntimeApiVersion = 2,
                    ComponentApiVersion = 1,
                    Id = "CompatibilityProbe",
                    Version = "1.0.0"
                });
            }

            var exception = Assert.Throws<DuiPackFormatException>(() => DuiPackReader.Open(file));
            Assert.Equal("DUIPACK0004", exception.Code);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
