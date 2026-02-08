using System;

namespace EyeServer.Services
{
    public sealed class SystemSessionClock : ISessionClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
