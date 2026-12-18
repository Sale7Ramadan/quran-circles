namespace QuranCircles.BS.Features.Guardians;

public sealed record CreateGuardian(string UserName, string Password, string FullName,
    string PhoneNumber, Guid StudentId, bool RelationshipConfirmed);
