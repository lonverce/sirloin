namespace Sirloin.Sessions;

public static class SirloinSessionConst
{
    public const int DefaultMaxRetryCount = 3;
    
    public const int DefaultExpirationMinutes = 60 * 24;
    
    public const int DefaultVerificationExpirationInMinutes = 10;
    
    public const string AdminRole = "Admin";
    public const string UserRole = "User";
}