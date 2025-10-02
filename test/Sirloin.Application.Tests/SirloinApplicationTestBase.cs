using Volo.Abp.Modularity;

namespace Sirloin;

/* Inherit from this class for your application layer tests.
 * See SampleAppService_Tests for example.
 */
public abstract class SirloinApplicationTestBase<TStartupModule> : SirloinTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
