using System.Threading.Tasks;
using ProductivityKeeperWeb.Domain.DTO;
using ProductivityKeeperWeb.Domain.Interfaces;
using ProductivityKeeperWeb.Domain.Models;

namespace ProductivityKeeperWeb.Services
{
    public class TrajectoryService
    {
        private readonly ITrajectoryRepository _repository;
        private readonly int _unitId;

        public TrajectoryService(ITrajectoryRepository repository, IAuthService authService)
        {
            _repository = repository;
            _unitId = authService.GetUnitId();
        }

        public async Task<TrajectoryStateDto> GetAsync()
        {
            var state = await _repository.GetAsync(_unitId);
            return new TrajectoryStateDto
            {
                GoalsJson = state?.GoalsJson ?? "[]",
                HabitsJson = state?.HabitsJson ?? "[]",
                UpdatedAt = state?.UpdatedAt ?? default
            };
        }

        public async Task<TrajectoryStateDto> SaveAsync(TrajectoryStateDto dto)
        {
            var saved = await _repository.UpsertAsync(new TrajectoryState
            {
                UnitId = _unitId,
                GoalsJson = string.IsNullOrWhiteSpace(dto?.GoalsJson) ? "[]" : dto.GoalsJson,
                HabitsJson = string.IsNullOrWhiteSpace(dto?.HabitsJson) ? "[]" : dto.HabitsJson
            });

            return new TrajectoryStateDto
            {
                GoalsJson = saved.GoalsJson,
                HabitsJson = saved.HabitsJson,
                UpdatedAt = saved.UpdatedAt
            };
        }
    }
}
