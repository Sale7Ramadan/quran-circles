namespace QuranCircles.Data.Features.EducationLevels;

public interface IEducationLevelRepository
{
    Task<IReadOnlyList<EducationLevel>> ListAsync(bool? isActive, CancellationToken ct);
    Task<EducationLevel?> LockAsync(int id, CancellationToken ct);
    void Add(EducationLevel level);
    void Remove(EducationLevel level);
}
