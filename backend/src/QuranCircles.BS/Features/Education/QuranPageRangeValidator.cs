namespace QuranCircles.BS.Features.Education;

public sealed class QuranPageRangeValidator
{
    public bool TryCountPages(int juzNumber, int fromPage, int toPage, out int pageCount)
    {
        pageCount = 0;
        if (juzNumber is < 1 or > MushafReference.JuzCount || fromPage > toPage) return false;
        var juz = MushafReference.Juzs[juzNumber - 1];
        if (fromPage < juz.FromPage || toPage > juz.ToPage) return false;
        pageCount = toPage - fromPage + 1;
        return true;
    }
}
