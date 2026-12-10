using System;

namespace ProductivityKeeperWeb.Domain.Models
{
    /// <summary>
    /// One row per unit — the whole Trajectory tracker serialised as JSON so the
    /// client keeps ownership of its shape. Lets goals/habits sync across devices.
    /// </summary>
    public class TrajectoryState
    {
        public int Id { get; set; }
        public int UnitId { get; set; }
        public string GoalsJson { get; set; } = "[]";
        public string HabitsJson { get; set; } = "[]";
        public DateTime UpdatedAt { get; set; }
    }
}
