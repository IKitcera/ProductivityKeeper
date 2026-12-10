using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductivityKeeperWeb.Domain.Models;

namespace ProductivityKeeperWeb.Domain.Interfaces
{
    public interface IFocusRepository
    {
        Task<FocusRoutine> GetAsync(int unitId);

        /// <summary>stores the routine blob unless the stored one is newer; returns what is stored now</summary>
        Task<FocusRoutine> SaveRoutineAsync(int unitId, string json, DateTime updatedAt);

        /// <summary>stores the run blob unless the stored one is newer; returns what is stored now</summary>
        Task<FocusRoutine> SaveRunAsync(int unitId, string json, DateTime updatedAt);

        /// <summary>
        /// Inserts the events not stored yet. A new segment bound to a task of this
        /// unit adds its seconds to the task's actual duration, in the same save.
        /// Returns the ids the server now holds.
        /// </summary>
        Task<IReadOnlyList<Guid>> AddEventsAsync(int unitId, IReadOnlyList<FocusEvent> events);

        Task<List<FocusEvent>> GetEventsAsync(int unitId, DateTime fromUtc, DateTime toUtc);
    }
}
