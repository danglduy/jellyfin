using System;
using MediaBrowser.MediaEncoding.Probing;
using Xunit;

namespace Jellyfin.MediaEncoding.Tests.Probing;

public class FieldSamplerTests
{
    [Theory]
    [InlineData(0, 505, 5, true)] // PsF
    [InlineData(83, 402, 25, true)] // PsF, the least clear episode measured
    [InlineData(5, 236, 269, true)] // PsF with many still pictures
    [InlineData(361, 148, 1, false)] // 1080i, the least clear episode measured
    [InlineData(510, 0, 0, false)] // 1080i
    [InlineData(485, 20, 5, false)] // hard telecine
    [InlineData(200, 300, 10, false)] // mixed
    [InlineData(0, 40, 470, false)] // almost only still pictures
    [InlineData(0, 0, 510, false)]
    [InlineData(0, 0, 0, false)]
    public void IsProgressive_OnlyWhenClear(int interlaced, int progressive, int undetermined, bool expected)
        => Assert.Equal(expected, FieldSampler.IsProgressive(new FieldSampler.FieldCounts(interlaced, progressive, undetermined)));

    [Fact]
    public void ParseIdetOutput_ReadsLastMultiFrameLine()
    {
        const string Output = """
            [Parsed_idet_0 @ 000001] Repeated Fields: Neither:     0 Top:     0 Bottom:     0
            [Parsed_idet_0 @ 000001] Multi frame detection: TFF:     0 BFF:     0 Progressive:     0 Undetermined:     0
            [Parsed_idet_0 @ 000002] Repeated Fields: Neither:    51 Top:     0 Bottom:     0
            [Parsed_idet_0 @ 000002] Single frame detection: TFF:     9 BFF:     9 Progressive:     9 Undetermined:    24
            [Parsed_idet_0 @ 000002] Multi frame detection: TFF:    26 BFF:     1 Progressive:    11 Undetermined:    13
            """;

        Assert.Equal(new FieldSampler.FieldCounts(27, 11, 13), FieldSampler.ParseIdetOutput(Output));
    }

    [Fact]
    public void ParseIdetOutput_NoCounts_ReturnsNull()
        => Assert.Null(FieldSampler.ParseIdetOutput("Error opening input file"));

    [Fact]
    public void GetSamplePositions_SpreadInsideTheVideo()
    {
        var positions = FieldSampler.GetSamplePositions(TimeSpan.FromMinutes(44));

        Assert.Equal(10, positions.Count);
        Assert.Equal(TimeSpan.FromMinutes(4), positions[0]);
        Assert.Equal(TimeSpan.FromMinutes(40), positions[^1]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(59)]
    public void GetSamplePositions_TooShort_IsEmpty(int seconds)
        => Assert.Empty(FieldSampler.GetSamplePositions(TimeSpan.FromSeconds(seconds)));
}
