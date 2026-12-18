namespace QuranCircles.BS.Features.Auth;

public interface ICurrentUser
{
    CurrentSession Session { get; }
}
