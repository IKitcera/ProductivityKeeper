using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProductivityKeeperWeb.Data;
using ProductivityKeeperWeb.Domain.Interfaces;
using ProductivityKeeperWeb.Domain.Models.TaskRelated;

namespace ProductivityKeeperWeb.Services
{
    /// <summary>
    /// Runs across every unit — Hangfire invokes these outside any HTTP
    /// request, so there is no signed-in user / unit id to scope to.
    /// </summary>
    public class TaskSchedulingService : ITaskSchedulingService
    {
        private readonly ApplicationContext _context;

        public TaskSchedulingService(ApplicationContext context)
        {
            _context = context;
        }

        public async Task PromoteTomorrowTasksToTodayAsync()
        {
            var categories = await _context.Categories
                .Include(c => c.Subcategories)
                .ToListAsync();

            foreach (var category in categories)
            {
                var today = category.Subcategories.FirstOrDefault(IsNamed("today"));
                var tomorrow = category.Subcategories.FirstOrDefault(IsNamed("tomorrow"));
                if (today == null || tomorrow == null || today.Id == tomorrow.Id)
                    continue;

                var tomorrowLinks = await _context.SubcategoriesTasks
                    .Where(link => link.SubcategoryId == tomorrow.Id)
                    .ToListAsync();

                foreach (var link in tomorrowLinks)
                {
                    var alreadyInToday = await _context.SubcategoriesTasks.AnyAsync(
                        l => l.SubcategoryId == today.Id && l.TaskItemId == link.TaskItemId);

                    // SubcategoryId is part of SubcategoryTask's composite key, so it can't be
                    // reassigned on the tracked row in place — drop the Tomorrow link and, unless
                    // it's already in Today too, add a fresh Today link instead.
                    _context.SubcategoriesTasks.Remove(link);

                    if (!alreadyInToday)
                    {
                        _context.SubcategoriesTasks.Add(new SubcategoryTask
                        {
                            SubcategoryId = today.Id,
                            TaskItemId = link.TaskItemId
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task ResetElapsedHabitsAsync()
        {
            var now = DateTime.Now;

            var dueTasks = await _context.Tasks
                .Where(t => t.IsRepeatable
                    && t.IsChecked
                    && t.DoneDate != null
                    && t.HabbitIntervalInHours != null
                    && (t.TimesToRepeat == null || t.TimesToRepeat > 0))
                .ToListAsync();

            foreach (var task in dueTasks)
            {
                var elapsedHours = (now - task.DoneDate.Value).TotalHours;
                if (elapsedHours < task.HabbitIntervalInHours.Value)
                    continue;

                task.IsChecked = false;
                task.DoneDate = null;
            }

            await _context.SaveChangesAsync();
        }

        private static Func<Domain.Models.TaskRelated.Subcategory, bool> IsNamed(string name) =>
            s => s.Name != null && s.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase);
    }
}
