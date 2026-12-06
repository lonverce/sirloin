namespace Sirloin;

public abstract class SirloinAppService : ApplicationService
{
    protected virtual ISirloinAccountRepository AccountRepository => LazyServiceProvider.LazyGetRequiredService<ISirloinAccountRepository>();
    protected virtual ISirloinUserRepository UserRepository => LazyServiceProvider.LazyGetRequiredService<ISirloinUserRepository>();
    protected virtual ISirloinSessionRepository SessionRepository => LazyServiceProvider.LazyGetRequiredService<ISirloinSessionRepository>();
    
    protected SirloinAppService()
    {
        LocalizationResource = typeof(SirloinResource);
        ObjectMapperContext = typeof(SirloinApplicationModule);
    }
}
