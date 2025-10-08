using System;
using System.Text.Json.Serialization;

namespace Sirloin;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "success")]
[JsonDerivedType(typeof(SessionVerifyFailedResult), "false")]
[JsonDerivedType(typeof(SessionVerifySuccessResult), "true")]
public abstract class SessionVerifyResult
{
    public DateTime ExpiresAt { get; set; }
}

public class SessionVerifyFailedResult : SessionVerifyResult
{
    /// <summary>
    /// 还可以尝试多少次
    /// </summary>
    public int AllowRetryCount { get; set; }
}

public class SessionVerifySuccessResult : SessionVerifyResult
{
    /// <summary>
    /// Bearer Token
    /// </summary>
    public required string Token { get; set; }
    
    public required SessionDto Session { get; set; }
    
    public required UserDto User { get; set; }
    
    public required AccountDto Account { get; set; }
}