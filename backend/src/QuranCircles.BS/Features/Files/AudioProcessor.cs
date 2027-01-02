using QuranCircles.BS.Features.Library;

namespace QuranCircles.BS.Features.Files;

// MPEG Layer III. Walk every frame, including VBR, instead of trusting the first bitrate or the ID3 duration.
internal static class AudioProcessor
{
    private static ReadOnlySpan<int> Mpeg1 => [0,32,40,48,56,64,80,96,112,128,160,192,224,256,320];
    private static ReadOnlySpan<int> Mpeg2 => [0,8,16,24,32,40,48,56,64,80,96,112,128,144,160];
    private static ReadOnlySpan<int> SampleRates => [44100,48000,32000];
    private static LibraryException Invalid() => new(LibraryError.Invalid, "تعذّر التحقق من بنية تسجيل MP3 أو مدته.");

    public static async Task<long> PrepareAsync(FileStream file, int maxMinutes, CancellationToken ct)
    {
        if (file.Length < 10) throw Invalid();
        await LocalMalwareScanner.CheckAudioAsync(file, ct);
        Span<byte> header = stackalloc byte[10];
        file.Position = 0;
        file.ReadExactly(header);
        long first = 0;
        if (header.StartsWith("ID3"u8))
        {
            if (header[3] is < 2 or > 4 || header[4] == 255 || (header[5] & 15) != 0) throw Invalid();
            for (int i = 6; i < 10; i++)
            {
                if (header[i] > 127) throw Invalid();
                first = (first << 7) + header[i];
            }
            first += header[3] == 4 && (header[5] & 16) != 0 ? 20 : 10;
        }

        var end = file.Length;
        if (end >= 128)
        {
            file.Position = end - 128;
            file.ReadExactly(header[..3]);
            if (header.StartsWith("TAG"u8)) end -= 128;
        }

        long samples = 0;
        int rate = 0, frames = 0;
        Span<byte> frame = stackalloc byte[1441];
        file.Position = first;
        while (file.Position < end)
        {
            ct.ThrowIfCancellationRequested();
            long remaining = end - file.Position;
            if (remaining < 4) throw Invalid();
            file.ReadExactly(frame[..4]);
            int version = (frame[1] >> 3) & 3;
            int bitrateIndex = frame[2] >> 4;
            int rateIndex = (frame[2] >> 2) & 3;
            if (frame[0] != 255 || (frame[1] & 0xe6) != 0xe2 || version == 1 ||
                bitrateIndex is 0 or 15 || rateIndex == 3 || (frame[3] & 3) == 2)
                throw Invalid();

            int frequency = SampleRates[rateIndex] >> (version == 3 ? 0 : version == 2 ? 1 : 2);
            if (rate != 0 && frequency != rate) throw Invalid();
            rate = frequency;
            int kbps = version == 3 ? Mpeg1[bitrateIndex] : Mpeg2[bitrateIndex];
            int bytes = (version == 3 ? 144000 : 72000) * kbps / rate + ((frame[2] >> 1) & 1);
            if (bytes > remaining || bytes > frame.Length) throw Invalid();
            file.ReadExactly(frame[4..bytes]);
            int sideStart = (frame[1] & 1) == 0 ? 6 : 4;
            bool mono = (frame[3] & 0xc0) == 0xc0;
            int sideSize = version == 3 ? (mono ? 17 : 32) : (mono ? 9 : 17);
            if (bytes < sideStart + sideSize) throw Invalid();
            int reservoir = version == 3 ? (frame[sideStart] << 1) | (frame[sideStart + 1] >> 7) : frame[sideStart];
            if (reservoir > file.Position - bytes - first) throw Invalid();

            // Preserve Xing/Info frames for seeking, discard only outer ID3 tags.
            var data = frame[(sideStart + sideSize)..bytes];
            if (frames++ == 0 && (data.StartsWith("Xing"u8) || data.StartsWith("Info"u8))) continue;
            samples += version == 3 ? 1152 : 576;
            if (samples > (long)maxMinutes * 60 * rate)
                throw new LibraryException(LibraryError.Invalid, $"مدة التسجيل تتجاوز {maxMinutes} دقيقة.");
        }
        if (frames < 2 || samples == 0) throw Invalid();
        if (file.Length != end) file.SetLength(end);
        file.Position = first;
        return end - first;
    }
}
