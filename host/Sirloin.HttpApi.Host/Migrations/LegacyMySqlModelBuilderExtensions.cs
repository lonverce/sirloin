using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Metadata;

namespace Sirloin.Migrations;

// Keep the original Pomelo snapshots compilable without loading an EF Core 9 provider.
// Oracle's provider uses the same default identity strategy for numeric keys.
internal static class MySqlModelBuilderExtensions
{
    public static ModelBuilder AutoIncrementColumns(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn);
        return modelBuilder;
    }
}
