namespace Qubell.Application.Services.Abstractions;

public interface IDemoContext
{
    string? Token { get; }
    string Address { get; }
    bool IsPublicHost { get; }
    void IssueCookie(string token, DateTimeOffset expires);
    void Clear();
}
