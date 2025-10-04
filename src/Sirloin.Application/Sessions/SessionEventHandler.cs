using System;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Sirloin.Sessions.Events;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Sirloin.Sessions;

[UsedImplicitly]
public class SessionEventHandler(ISessionVerifyCodeSender codeSender, ILogger<SessionEventHandler> logger) 
    : ITransientDependency, ILocalEventHandler<SirloinSessionVerifyingByEmailEvent>
{
    async Task ILocalEventHandler<SirloinSessionVerifyingByEmailEvent>.HandleEventAsync(
        SirloinSessionVerifyingByEmailEvent eventData
        )
    {
        var email = eventData.EmailAddress;
        await codeSender.SendVerifyCodeByEmailAsync(eventData.VerifyCode, email, eventData.ValidInternalMinutes);
        logger.LogInformation("已向{EmailAddress}发送登录验证码", email);
    }
}