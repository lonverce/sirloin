namespace Sirloin.Infrastructures;

public class SessionJwtOptions
{
    public required string PrivateKey { get; set; }
    
    public required string Issuer { get; set; }
    
    public required string Audience { get; set; }
}