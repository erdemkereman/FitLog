namespace FitLog.Api.Interfaces;

public interface ICurrentUserService
{
    public int? UserId { get; }
    public string? Username { get; }
    public bool IsAuthenticated { get; }
}