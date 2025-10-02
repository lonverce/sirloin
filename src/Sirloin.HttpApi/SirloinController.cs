using Sirloin.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Sirloin;

public abstract class SirloinController : AbpControllerBase
{
    protected SirloinController()
    {
        LocalizationResource = typeof(SirloinResource);
    }
}
