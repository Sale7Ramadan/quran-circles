using Microsoft.EntityFrameworkCore;

namespace QuranCircles.Data.Persistence;

public sealed class QuranCirclesDbContext : DbContext
{
    public QuranCirclesDbContext(DbContextOptions<QuranCirclesDbContext> options)
        : base(options)
    {
    }
}
