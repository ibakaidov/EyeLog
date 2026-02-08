using System;

namespace EyeServer.Services
{
    public interface ISessionClock
    {
        DateTimeOffset UtcNow { get; }
    }
}
