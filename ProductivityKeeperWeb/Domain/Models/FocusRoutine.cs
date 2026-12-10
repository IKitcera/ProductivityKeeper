using System;

namespace ProductivityKeeperWeb.Domain.Models
{
    /// <summary>
    /// One row per unit for the focus (routine) timer. Like TrajectoryState, the
    /// client owns the JSON shapes: the routine (blocks, order, mode, quotas) and
    /// the live run (current block, timestamps, paused/snoozed). Each half carries
    /// its own timestamp so the web page and the Windows app can sync them
    /// separately with last-writer-wins after being offline.
    /// </summary>
    public class FocusRoutine
    {
        public int Id { get; set; }
        public int UnitId { get; set; }

        public string RoutineJson { get; set; } = "null";
        public DateTime RoutineUpdatedAt { get; set; }

        public string RunJson { get; set; } = "null";
        public DateTime RunUpdatedAt { get; set; }
    }
}
