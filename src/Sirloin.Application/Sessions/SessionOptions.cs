namespace Sirloin.Sessions;

public class SessionOptions
{
    public int VerificationExpirationInMinutes { get; set; }
    
    public int MaxRetryCount { get; set; }
    
    public int SessionExpirationInMinutes { get; set; }
}