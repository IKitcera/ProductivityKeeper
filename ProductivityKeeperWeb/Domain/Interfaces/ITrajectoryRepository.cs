using System.Threading.Tasks;
using ProductivityKeeperWeb.Domain.Models;

namespace ProductivityKeeperWeb.Domain.Interfaces
{
    public interface ITrajectoryRepository
    {
        Task<TrajectoryState> GetAsync(int unitId);
        Task<TrajectoryState> UpsertAsync(TrajectoryState state);
    }
}
