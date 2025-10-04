using System;

namespace Sirloin.Sessions.Events;

public record SirloinSessionVerifyingByEmailEvent(Guid SessionId, string EmailAddress, string VerifyCode, int ValidInternalMinutes);