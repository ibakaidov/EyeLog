using System;

namespace EyeServer.Models
{
    public sealed class TrackUpdateDto
    {
        public Guid Uuid { get; set; }
        public string Event { get; set; }
        public int? Index { get; set; }
        public long? Clicks { get; set; }
        public long Timestamp { get; set; }
    }
}
