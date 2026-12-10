using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProductivityKeeperWeb.Data;
using ProductivityKeeperWeb.Domain.Interfaces;
using ProductivityKeeperWeb.Domain.Models;

namespace ProductivityKeeperWeb.Services.Repositories
{
    public class TrajectoryRepository : ITrajectoryRepository
    {
        private readonly ApplicationContext _context;

        public TrajectoryRepository(ApplicationContext context)
        {
            _context = context;
        }

        public Task<TrajectoryState> GetAsync(int unitId)
        {
            return _context.TrajectoryStates.AsNoTracking()
                .FirstOrDefaultAsync(x => x.UnitId == unitId);
        }

        public async Task<TrajectoryState> UpsertAsync(TrajectoryState state)
        {
            var existing = await _context.TrajectoryStates
                .FirstOrDefaultAsync(x => x.UnitId == state.UnitId);

            if (existing == null)
            {
                state.UpdatedAt = DateTime.UtcNow;
                _context.TrajectoryStates.Add(state);
                await _context.SaveChangesAsync();
                return state;
            }

            existing.GoalsJson = state.GoalsJson;
            existing.HabitsJson = state.HabitsJson;
            existing.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return existing;
        }
    }
}
