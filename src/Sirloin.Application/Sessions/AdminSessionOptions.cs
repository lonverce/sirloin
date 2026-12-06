namespace Sirloin.Sessions;

public class AdminSessionOptions
{
    public Guid AdminAccountId { get; set; } = Guid.Empty;
    
    public required string EmailAddress { get; set; }
}