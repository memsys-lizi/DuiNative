using System.IO;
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
}
