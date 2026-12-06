using Localization.Resources.AbpUi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sirloin.Localization;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Sirloin;

[DependsOn(
    typeof(SirloinApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule))]
public class SirloinHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddEndpointsApiExplorer();
        Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        context.Services.AddOptions<HttpJsonOptions>().Configure<IOptions<MvcJsonOptions>>((http, mvc) =>
        {
            // 复用 ABP 为原 Controller 配置的日期时间等转换器，保持既有 DTO 的 JSON 表示。
            var source = mvc.Value.JsonSerializerOptions;
            var target = http.SerializerOptions;
            target.Encoder = source.Encoder;
            target.PropertyNamingPolicy = source.PropertyNamingPolicy;
            target.PropertyNameCaseInsensitive = source.PropertyNameCaseInsensitive;
            target.NumberHandling = source.NumberHandling;
            target.DefaultIgnoreCondition = source.DefaultIgnoreCondition;
            target.RespectNullableAnnotations = true;
            foreach (var converter in source.Converters)
            {
                target.Converters.Add(converter);
            }
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<SirloinResource>()
                .AddBaseTypes(typeof(AbpUiResource));
        });
    }
}
