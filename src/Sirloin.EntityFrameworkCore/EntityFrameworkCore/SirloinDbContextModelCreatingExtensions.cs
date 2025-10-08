using Microsoft.EntityFrameworkCore;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Sessions;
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
            b.HasIndex(q => q.CreationTime).IsDescending();
        });

        builder.Entity<SirloinUser>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "Users", SirloinDbProperties.DbSchema);

            b.ConfigureByConvention();
            b.HasIndex(q => q.DisplayName).IsUnique();
            b.HasIndex(q => q.SirloinAccountId).IsUnique();
            b.HasIndex(q => q.StaffAccount).IsUnique();
            b.HasIndex(q => q.CreationTime).IsDescending();
        });
        
        builder.Entity<SirloinSession>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "Sessions", SirloinDbProperties.DbSchema);

            b.ConfigureByConvention();
            b.HasIndex(q => q.SirloinAccountId);
            b.HasIndex(q => q.CreationTime).IsDescending();
        });
        
        builder.Entity<Arrangement>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "Arrangements", SirloinDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.HasMany(q => q.BaseItems)
                .WithOne()
                .HasForeignKey(q => q.ArrangementId);

            b.HasMany(q => q.MapItems)
                .WithOne()
                .HasForeignKey(q => q.ArrangementId);

            b.HasMany(q => q.OffItems)
                .WithOne()
                .HasForeignKey(q => q.ArrangementId);

            b.HasIndex(q => q.Disabled);
            
            b.HasIndex(q => q.SirloinUserId);
            
            b.HasIndex(q => new
            {
                q.SirloinUserId,
                q.StoreId
            }).IsUnique();
            
            b.HasIndex(q => q.CreationTime).IsDescending();
        });

        builder.Entity<BaseItem>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "ArrangementBaseItems", SirloinDbProperties.DbSchema);
            
            b.ConfigureByConvention();
        });
        
        builder.Entity<MapItem>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "ArrangementMapItems", SirloinDbProperties.DbSchema);
            
            b.ConfigureByConvention();
            
            b.HasOne(x => x.BaseItem)
                .WithMany()
                .HasForeignKey(q => q.BaseItemId);

            b.HasIndex(x => new
            {
                x.ArrangementId,
                x.Name
            }).IsUnique();
        });

        builder.Entity<OffItem>(b =>
        {
            b.ToTable(SirloinDbProperties.DbTablePrefix + "ArrangementOffItems", SirloinDbProperties.DbSchema);
            
            b.ConfigureByConvention();

            b.HasIndex(x => new
            {
                x.ArrangementId,
                x.Name
            }).IsUnique();
        });
    }
}
