using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Sirloin.Endpoints;
using Sirloin.EntityFrameworkCore;
using Sirloin.Infrastructures;
using Sirloin.Middlewares;
using Sirloin.Sessions;
using Sirloin.Swagger;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Volo.Abp;
using Volo.Abp.AspNetCore.Authentication.JwtBearer;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.Caching;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.MySQL;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Swashbuckle;
using Volo.Abp.VirtualFileSystem;
using SessionOptions = Sirloin.Sessions.SessionOptions;

namespace Sirloin;

[DependsOn(
    typeof(SirloinApplicationModule),
    typeof(SirloinEntityFrameworkCoreModule),
    typeof(SirloinHttpApiModule),
    typeof(AbpAspNetCoreAuthenticationJwtBearerModule),
    typeof(AbpAutofacModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpEntityFrameworkCoreMySQLModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule)
    )]
public class SirloinHttpApiHostModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();
        var configuration = context.Services.GetConfiguration();

        Configure<AbpDbContextOptions>(options =>
        {
            options.UseMySQL();
        });
        
        Configure<AbpAuditingOptions>(options =>
        {
            options.IsEnabled = false;
        });

        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = false;
        });

        ConfigureVirtualFileSystem(hostingEnvironment);

        context.Services.AddAbpSwaggerGen(SetupSwagger);

        ConfigureLocalization();

        string issuer = configuration["Auth:Issuer"] ?? throw new InvalidOperationException("未配置Auth:Issuer");
        string audience = configuration["Auth:Audience"] ?? throw new InvalidOperationException("未配置Auth:Audience");
        
        Configure<SessionJwtOptions>(options =>
        {
            if (!File.Exists(ConfigPaths.JwtPrivateKeyPath))
            {
                throw new InvalidOperationException($"私钥文件不存在: {ConfigPaths.JwtPrivateKeyPath}");
            }

            var privateKeyPem = File.ReadAllText(ConfigPaths.JwtPrivateKeyPath);
            options.PrivateKey = privateKeyPem;
            options.Issuer = issuer;
            options.Audience = audience;
        });
        
        context.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddAbpJwtBearer(options =>
            {
                if (!File.Exists(ConfigPaths.JwtPublicKeyPath))
                {
                    throw new InvalidOperationException($"公钥文件不存在: {ConfigPaths.JwtPublicKeyPath}");
                }

                var publicKeyPem = File.ReadAllText(ConfigPaths.JwtPublicKeyPath);
                var rsa = RSA.Create();
                rsa.ImportFromPem(publicKeyPem.ToCharArray());
                var publicKey = new RsaSecurityKey(rsa);

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,

                    ValidateAudience = true,
                    ValidAudience = audience,

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = publicKey
                };
            })
            .AddScheme<AuthenticationSchemeOptions, LocalAdminAuthHandler>("LocalAdmin", options => { }); ;

        Configure<AbpDistributedCacheOptions>(options =>
        {
            options.KeyPrefix = "Sirloin:";
        });

        ConfigureRedis(context, configuration);

        Configure<AbpDistributedLockOptions>(options =>
        {
            options.KeyPrefix = "Sirloin";
        });

        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder
                    .WithOrigins(
                        configuration["App:CorsOrigins"]?
                            .Split(",", StringSplitOptions.RemoveEmptyEntries)
                            .Select(o => o.RemovePostFix("/"))
                            .ToArray() ?? []
                    )
                    .WithAbpExposedHeaders()
                    .SetIsOriginAllowedToAllowWildcardSubdomains()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });
        context.Services.AddSingleton<ISessionVerifyCodeGenerator, VerifyCodeGenerator>();
        context.Services.AddSingleton<ISessionVerifyCodeSender, VerifyCodeEmailSender>();
        context.Services.AddSingleton<ISessionJwtBuilder, SessionJwtBuilder>();
        
        Configure<EmailSenderOptions>(options => configuration.Bind("EmailSender", options));
        Configure<AdminSessionOptions>(options => configuration.Bind("Admin", options));
        Configure<SessionOptions>(options => configuration.Bind("Session", options));
    }

    protected virtual void ConfigureRedis(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var dataProtectionBuilder = context.Services.AddDataProtection().SetApplicationName("Sirloin");
        var redis = ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]!);
        dataProtectionBuilder.PersistKeysToStackExchangeRedis(redis, "Sirloin-Protection-Keys");
        context.Services.AddSingleton<IDistributedLockProvider>(sp =>
            new RedisDistributedSynchronizationProvider(redis.GetDatabase()));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        app.UseHsts();
        app.UseCorrelationId();
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication();
        app.UseAbpRequestLocalization(options =>
        {
            options.SetDefaultCulture("zh-Hans");
        });
        app.UseAuthorization();
        app.UseSirloinApiCompatibility();
        if (env.IsDevelopment())
        {
            app.UseSwagger(options =>
            {
                options.RouteTemplate = "swagger/{documentName}/swagger.json";
            });
            app.UseAbpSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/user-api/swagger.json", "User API v1");
                options.SwaggerEndpoint("/swagger/admin-api/swagger.json", "Admin API v1");
            });
        }
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapSirloinApi();
            endpoints.MapSirloinHost();
        });
    }

    private void ConfigureLocalization()
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("ar", "ar", "العربية"));
            options.Languages.Add(new LanguageInfo("cs", "cs", "Čeština"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("en-GB", "en-GB", "English (UK)"));
            options.Languages.Add(new LanguageInfo("fi", "fi", "Finnish"));
            options.Languages.Add(new LanguageInfo("fr", "fr", "Français"));
            options.Languages.Add(new LanguageInfo("hi", "hi", "Hindi"));
            options.Languages.Add(new LanguageInfo("is", "is", "Icelandic"));
            options.Languages.Add(new LanguageInfo("it", "it", "Italiano"));
            options.Languages.Add(new LanguageInfo("hu", "hu", "Magyar"));
            options.Languages.Add(new LanguageInfo("pt-BR", "pt-BR", "Português"));
            options.Languages.Add(new LanguageInfo("ro-RO", "ro-RO", "Română"));
            options.Languages.Add(new LanguageInfo("ru", "ru", "Русский"));
            options.Languages.Add(new LanguageInfo("sk", "sk", "Slovak"));
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("zh-Hans", "zh-Hans", "简体中文"));
            options.Languages.Add(new LanguageInfo("zh-Hant", "zh-Hant", "繁體中文"));
            options.Languages.Add(new LanguageInfo("de-DE", "de-DE", "Deutsch"));
            options.Languages.Add(new LanguageInfo("es", "es", "Español"));
            options.Languages.Add(new LanguageInfo("el", "el", "Ελληνικά"));
        });
    }

    private void ConfigureVirtualFileSystem(IWebHostEnvironment hostingEnvironment)
    {
        if (hostingEnvironment.IsDevelopment())
        {
            Configure<AbpVirtualFileSystemOptions>(options =>
            {
                options.FileSets.ReplaceEmbeddedByPhysical<SirloinDomainSharedModule>(Path.Combine(hostingEnvironment.ContentRootPath, string.Format("..{0}..{0}src{0}Sirloin.Domain.Shared", Path.DirectorySeparatorChar)));
                options.FileSets.ReplaceEmbeddedByPhysical<SirloinDomainModule>(Path.Combine(hostingEnvironment.ContentRootPath, string.Format("..{0}..{0}src{0}Sirloin.Domain", Path.DirectorySeparatorChar)));
                options.FileSets.ReplaceEmbeddedByPhysical<SirloinApplicationContractsModule>(Path.Combine(hostingEnvironment.ContentRootPath, string.Format("..{0}..{0}src{0}Sirloin.Application.Contracts", Path.DirectorySeparatorChar)));
                options.FileSets.ReplaceEmbeddedByPhysical<SirloinApplicationModule>(Path.Combine(hostingEnvironment.ContentRootPath, string.Format("..{0}..{0}src{0}Sirloin.Application", Path.DirectorySeparatorChar)));
            });
        }
    }

    private void SetupSwagger(SwaggerGenOptions options)
    {
        options.IncludeXmlComments(typeof(SirloinHttpApiModule).Assembly);
        options.IncludeXmlComments(typeof(SirloinApplicationContractsModule).Assembly);
        options.UseAllOfForInheritance();
        options.UseOneOfForPolymorphism();
        options.UseAllOfToExtendReferenceSchemas();
        options.SchemaFilter<BusinessSchemaDocumentationFilter>();
        options.OperationFilter<BusinessOperationDocumentationFilter>();

        options.SelectDiscriminatorNameUsing(type =>
        {
            var baseType = JsonPolymorphicHelper.GetBaseType(type, out var attr);
            if (baseType != null)
            {
                return attr!.TypeDiscriminatorPropertyName ?? "$type";
            }

            return null;
        });

        options.SelectDiscriminatorValueUsing(type =>
        {
            var baseType = JsonPolymorphicHelper.GetBaseType(type, out _);
            return baseType?.GetCustomAttributes<JsonDerivedTypeAttribute>(false)
                .FirstOrDefault(attr => attr.DerivedType == type)
                ?.TypeDiscriminator?.ToString();
        });

        options.SwaggerDoc("user-api", new OpenApiInfo
        {
            Title = "User API",
            Version = "v1",
            Description = BusinessApiWorkflows.User
        });
        options.SwaggerDoc("admin-api", new OpenApiInfo
        {
            Title = "Admin API",
            Version = "v1",
            Description = BusinessApiWorkflows.Admin
        });

        options.DocInclusionPredicate((docName, description) =>
        {
            if (docName == "user-api" && description.RelativePath?.StartsWith("user-api") == true)
            {
                return true;
            }
            else if (docName == "admin-api" && description.RelativePath?.StartsWith("admin-api") == true)
            {
                return true;
            }

            return false;
        });
        options.CustomSchemaIds(type => type.FullName);

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "HTTP 请求头使用 Authorization: Bearer <JWT>。Swagger UI 授权框仅输入 JWT 原文。",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });

        // 全局添加安全要求
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference("Bearer", document),
                    []
                }
            });
    }
}
