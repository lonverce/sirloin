using System;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Core;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Users;

namespace Sirloin.EntityFrameworkCore;

[ConnectionStringName(SirloinDbProperties.ConnectionStringName)]
public class SirloinDbContext : AbpDbContext<SirloinDbContext>, ISirloinDbContext
{
    public DbSet<SirloinAccount> Accounts { get; set; }
    
    public DbSet<SirloinUser> Users { get; set; }
    
    public DbSet<SirloinSession> Sessions { get; set; }
    
    public DbSet<Arrangement> Arrangements { get; set; }

    protected virtual bool IsUserResourceFilterEnabled => DataFilter?.IsEnabled<IIsSirloinUserResource>() ?? false;

    protected virtual Guid CurrentUserId => LazyServiceProvider.LazyGetRequiredService<ICurrentUser>().Id ?? Guid.Empty;

    public SirloinDbContext(DbContextOptions<SirloinDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSirloin();
    }
    
    protected override bool ShouldFilterEntity<TEntity>(IMutableEntityType entityType)
    {
        if (typeof(IIsSirloinUserResource).IsAssignableFrom(typeof(TEntity)))
        {
            return true;
        }

        return base.ShouldFilterEntity<TEntity>(entityType);
    }

    protected override Expression<Func<TEntity, bool>>? CreateFilterExpression<TEntity>(ModelBuilder modelBuilder, EntityTypeBuilder<TEntity> entityTypeBuilder)
    {
        var expression = base.CreateFilterExpression(modelBuilder, entityTypeBuilder);

        if (!typeof(IIsSirloinUserResource).IsAssignableFrom(typeof(TEntity)))
        {
            return expression;
        }

        Expression<Func<TEntity, bool>> isUserResourceFilter =
            e => !IsUserResourceFilterEnabled || EF.Property<Guid>(e, nameof(IIsSirloinUserResource.SirloinUserId)) == CurrentUserId;
        
        expression = expression == null 
            ? isUserResourceFilter 
            : QueryFilterExpressionHelper.CombineExpressions(expression, isUserResourceFilter);
        return expression;
    }
}
