using System;

namespace Sirloin.Accounts.Events;

public record SirloinAccountDisabledEvent(Guid AccountId);