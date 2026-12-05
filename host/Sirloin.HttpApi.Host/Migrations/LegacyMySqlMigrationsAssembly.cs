using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Internal;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Sirloin.Migrations;

// EF's default assembly implementation is an internal API. Keep this adapter covered
// by offline SQL tests when updating EF: Oracle ignores Pomelo charset/collation and
// descending-index metadata in the five original migrations.
#pragma warning disable EF1001
public class LegacyMySqlMigrationsAssembly(
    ICurrentDbContext currentContext,
    IDbContextOptions options,
    IMigrationsIdGenerator idGenerator,
    IDiagnosticsLogger<DbLoggerCategory.Migrations> logger)
    : MigrationsAssembly(currentContext, options, idGenerator, logger)
{
    public override Migration CreateMigration(TypeInfo migrationClass, string activeProvider)
    {
        var migration = base.CreateMigration(migrationClass, activeProvider);
        var id = migrationClass.GetCustomAttribute<MigrationAttribute>()?.Id;
        if (activeProvider == "MySql.EntityFrameworkCore" && id != null &&
            string.CompareOrdinal(id, "20251008132039_AddDisabledFieldOnArrangement") <= 0)
        {
            TranslateOperations(migration.UpOperations);
            TranslateOperations(migration.DownOperations);
        }
        return migration;
    }

    private static void TranslateOperations(IReadOnlyList<MigrationOperation> operations)
    {
        // EF 10 builds each migration's operations as a List. Preserve the original
        // migration instance so provider code can still read its MigrationAttribute.
        var translated = CompatibleOperations.Translate(operations).ToList();
        var writable = (List<MigrationOperation>)operations;
        writable.Clear();
        writable.AddRange(translated);
    }

    private static class CompatibleOperations
    {
        public static IEnumerable<MigrationOperation> Translate(IReadOnlyList<MigrationOperation> operations)
        {
            foreach (var operation in operations)
            {
                if (operation is AlterDatabaseOperation database && database["MySql:CharSet"] is string databaseCharset)
                {
                    yield return new SqlOperation { Sql = $"ALTER DATABASE CHARACTER SET {databaseCharset};" };
                    continue;
                }
                if (operation is CreateIndexOperation { IsDescending: not null } index)
                {
                    var columns = index.Columns.Select((column, i) => Quote(column) +
                        (index.IsDescending.Length == 0 || index.IsDescending[i] ? " DESC" : ""));
                    yield return new SqlOperation
                    {
                        Sql = $"CREATE {(index.IsUnique ? "UNIQUE " : "")}INDEX {Quote(index.Name)} ON {Quote(index.Table)} ({string.Join(", ", columns)});"
                    };
                    continue;
                }
                if (operation is ColumnOperation column) PreserveColumnDefinition(column);
                if (operation is CreateTableOperation table)
                    foreach (var columnDefinition in table.Columns) PreserveColumnDefinition(columnDefinition);
                yield return operation;
                if (operation is CreateTableOperation created && created["MySql:CharSet"] is string tableCharset)
                    yield return new SqlOperation { Sql = $"ALTER TABLE {Quote(created.Name)} DEFAULT CHARACTER SET {tableCharset};" };
            }
        }

        private static void PreserveColumnDefinition(ColumnOperation column)
        {
            if (column["MySql:CharSet"] is string charset &&
                column.ColumnType != null && !column.ColumnType.Contains("CHARACTER SET"))
                column.ColumnType += " CHARACTER SET " + charset;
            if (column.Collation != null && column.ColumnType != null && !column.ColumnType.Contains("COLLATE"))
                column.ColumnType += " COLLATE " + column.Collation;
        }

        private static string Quote(string identifier) => "`" + identifier.Replace("`", "``") + "`";
    }
}
#pragma warning restore EF1001
