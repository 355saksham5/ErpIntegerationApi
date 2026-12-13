using ErpIntegerationApi.Business;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    [Authorize]
    [Produces("application/json")]
    [ProducesErrorResponseType(typeof(ProblemDetails))]
    public sealed class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UserController> _logger;

        public UserController(IUserService userService, ILogger<UserController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves a user by mobile number.
        /// </summary>
        [HttpGet("{mobNo}")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<User?>> GetUserByMobileNumberAsync([FromRoute] string mobNo,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation("Fetching user by mobile number.");
            var user = await _userService.GetUserByMobNoAsync(mobNo, cancellationToken);

            if (user is null)
                return NotFound(new { message = "User not found." });

            return Ok(user);
        }

        /// <summary>
        /// Create a new user.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(User), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<User>> CreateNewUserAsync(
            [FromBody] UserRequestDto request, CancellationToken cancellationToken)
        {
            var user = await _userService.GetUserByMobNoAsync(request.MobNo, cancellationToken);

            if (user is not null)
                return Conflict(new { message = "User already exists." });

            user = await _userService.CreateUserAsync(request, cancellationToken);
            return Created($"/api/v1/user/{user.MobNo}", user);
        }

        /// <summary>
        /// Updates an existing user name.
        /// </summary>
        [HttpPatch("{mobNo}")]
        [ProducesResponseType( StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Update(string mobNo, string name,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation("Updating user name.");
            var user = await _userService.GetUserByMobNoAsync(mobNo, cancellationToken);

            if (user is null)
                return NotFound(new { message = "User not found." });

            var isSuccess = await _userService.UpdateUserAsync(mobNo, name, cancellationToken);

            if (isSuccess)
                return Ok();

            return Problem(
                title: "Internal Server Error",
                detail: "An unexpected error occurred while updating the user.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        /// <summary>
        /// Delete a user.
        /// </summary>
        [HttpDelete("{mobNo}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(
            string mobNo, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Deleting user.");
            var user = await _userService.GetUserByMobNoAsync(mobNo, cancellationToken);

            if (user is null)
                return NotFound(new { message = "User not found." });

            var isSuccess = await _userService.DeactivateUserAsync(mobNo, cancellationToken);

            if (!isSuccess)
                return Problem(
                    title: "Internal Server Error",
                    detail: "An unexpected error occurred while deleting the user.",
                    statusCode: StatusCodes.Status500InternalServerError);

            return NoContent();
        }
    }
}
