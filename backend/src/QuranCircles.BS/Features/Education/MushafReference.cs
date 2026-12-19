namespace QuranCircles.BS.Features.Education;

public static class MushafReference
{
    public const string Id = "madinah-hafs-604";
    public const string Name = "مصحف المدينة النبوية برواية حفص";
    public const int PageCount = 604;
    public const int JuzCount = 30;

    // Derived from Tanzil Quran Metadata v1.0, (C) 2008-2009 Tanzil.info, CC-BY.
    // https://tanzil.net/docs/Quran_Metadata
    // https://tanzil.net/res/text/metadata/quran-data.xml
    // A boundary page belongs to both juzs when it contains verses from each.
    public static IReadOnlyList<JuzPageRange> Juzs { get; } = Array.AsReadOnly<JuzPageRange>(
    [
        new(1, 1, 21),
        new(2, 22, 41),
        new(3, 42, 62),
        new(4, 62, 81),
        new(5, 82, 101),
        new(6, 102, 121),
        new(7, 121, 141),
        new(8, 142, 161),
        new(9, 162, 181),
        new(10, 182, 201),
        new(11, 201, 221),
        new(12, 222, 241),
        new(13, 242, 261),
        new(14, 262, 281),
        new(15, 282, 301),
        new(16, 302, 321),
        new(17, 322, 341),
        new(18, 342, 361),
        new(19, 362, 381),
        new(20, 382, 401),
        new(21, 402, 421),
        new(22, 422, 441),
        new(23, 442, 461),
        new(24, 462, 481),
        new(25, 482, 502),
        new(26, 502, 521),
        new(27, 522, 541),
        new(28, 542, 561),
        new(29, 562, 581),
        new(30, 582, 604)
    ]);
}
