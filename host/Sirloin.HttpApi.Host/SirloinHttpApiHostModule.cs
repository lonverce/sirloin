using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Sirloin.EntityFrameworkCore;
using StackExchange.Redis;
using Microsoft.OpenApi.Models;
using Sirloin.Infrastructures;
using Sirloin.Sessions;
using Volo.Abp;
using Volo.Abp.AspNetCore.Authentication.JwtBearer;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.Caching;
using Volo.Abp.Caching.StackExchangeRedis;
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

        context.Services.AddAbpSwaggerGen(options =>
        {
            options.UseAllOfForInheritance();
            options.UseOneOfForPolymorphism();
            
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
            
            options.SwaggerDoc("user-api", new OpenApiInfo { Title = "User API", Version = "v1" });
            options.SwaggerDoc("admin-api", new OpenApiInfo { Title = "Admin API", Version = "v1" });

            options.DocInclusionPredicate((docName, description) => 
            {
                if (docName == "user-api" && description.RelativePath?.StartsWith("user-api") == true)
                {
                    return true;
                }
                else if(docName == "admin-api" && description.RelativePath?.StartsWith("admin-api") == true)
                {
                    return true;
                }

                return false;
            });
            options.CustomSchemaIds(type => type.FullName);
            
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "输入 JWT Token（不需要加 'Bearer ' 前缀）",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });
            
            // 全局添加安全要求
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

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

        /*
         * # 生成私钥
           openssl genrsa -out private.pem 2048
           
           # 生成公钥
           openssl rsa -in private.pem -pubout -out public.pem
           
           openssl pkcs8 -topk8 -inform PEM -outform PEM -nocrypt -in private.pem -out private_pkcs8.pem
         */
        var publicKeyPem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "JwtRsa", "public.pem"));
        var privateKeyPem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "JwtRsa", "private_pkcs8.pem"));
        var rsa = RSA.Create();
        rsa.ImportFromPem(publicKeyPem.ToCharArray());
        var publicKey = new RsaSecurityKey(rsa);
        const string issuer = "https://identity.sirloin.work";
        const string audience = "api.sirloin";
        
        Configure<SessionJwtOptions>(options =>
        {
            options.PrivateKey = privateKeyPem;
            options.Issuer = issuer;
            options.Audience = audience;
        });
        
        context.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddAbpJwtBearer(options =>
            {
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
            });

        Configure<AbpDistributedCacheOptions>(options =>
        {
            options.KeyPrefix = "Sirloin:";
        });

        var dataProtectionBuilder = context.Services.AddDataProtection().SetApplicationName("Sirloin");
        if (!hostingEnvironment.IsDevelopment())
        {
            var redis = ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]!);
            dataProtectionBuilder.PersistKeysToStackExchangeRedis(redis, "Sirloin-Protection-Keys");
        }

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
        app.UseConfiguredEndpoints();
    }
}
