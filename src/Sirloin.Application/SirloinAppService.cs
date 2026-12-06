namespace Sirloin;

public abstract class SirloinAppService : ApplicationService
{
    protected virtual ISirloinAccountRepository AccountRepository => LazyServiceProvider.LazyGetRequiredService<ISirloinAccountRepository>();
    protected virtual ISirloinUserRepository UserRepository => LazyServiceProvider.LazyGetRequiredService<ISirloinUserRepository>();
    protected virtual ISirloinSessionRepository SessionRepository => LazyServiceProvider.LazyGetRequiredService<ISirloinSessionRepository>();

    // 事务内通过仓储读取本事务的修改，避免读取旧缓存或把未提交的数据回填到共享缓存。
    protected bool HasTransactionalUnitOfWork => UnitOfWorkManager.Current?.Options.IsTransactional == true;
    
    protected SirloinAppService()
    {
        LocalizationResource = typeof(SirloinResource);
        ObjectMapperContext = typeof(SirloinApplicationModule);
    }
}
