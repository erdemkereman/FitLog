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

    [AllowAnonymous]
    [EnableRateLimiting("RegisterPolicy")]
    [HttpPost("register")]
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

    [AllowAnonymous]
    [EnableRateLimiting("LoginPolicy")]
    [HttpPost("login")]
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

    [HttpGet("me")]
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