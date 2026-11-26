using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly ILogger<AuthController> _logger;

        public AuthController(ILogger<AuthController> logger)
        {
            _logger = logger;
        }

        [HttpGet()]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IEnumerable<object> Get()
        {
            return new List<object>
            {
                new { Id = 1, Name = "John Doe" },
                new { Id = 2, Name = "Jane Smith" }
            };
        }
    }
}
