using FitLog.Api.Dtos;
using FitLog.Api.Enums;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitLog.Api.Controllers;

[ApiController]
[Route("api/SessionExercise/{sessionExerciseId:int}/sets")]
public class SessionSetController : ControllerBase
{
    private readonly ISessionSetService _sessionSetService;

    public SessionSetController(ISessionSetService sessionSetService)
    {
        _sessionSetService = sessionSetService;
    }

    /// <summary>
    /// Records a new set for a session exercise.
    /// </summary>
    /// <remarks>
    /// The session exercise must belong to the authenticated user.
    /// Set numbers must be unique within the session exercise.
    /// Sets cannot be added to completed workout sessions.
    /// </remarks>
    /// <param name="sessionExerciseId">The unique identifier of the session exercise.</param>
    /// <param name="dto">Set number, weight and repetition data.</param>
    /// <response code="201">Session set created successfully.</response>
    /// <response code="400">Invalid set data or request validation failure.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Session exercise not found or inaccessible.</response>
    /// <response code="409">Set number already exists or session is already completed.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AddSessionSet(
        [FromRoute] int sessionExerciseId,
        [FromBody] CreateSessionSetDto dto)
    {
        AddSessionSetResult result =
            await _sessionSetService.AddSessionSetAsync(
                sessionExerciseId, dto);

        return result switch
        {
            AddSessionSetResult.Success =>
                StatusCode(StatusCodes.Status201Created),

            AddSessionSetResult.SessionExerciseNotFound =>
                NotFound("SessionExercise bulunamadı."),

            AddSessionSetResult.InvalidSetData =>
                BadRequest("Set bilgileri geçersiz."),

            AddSessionSetResult.AlreadyExists =>
                Conflict("Bu set numarası bu harekete zaten eklenmiş."),

            AddSessionSetResult.SessionAlreadyCompleted =>
                Conflict("Tamamlanmış antrenmana yeni set eklenemez."),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}