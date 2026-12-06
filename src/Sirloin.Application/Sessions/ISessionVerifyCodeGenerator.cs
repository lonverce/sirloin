namespace Sirloin.Sessions;

public interface ISessionVerifyCodeGenerator
{
    ValueTask<string> GenerateAsync(CancellationToken cancellationToken = default);
}