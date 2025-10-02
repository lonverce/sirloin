using Microsoft.EntityFrameworkCore;
using Sirloin.Accounts;
using Sirloin.Users;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sirloin.EntityFrameworkCore;

public static class SirloinDbContextModelCreatingExtensions
{
    public static void ConfigureSirloin(
        this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<SirloinAccount>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "Accounts", SirloinDbProperties.DbSchema);

            b.ConfigureByConvention();

            //Indexes
            b.HasIndex(q => q.Name).IsUnique();
            b.HasIndex(q => q.EmailAddress).IsUnique();
        });

        builder.Entity<SirloinUser>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "Users", SirloinDbProperties.DbSchema);

            b.ConfigureByConvention();
            b.HasIndex(q => q.DisplayName).IsUnique();
            b.HasIndex(q => q.SirloinAccountId).IsUnique();
            b.HasIndex(q => q.StaffAccount).IsUnique();
        });
    }
}
