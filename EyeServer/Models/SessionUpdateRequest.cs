using System.Collections.Generic;

namespace EyeServer.Models
{
    public sealed class SessionUpdateRequest
    {
        public List<BoundDto> Bounds { get; set; }
        public int? ClickTimeoutMs { get; set; }
        public int? ExitTimeoutMs { get; set; }
    }
}
