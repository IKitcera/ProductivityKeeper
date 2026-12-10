using System;
using System.Collections.Generic;

namespace ProductivityKeeperWeb.Domain.DTO
{
    /// <summary>a client-owned JSON blob with the time it was last changed on the client</summary>
    public class FocusBlobDto
    {
        public string Json { get; set; } = "null";
        public DateTime UpdatedAt { get; set; }
    }

    public class FocusStateDto
    {
        public FocusBlobDto Routine { get; set; }
        public FocusBlobDto Run { get; set; }
    }

    public class FocusEventDto
    {
        public Guid Id { get; set; }
        public string Type { get; set; }
        public DateTime At { get; set; }
        public string BlockId { get; set; }
        public string Label { get; set; }
        public int? TaskId { get; set; }
        public int Seconds { get; set; }
        public string Reason { get; set; }
        public string Device { get; set; }
    }

    public class FocusEventsUploadResultDto
    {
        /// <summary>ids the server now has (new or already stored) — the client can drop them from its outbox</summary>
        public List<Guid> Accepted { get; set; } = new();
    }

    public class FocusLabelStatDto
    {
        public string Label { get; set; }
        public int Seconds { get; set; }
        public int Snoozes { get; set; }
        public int SnoozedSeconds { get; set; }
    }

    public class FocusStatsDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public List<FocusLabelStatDto> ByLabel { get; set; } = new();
        public int TotalSeconds { get; set; }
        public int Snoozes { get; set; }
        public int Pauses { get; set; }
        public int Inserted { get; set; }
        public Dictionary<string, int> SnoozeReasons { get; set; } = new();
    }
}
