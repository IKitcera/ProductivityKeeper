using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProductivityKeeperWeb.Data;
using ProductivityKeeperWeb.Domain.Interfaces;
using ProductivityKeeperWeb.Domain.Models;

namespace ProductivityKeeperWeb.Services.Repositories
{
    public class FocusRepository : IFocusRepository
    {
        private readonly ApplicationContext _context;

        public FocusRepository(ApplicationContext context)
        {
            _context = context;
        }

        public Task<FocusRoutine> GetAsync(int unitId)
        {
            return _context.FocusRoutines.AsNoTracking()
                .FirstOrDefaultAsync(x => x.UnitId == unitId);
        }

        public Task<FocusRoutine> SaveRoutineAsync(int unitId, string json, DateTime updatedAt)
        {
            return UpsertAsync(unitId, row =>
            {
                if (row.RoutineUpdatedAt > updatedAt) return false;
                row.RoutineJson = json;
                row.RoutineUpdatedAt = updatedAt;
                return true;
            });
        }

        public Task<FocusRoutine> SaveRunAsync(int unitId, string json, DateTime updatedAt)
        {
            return UpsertAsync(unitId, row =>
            {
                if (row.RunUpdatedAt > updatedAt) return false;
                row.RunJson = json;
                row.RunUpdatedAt = updatedAt;
                return true;
            });
        }

        /// <param name="apply">changes the row; returns false when the stored data is newer and wins</param>
        private async Task<FocusRoutine> UpsertAsync(int unitId, Func<FocusRoutine, bool> apply)
        {
            var row = await _context.FocusRoutines.FirstOrDefaultAsync(x => x.UnitId == unitId);
            if (row == null)
            {
                row = new FocusRoutine { UnitId = unitId };
                _context.FocusRoutines.Add(row);
            }

            if (apply(row) || _context.Entry(row).State == EntityState.Added)
            {
                await _context.SaveChangesAsync();
            }
            return row;
        }

        public async Task<IReadOnlyList<Guid>> AddEventsAsync(int unitId, IReadOnlyList<FocusEvent> events)
        {
            if (events.Count == 0) return Array.Empty<Guid>();

            var ids = events.Select(e => e.Id).ToList();
            var existing = await _context.FocusEvents
                .Where(e => ids.Contains(e.Id))
                .Select(e => new { e.Id, e.UnitId })
                .ToListAsync();

            // an id taken by another unit is never accepted (nor overwritten)
            var foreign = existing.Where(e => e.UnitId != unitId).Select(e => e.Id).ToHashSet();
            var stored = existing.Where(e => e.UnitId == unitId).Select(e => e.Id).ToHashSet();

            var fresh = events
                .Where(e => !foreign.Contains(e.Id) && !stored.Contains(e.Id))
                .GroupBy(e => e.Id).Select(g => g.First())
                .ToList();

            foreach (var e in fresh)
            {
                e.UnitId = unitId;
                _context.FocusEvents.Add(e);
            }

            await AddSegmentsToTasksAsync(unitId, fresh);
            await _context.SaveChangesAsync();

            return stored.Concat(fresh.Select(e => e.Id)).ToList();
        }

        private async Task AddSegmentsToTasksAsync(int unitId, List<FocusEvent> fresh)
        {
            var perTask = fresh
                .Where(e => e.Type == FocusEventTypes.Segment && e.TaskId.HasValue && e.Seconds > 0)
                .GroupBy(e => e.TaskId.Value)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Seconds));
            if (perTask.Count == 0) return;

            var taskIds = perTask.Keys.ToList();
            // only tasks that sit in one of this unit's categories
            var tasks = await _context.Tasks
                .Where(t => taskIds.Contains(t.Id) &&
                            t.Subcategories.Any(s => s.Category.UnitId == unitId))
                .ToListAsync();

            foreach (var task in tasks)
            {
                task.ActualDurationSeconds += perTask[task.Id];
            }
        }

        public Task<List<FocusEvent>> GetEventsAsync(int unitId, DateTime fromUtc, DateTime toUtc)
        {
            return _context.FocusEvents.AsNoTracking()
                .Where(e => e.UnitId == unitId && e.At >= fromUtc && e.At < toUtc)
                .OrderBy(e => e.At)
                .ToListAsync();
        }
    }
}
