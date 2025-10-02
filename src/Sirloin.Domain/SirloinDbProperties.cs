namespace Sirloin;

public static class SirloinDbProperties
{
    public static string DbTablePrefix { get; set; } = "Sirloin";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "Sirloin";
}
