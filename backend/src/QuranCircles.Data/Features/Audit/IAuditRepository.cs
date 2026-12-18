namespace QuranCircles.Data.Features.Audit;

public interface IAuditRepository
{
    void Append(AuditLog entry);
}
