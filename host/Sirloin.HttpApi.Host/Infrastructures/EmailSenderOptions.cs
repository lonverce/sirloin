namespace Sirloin.Infrastructures;

public class EmailSenderOptions
{
    public required string SmtpHost { get; set; }
    public int SmtpPort { get; set; }
    public bool EnableSsl { get; set; }
    public required string SmtpUsername { get; set; }
    public required string SmtpPassword { get; set; }
    public required string SenderName { get; set; }
}