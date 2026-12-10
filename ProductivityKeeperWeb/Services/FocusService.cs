using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ProductivityKeeperWeb.Domain.DTO;
using ProductivityKeeperWeb.Domain.Interfaces;
using ProductivityKeeperWeb.Domain.Models;

namespace ProductivityKeeperWeb.Services
{
    public class FocusService
    {
        /// <summary>no single segment or snooze is longer than a day</summary>
        private const int MaxSeconds = 24 * 60 * 60;
        private const int MaxBatch = 500;

        private readonly IFocusRepository _repository;
        private readonly int _unitId;

        public FocusService(IFocusRepository repository, IAuthService authService)
        {
            _repository = repository;
            _unitId = authService.GetUnitId();
        }

        public async Task<FocusStateDto> GetAsync()
        {
            return ToDto(await _repository.GetAsync(_unitId));
        }

        public async Task<FocusStateDto> SaveRoutineAsync(FocusBlobDto dto)
        {
            var row = await _repository.SaveRoutineAsync(_unitId, JsonOrNull(dto?.Json), ClientTime(dto?.UpdatedAt));
            return ToDto(row);
        }

        public async Task<FocusStateDto> SaveRunAsync(FocusBlobDto dto)
        {
            var row = await _repository.SaveRunAsync(_unitId, JsonOrNull(dto?.Json), ClientTime(dto?.UpdatedAt));
            return ToDto(row);
        }

        public async Task<FocusEventsUploadResultDto> AddEventsAsync(IEnumerable<FocusEventDto> dtos)
        {
            var events = (dtos ?? Enumerable.Empty<FocusEventDto>())
                .Where(d => d != null && d.Id != Guid.Empty && FocusEventTypes.All.Contains(d.Type))
                .Take(MaxBatch)
                .Select(d => new FocusEvent
                {
                    Id = d.Id,
                    Type = d.Type,
                    At = ClientTime(d.At),
                    BlockId = Cut(d.BlockId, 64),
                    Label = Cut(d.Label, 200),
                    TaskId = d.TaskId,
                    Seconds = Math.Clamp(d.Seconds, 0, MaxSeconds),
                    Reason = Cut(d.Reason, 32),
                    Device = Cut(d.Device, 16)
                })
                .ToList();

            var accepted = await _repository.AddEventsAsync(_unitId, events);
            return new FocusEventsUploadResultDto { Accepted = accepted.ToList() };
        }

        public async Task<FocusStatsDto> GetStatsAsync(DateTime from, DateTime to)
        {
            var fromUtc = ToUtc(from);
            var toUtc = ToUtc(to);
            var events = await _repository.GetEventsAsync(_unitId, fromUtc, toUtc);

            var segments = events.Where(e => e.Type == FocusEventTypes.Segment).ToList();
            var snoozes = events.Where(e => e.Type == FocusEventTypes.Snooze).ToList();

            var labels = segments.Select(e => e.Label).Concat(snoozes.Select(e => e.Label))
                .Select(l => l ?? string.Empty)
                .Distinct();

            return new FocusStatsDto
            {
                From = fromUtc,
                To = toUtc,
                ByLabel = labels.Select(label => new FocusLabelStatDto
                    {
                        Label = label,
                        Seconds = segments.Where(e => (e.Label ?? string.Empty) == label).Sum(e => e.Seconds),
                        Snoozes = snoozes.Count(e => (e.Label ?? string.Empty) == label),
                        SnoozedSeconds = snoozes.Where(e => (e.Label ?? string.Empty) == label).Sum(e => e.Seconds)
                    })
                    .OrderByDescending(s => s.Seconds)
                    .ToList(),
                TotalSeconds = segments.Sum(e => e.Seconds),
                Snoozes = snoozes.Count,
                Pauses = events.Count(e => e.Type == FocusEventTypes.Pause),
                Inserted = events.Count(e => e.Type == FocusEventTypes.Insert),
                SnoozeReasons = snoozes
                    .GroupBy(e => string.IsNullOrEmpty(e.Reason) ? "none" : e.Reason)
                    .ToDictionary(g => g.Key, g => g.Count())
            };
        }

        private static FocusStateDto ToDto(FocusRoutine row)
        {
            return new FocusStateDto
            {
                Routine = new FocusBlobDto { Json = row?.RoutineJson ?? "null", UpdatedAt = row?.RoutineUpdatedAt ?? default },
                Run = new FocusBlobDto { Json = row?.RunJson ?? "null", UpdatedAt = row?.RunUpdatedAt ?? default }
            };
        }

        private static string JsonOrNull(string json) => string.IsNullOrWhiteSpace(json) ? "null" : json;

        private static string Cut(string s, int max) => s == null || s.Length <= max ? s : s[..max];

        private static DateTime ToUtc(DateTime t) =>
            t.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(t, DateTimeKind.Utc) : t.ToUniversalTime();

        /// <summary>a device clock running ahead must not win every later sync, so future times become now</summary>
        private static DateTime ClientTime(DateTime? t)
        {
            var now = DateTime.UtcNow;
            if (t == null || t.Value == default) return now;
            var utc = ToUtc(t.Value);
            return utc > now ? now : utc;
        }
    }
}
