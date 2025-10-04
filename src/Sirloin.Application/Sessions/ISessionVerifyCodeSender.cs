using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.Sessions;

public interface ISessionVerifyCodeSender
{
    ValueTask SendVerifyCodeByEmailAsync(string code, string emailAddress, int validIntervalMinutes, CancellationToken cancellationToken = default);
}