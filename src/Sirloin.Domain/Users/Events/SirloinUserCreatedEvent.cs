using System;

namespace Sirloin.Users.Events;

public record SirloinUserCreatedEvent(Guid UserId, string StaffAccount);