using System;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Sessions;

namespace Sirloin.Infrastructures;

public class VerifyCodeGenerator : ISessionVerifyCodeGenerator
{
    public ValueTask<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(Random.Shared.Next(100000, 999999).ToString());
    }
}