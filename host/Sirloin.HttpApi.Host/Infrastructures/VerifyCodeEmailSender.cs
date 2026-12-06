using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Sirloin.Sessions;
using Volo.Abp;

namespace Sirloin.Infrastructures;

public class VerifyCodeEmailSender(
    IOptions<EmailSenderOptions> options, 
    IAbpHostEnvironment environment, 
    ILogger<VerifyCodeEmailSender> logger) : ISessionVerifyCodeSender
{
    public async ValueTask SendVerifyCodeByEmailAsync(string code, string emailAddress,int validIntervalMinutes, CancellationToken cancellationToken = default)
    {
        if (environment.IsDevelopment())
        {
            logger.LogInformation("向{Email}发送登陆验证码：{Code}, {Minutes}内有效",
                emailAddress, code, validIntervalMinutes);
            
            return;
        }
        
        try
        {
            using var smtpClient = new SmtpClient();
            var opt = options.Value;
        
            await smtpClient.ConnectAsync(opt.SmtpHost, opt.SmtpPort, opt.EnableSsl, cancellationToken);
            await smtpClient.AuthenticateAsync(opt.SmtpUsername,opt.SmtpPassword, cancellationToken);
            var sender = new MailboxAddress(opt.SenderName, opt.SmtpUsername);
            
            await smtpClient.SendAsync(new MimeMessage()
            {
                Subject = $"您的登录验证码 - {code}",
                Body = new TextPart("plain")
                {
                    Text = 
                        $@"你好 !

你的登录验证码为：{code}，此验证码用于登录时验证你的邮箱，{validIntervalMinutes}分钟内有效。

如果你未执行登录操作，请忽略这封邮件。

—— 发送自【{opt.SenderName}】
"
                },
                From =
                {
                    sender
                },
                To =
                {
                    new MailboxAddress(emailAddress, emailAddress),
                },
                Sender = sender
            }, cancellationToken);
        
            await smtpClient.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception e)
        {
            throw new BusinessException(SirloinErrorCodes.SendEmailVerifyFailed, innerException: e)
                .WithData("EmailAddress", emailAddress);
        }
    }
}