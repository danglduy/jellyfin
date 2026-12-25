using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace MediaBrowser.MediaEncoding.Probing;

/// <summary>
/// Decides from samples of the picture whether video flagged as interlaced is really progressive (PsF).
/// The metadata of such video is identical to that of real interlaced video.
/// </summary>
internal static partial class FieldSampler
{
    /// <summary>
    /// The number of frames to decode per sample.
    /// </summary>
    internal const int FramesPerSample = 50;

    private const int SampleCount = 10;

    /// <summary>
    /// The share of the decided frames that has to be progressive. Measured over whole shows, PsF scored 0.83
    /// and up, real 1080i 0.29 and below, and hard telecine under 0.05.
    /// </summary>
    private const double MinProgressiveShare = 0.7;

    /// <summary>
    /// The share of all frames that has to be decided. Still pictures give no answer either way.
    /// </summary>
    private const double MinDecidedShare = 0.3;

    private static readonly TimeSpan _minDuration = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets the positions to sample, spread evenly over the video.
    /// </summary>
    /// <param name="duration">The duration of the video.</param>
    /// <returns>The positions, or none if the video is too short to judge.</returns>
    internal static IReadOnlyList<TimeSpan> GetSamplePositions(TimeSpan duration)
        => duration < _minDuration
            ? []
            : Enumerable.Range(1, SampleCount).Select(i => duration * i / (SampleCount + 1)).ToArray();

    /// <summary>
    /// Reads the frame counts from the output of the idet filter.
    /// </summary>
    /// <param name="output">The ffmpeg log output.</param>
    /// <returns>The frame counts, or <c>null</c> if there are none.</returns>
    internal static FieldCounts? ParseIdetOutput(string output)
    {
        var match = MultiFrameDetectionRegex().Matches(output).LastOrDefault();
        return match is null
            ? null
            : new FieldCounts(
                Parse(match.Groups["tff"]) + Parse(match.Groups["bff"]),
                Parse(match.Groups["progressive"]),
                Parse(match.Groups["undetermined"]));

        static int Parse(Group group) => int.Parse(group.ValueSpan, NumberStyles.Integer, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Decides whether the video is progressive. Anything unclear counts as interlaced.
    /// </summary>
    /// <param name="counts">The frame counts of all samples together.</param>
    /// <returns><c>true</c> if the video is progressive.</returns>
    internal static bool IsProgressive(FieldCounts counts)
    {
        var decided = counts.Interlaced + counts.Progressive;
        return decided > 0
            && decided >= MinDecidedShare * (decided + counts.Undetermined)
            && counts.Progressive >= MinProgressiveShare * decided;
    }

    [GeneratedRegex(@"Multi frame detection:\s*TFF:\s*(?<tff>\d+)\s*BFF:\s*(?<bff>\d+)\s*Progressive:\s*(?<progressive>\d+)\s*Undetermined:\s*(?<undetermined>\d+)")]
    private static partial Regex MultiFrameDetectionRegex();

    internal readonly record struct FieldCounts(int Interlaced, int Progressive, int Undetermined)
    {
        public static FieldCounts operator +(FieldCounts a, FieldCounts b)
            => new(a.Interlaced + b.Interlaced, a.Progressive + b.Progressive, a.Undetermined + b.Undetermined);
    }
}
