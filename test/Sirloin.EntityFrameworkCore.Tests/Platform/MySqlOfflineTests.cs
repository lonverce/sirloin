using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Sirloin.EntityFrameworkCore;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Sirloin.Platform;

public class MySqlOfflineTests
{
    [Fact]
    public void Full_historical_migration_chain_generates_SQL_without_connecting()
    {
        using var db = new SirloinHttpApiHostMigrationsDbContextFactory().CreateDbContext(
            ["--ConnectionStrings:Sirloin", "Server=127.0.0.1;Port=1;Database=offline;User=offline;Password=offline"]);
        db.Database.ProviderName.ShouldBe("MySql.EntityFrameworkCore");
        var migrations = db.Database.GetMigrations().ToArray();
        migrations.Length.ShouldBe(5);
        var sql = db.GetService<IMigrator>().GenerateScript();
        foreach (var migration in migrations) sql.ShouldContain(migration);
        sql.ShouldContain("CREATE TABLE `SirloinAccounts`");
        sql.ShouldContain("CREATE TABLE `SirloinArrangements`");
        sql.ShouldNotContain("DROP TABLE");
        sql.ShouldContain("ALTER DATABASE CHARACTER SET utf8mb4");
        sql.ShouldContain("`Name` varchar(50) CHARACTER SET utf8mb4");
        sql.ShouldContain("`Id` char(36) COLLATE ascii_general_ci");
        sql.ShouldContain("(`CreationTime` DESC)");
        sql.ShouldContain("ALTER TABLE `SirloinAccounts` DEFAULT CHARACTER SET utf8mb4");
    }

    [Fact]
    public void Provider_switch_does_not_introduce_schema_changes_beyond_existing_ExternalId_nullability_drift()
    {
        using var db = new SirloinHttpApiHostMigrationsDbContextFactory().CreateDbContext(
            ["--ConnectionStrings:Sirloin", "Server=127.0.0.1;Port=1;Database=offline;User=offline;Password=offline"]);
        var snapshot = db.GetService<IMigrationsAssembly>().ModelSnapshot!;
        var previous = db.GetService<IModelRuntimeInitializer>().Initialize(snapshot.Model, designTime: true);
        var current = db.GetService<IDesignTimeModel>().Model;
        var changes = db.GetService<IMigrationsModelDiffer>().GetDifferences(previous.GetRelationalModel(), current.GetRelationalModel());
        // The original snapshot marks ExternalId nullable, while the existing domain
        // property is a required string. This predates the platform upgrade.
        var change = changes.ShouldHaveSingleItem().ShouldBeOfType<AlterColumnOperation>();
        change.Table.ShouldBe("SirloinArrangementBaseItems");
        change.Name.ShouldBe("ExternalId");
        change.ColumnType.ShouldBe("varchar(50)");
        change.OldColumn.IsNullable.ShouldBeTrue();
        change.IsNullable.ShouldBeFalse();
    }
}
