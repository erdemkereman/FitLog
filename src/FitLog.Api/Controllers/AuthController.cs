using FitLog.Api.Dtos.Auth;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace FitLog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;

    public AuthController(
        IAuthService authService,
        ICurrentUserService currentUserService)
    {
        _authService = authService;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Registers a new user.
    /// </summary>
    /// <remarks>
    /// Authentication is not required.
    /// Limited to 3 requests per minute per IP address.
    /// </remarks>
    /// <response code="201">User registered successfully.</response>
    /// <response code="400">Invalid registration data.</response>
    /// <response code="409">Email or username already exists.</response>
    /// <response code="429">Rate limit exceeded.</response>
    /// <response code="500">Unexpected server error.</response>
    [AllowAnonymous]
    [EnableRateLimiting("RegisterPolicy")]
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto registerRequestDto)
    {
        var result = await _authService.RegisterAsync(registerRequestDto);

        return result switch
        {
            RegisterResult.Success =>
                StatusCode(StatusCodes.Status201Created,
                    new { Message = "User registered successfully." }),

            RegisterResult.EmailAlreadyExists =>
                Conflict(new { Message = "Email is already registered." }),

            RegisterResult.UsernameAlreadyExists =>
                Conflict(new { Message = "Username is already taken." }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    /// <summary>
    /// Authenticates a user and returns a JWT access token.
    /// </summary>
    /// <remarks>
    /// Users can log in using their username or email address.
    /// Limited to 5 requests per minute per IP address.
    /// </remarks>
    /// <response code="200">Authentication successful.</response>
    /// <response code="400">Invalid request data.</response>
    /// <response code="401">Invalid credentials.</response>
    /// <response code="429">Rate limit exceeded.</response>
    /// <response code="500">Unexpected server error.</response>
    [AllowAnonymous]
    [EnableRateLimiting("LoginPolicy")]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto loginRequestDto)
    {
        var result = await _authService.LoginAsync(loginRequestDto);

        if (result == null)
        {
            return Unauthorized(new
            {
                Message = "Invalid credentials."
            });
        }

        return Ok(result);
    }

    /// <summary>
    /// Returns the current authenticated user's identity.
    /// </summary>
    /// <remarks>
    /// A valid JWT access token is required.
    /// </remarks>
    /// <response code="200">Current user information.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult Me()
    {
        var userId = _currentUserService.UserId;
        var username = _currentUserService.Username;

        if (!_currentUserService.IsAuthenticated || userId is null)
        {
            return Unauthorized();
        }

        return Ok(new
        {
            UserId = userId,
            Username = username
        });
    }
}