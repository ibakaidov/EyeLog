using System.Collections.Generic;

namespace EyeServer.Models
{
    public sealed class SessionCreateRequest
    {
        public string AppId { get; set; }
        public List<BoundDto> Bounds { get; set; } = new List<BoundDto>();
        public int? ClickTimeoutMs { get; set; }
        public int? ExitTimeoutMs { get; set; }
    }
}
