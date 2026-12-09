using FitLog.Api.Dtos;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitLog.Api.Controllers;

[ApiController]
[Route("api/WorkoutSession/{sessionId:int}/exercises")]
public class SessionExerciseController : ControllerBase
{
    private readonly ISessionExerciseService _sessionExerciseService;

    public SessionExerciseController(
        ISessionExerciseService sessionExerciseService)
    {
        _sessionExerciseService = sessionExerciseService;
    }

    /// <summary>
    /// Adds an exercise to an active workout session.
    /// </summary>
    /// <remarks>
    /// The workout session must belong to the authenticated user.
    /// The exercise must exist in the exercise catalog.
    /// Duplicate exercises are not allowed within the same session.
    /// Exercises cannot be added to completed workout sessions.
    /// </remarks>
    /// <param name="sessionId">The unique identifier of the workout session.</param>
    /// <param name="dto">The exercise creation data.</param>
    /// <response code="201">Session exercise created successfully.</response>
    /// <response code="400">Invalid exercise data.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Session or exercise not found, or session is inaccessible.</response>
    /// <response code="409">Exercise already exists or session is already completed.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AddSessionExercise(
        int sessionId,
        [FromBody] CreateSessionExerciseDto dto)
    {
        AddSessionExerciseResult result =
            await _sessionExerciseService.AddSessionExerciseAsync(
                sessionId, dto);

        return result switch
        {
            AddSessionExerciseResult.Success =>
                StatusCode(StatusCodes.Status201Created),

            AddSessionExerciseResult.SessionNotFound =>
                NotFound("WorkoutSession bulunamadı."),

            AddSessionExerciseResult.ExerciseNotFound =>
                NotFound("Exercise bulunamadı."),

            AddSessionExerciseResult.AlreadyExists =>
                Conflict("Bu egzersiz session'a zaten eklenmiş."),

            AddSessionExerciseResult.SessionAlreadyCompleted =>
                Conflict("Tamamlanmış antrenmana yeni hareket eklenemez."),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}