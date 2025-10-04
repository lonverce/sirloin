using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.Sessions;

public interface ISessionVerifyCodeGenerator
{
    ValueTask<string> GenerateAsync(CancellationToken cancellationToken = default);
}