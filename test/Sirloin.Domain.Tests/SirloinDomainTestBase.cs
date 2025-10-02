using Volo.Abp.Modularity;

namespace Sirloin;

/* Inherit from this class for your domain layer tests.
 * See SampleManager_Tests for example.
 */
public abstract class SirloinDomainTestBase<TStartupModule> : SirloinTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
