using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductivityKeeperWeb.Domain.DTO;
using ProductivityKeeperWeb.Services;

namespace ProductivityKeeperWeb.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class TrajectoryController : ControllerBase
    {
        private readonly TrajectoryService _service;

        public TrajectoryController(TrajectoryService service)
        {
            _service = service;
        }

        // GET: api/Trajectory  -> the current user's goals/habits blob
        [HttpGet]
        public async Task<ActionResult<TrajectoryStateDto>> Get()
        {
            return Ok(await _service.GetAsync());
        }

        // PUT: api/Trajectory  -> upsert the current user's goals/habits blob
        [HttpPut]
        public async Task<ActionResult<TrajectoryStateDto>> Save(TrajectoryStateDto dto)
        {
            return Ok(await _service.SaveAsync(dto));
        }
    }
}
