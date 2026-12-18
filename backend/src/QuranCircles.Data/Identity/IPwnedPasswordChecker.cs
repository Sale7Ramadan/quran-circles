namespace QuranCircles.Data.Identity;

public interface IPwnedPasswordChecker
{
    Task<bool?> IsPwnedAsync(string password);
}
