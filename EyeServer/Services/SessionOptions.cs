using System;

namespace EyeServer.Services
{
    public sealed class SessionOptions
    {
        public SessionOptions(TimeSpan sessionTtl, TimeSpan cleanupInterval)
        {
            SessionTtl = sessionTtl;
            CleanupInterval = cleanupInterval;
        }

        public TimeSpan SessionTtl { get; }
        public TimeSpan CleanupInterval { get; }
    }
}
