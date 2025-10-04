using System;
using System.Text.Json.Serialization;

namespace Sirloin.Sessions;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "success")]
[JsonDerivedType(typeof(SirloinSessionVerifyFailedResult), 0)]
[JsonDerivedType(typeof(SirloinSessionVerifySuccessResult), 1)]
public abstract class SirloinSessionVerifyResult
{
    public DateTime ExpiresAt { get; set; }
}

public class SirloinSessionVerifyFailedResult : SirloinSessionVerifyResult
{
    /// <summary>
    /// 还可以尝试多少次
    /// </summary>
    public int AllowRetryCount { get; set; }
}

public class SirloinSessionVerifySuccessResult : SirloinSessionVerifyResult
{
    /// <summary>
    /// Bearer Token
    /// </summary>
    public required string Token { get; set; }
}