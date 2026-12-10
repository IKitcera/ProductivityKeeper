using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductivityKeeperWeb.Domain.DTO;
using ProductivityKeeperWeb.Services;

namespace ProductivityKeeperWeb.Controllers
{
    /// <summary>Focus (routine) timer: synced routine + live run, event log, daily stats.</summary>
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class FocusController : ControllerBase
    {
        private readonly FocusService _service;

        public FocusController(FocusService service)
        {
            _service = service;
        }

        // GET: api/Focus -> routine + run blobs
        [HttpGet]
        public async Task<ActionResult<FocusStateDto>> Get()
        {
            return Ok(await _service.GetAsync());
        }

        // PUT: api/Focus/routine -> last-writer-wins by updatedAt; returns what the server keeps
        [HttpPut("routine")]
        public async Task<ActionResult<FocusStateDto>> SaveRoutine(FocusBlobDto dto)
        {
            return Ok(await _service.SaveRoutineAsync(dto));
        }

        // PUT: api/Focus/run -> last-writer-wins by updatedAt; returns what the server keeps
        [HttpPut("run")]
        public async Task<ActionResult<FocusStateDto>> SaveRun(FocusBlobDto dto)
        {
            return Ok(await _service.SaveRunAsync(dto));
        }

        // POST: api/Focus/events -> idempotent batch upload from the client outbox
        [HttpPost("events")]
        public async Task<ActionResult<FocusEventsUploadResultDto>> AddEvents(List<FocusEventDto> events)
        {
            return Ok(await _service.AddEventsAsync(events));
        }

        // GET: api/Focus/stats?from=...&to=... -> the client passes its local day bounds
        [HttpGet("stats")]
        public async Task<ActionResult<FocusStatsDto>> Stats([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            if (to <= from || to - from > TimeSpan.FromDays(366))
            {
                return BadRequest("invalid range");
            }
            return Ok(await _service.GetStatsAsync(from, to));
        }
    }
}
