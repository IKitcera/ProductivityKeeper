using System;

namespace ProductivityKeeperWeb.Domain.DTO
{
    public class TrajectoryStateDto
    {
        public string GoalsJson { get; set; } = "[]";
        public string HabitsJson { get; set; } = "[]";
        public DateTime UpdatedAt { get; set; }
    }
}
