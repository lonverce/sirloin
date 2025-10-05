namespace Sirloin;

public static class AutoImportDbProperties
{
    public static string DbTablePrefix { get; set; } = "AutoImport";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "Sirloin";
}