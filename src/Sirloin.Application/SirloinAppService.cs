using Sirloin.Localization;
using Volo.Abp.Application.Services;

namespace Sirloin;

public abstract class SirloinAppService : ApplicationService
{
    protected SirloinAppService()
    {
        LocalizationResource = typeof(SirloinResource);
        ObjectMapperContext = typeof(SirloinApplicationModule);
    }
}
