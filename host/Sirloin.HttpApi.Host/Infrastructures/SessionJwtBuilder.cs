using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sirloin.Sessions;
using Sirloin.Users;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Volo.Abp.Security.Claims;

namespace Sirloin.Infrastructures;

public class SessionJwtBuilder : ISessionJwtBuilder
{
    private readonly SigningCredentials _signingCredentials;
    private readonly JwtSecurityTokenHandler _jwtSecurityTokenHandler = new();
    private readonly string _issuer;
    private readonly string _audience;
    
    public SessionJwtBuilder(IOptions<SessionJwtOptions> options)
    {
        var privateKeyRsa = RSA.Create();
        var opt = options.Value;
        privateKeyRsa.ImportFromPem(opt.PrivateKey.ToCharArray());
        var privateSecurityKey = new RsaSecurityKey(privateKeyRsa);
        _signingCredentials = new SigningCredentials(privateSecurityKey, SecurityAlgorithms.RsaSha256);
        _audience = opt.Audience;
        _issuer = opt.Issuer;
    }
    
    public string CreateJwtForUser(SirloinSession session, SirloinUser user)
    {
        var createdAt = new DateTimeOffset(session.VerifyTime!.Value);
        
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString("D")),
            new Claim("account_id", session.SirloinAccountId.ToString("D")),
            new Claim(AbpClaimTypes.UserName, user.DisplayName),
            // Session ID
            new Claim(AbpClaimTypes.SessionId, session.Id.ToString()),
            // JWT ID
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            // 授权时间
            new Claim(JwtRegisteredClaimNames.AuthTime, createdAt.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64), 
            // 签发时间
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(AbpClaimTypes.Role, SirloinSessionConst.UserRole),
        };
    
        // 4. 定义 Token 描述信息
        var tokenDescriptor = new JwtSecurityToken(
            issuer: _issuer,        // 发行方
            audience: _audience,   // 接收方
            claims: claims,
            expires: session.ExpirationTime, // 过期时间
            signingCredentials: _signingCredentials
        );

        // 5. 生成 Token
        return _jwtSecurityTokenHandler.WriteToken(tokenDescriptor);
    }

    public string CreateJwtForAdmin(SirloinSession session)
    {
        var createdAt = new DateTimeOffset(session.VerifyTime!.Value);
        
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, Guid.Empty.ToString("D")),
            new Claim("account_id", session.SirloinAccountId.ToString("D")),
            // Session ID
            new Claim(AbpClaimTypes.SessionId, session.Id.ToString()),
            // JWT ID
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            // 授权时间
            new Claim(JwtRegisteredClaimNames.AuthTime, createdAt.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64), 
            // 签发时间
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(AbpClaimTypes.Role, SirloinSessionConst.AdminRole),
        };
    
        // 4. 定义 Token 描述信息
        var tokenDescriptor = new JwtSecurityToken(
            issuer: _issuer,        // 发行方
            audience: _audience,   // 接收方
            claims: claims,
            expires: session.ExpirationTime, // 过期时间
            signingCredentials: _signingCredentials
        );

        // 5. 生成 Token
        return _jwtSecurityTokenHandler.WriteToken(tokenDescriptor);
    }

    public ClaimsIdentity CreateForLocalAdmin()
    {
        var createdAt = DateTimeOffset.Now;

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.Empty.ToString("D")),
            new Claim(ClaimTypes.Name, "LocalAdmin"),
            new Claim(ClaimTypes.Role, SirloinSessionConst.AdminRole),
        };

        return new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme, ClaimTypes.NameIdentifier, ClaimTypes.Role);
    }
}