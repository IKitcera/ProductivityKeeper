using System.Threading.Tasks;

namespace ProductivityKeeperWeb.Domain.Interfaces
{
    /// <summary>
    /// Time-driven task maintenance that no single user request can trigger —
    /// runs on Hangfire's own schedule instead, across every unit.
    /// </summary>
    public interface ITaskSchedulingService
    {
        /// <summary>
        /// Once a day: whatever sits in a "Tomorrow" subcategory moves into the
        /// sibling "Today" subcategory of the same category, so tasks planned
        /// for tomorrow actually become today's tasks once the day turns over.
        /// Matched by subcategory name (case-insensitive), same convention the
        /// client already uses when defaulting a task's deadline.
        /// </summary>
        Task PromoteTomorrowTasksToTodayAsync();

        /// <summary>
        /// Runs hourly: a repeatable task that was checked off and carries a
        /// HabbitIntervalInHours gets automatically un-checked once that many
        /// hours have passed since it was done, so the next repetition becomes
        /// due on its own instead of staying checked forever. A task whose
        /// TimesToRepeat has already reached 0 is left alone — that cycle is
        /// finished until the user resets it explicitly.
        /// </summary>
        Task ResetElapsedHabitsAsync();
    }
}
