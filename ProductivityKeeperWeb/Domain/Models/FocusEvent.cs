using System;

namespace ProductivityKeeperWeb.Domain.Models
{
    /// <summary>
    /// What happened while the focus timer ran. The id is generated on the client,
    /// so a batch re-sent after a connection drop is stored only once.
    /// </summary>
    public class FocusEvent
    {
        /// <summary>client-generated, makes uploads idempotent</summary>
        public Guid Id { get; set; }
        public int UnitId { get; set; }

        /// <summary>one of <see cref="FocusEventTypes"/></summary>
        public string Type { get; set; }

        /// <summary>when it happened, UTC, by the device's clock</summary>
        public DateTime At { get; set; }

        /// <summary>client id of the routine block (or of an inserted ad-hoc block)</summary>
        public string BlockId { get; set; }
        public string Label { get; set; }
        public int? TaskId { get; set; }

        /// <summary>Segment: seconds worked. Snooze: seconds added.</summary>
        public int Seconds { get; set; }

        /// <summary>optional, e.g. snooze reason: finish / meeting / none</summary>
        public string Reason { get; set; }

        /// <summary>web / windows, for debugging sync</summary>
        public string Device { get; set; }
    }

    public static class FocusEventTypes
    {
        /// <summary>time actually spent in a block, closed by pause / switch / stop</summary>
        public const string Segment = "segment";
        public const string Start = "start";
        public const string Pause = "pause";
        public const string Resume = "resume";
        public const string Snooze = "snooze";
        public const string Switch = "switch";
        public const string Skip = "skip";
        public const string Insert = "insert";
        public const string Stop = "stop";

        public static readonly string[] All =
            { Segment, Start, Pause, Resume, Snooze, Switch, Skip, Insert, Stop };
    }
}
