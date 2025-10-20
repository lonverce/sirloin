namespace Sirloin.Sessions;

public class SessionOptions
{
    public int VerificationExpirationInMinutes { get; set; }
    
    public int MaxRetryCount { get; set; }
    
    public int SessionExpirationInMinutes { get; set; }

    public int LimitPerDay { get; set; } = 50;

    public int LimitPerHour { get; set; } = 20;

    public int LimitPerMinute { get; set;} = 1;
}