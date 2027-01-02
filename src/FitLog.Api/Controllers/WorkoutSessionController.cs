using FitLog.Api.Dtos;
using FitLog.Api.Enum;
using FitLog.Api.Enums;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitLog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WorkoutSessionController : ControllerBase
{
    private readonly IWorkoutSessionService _workoutSessionService;

    public WorkoutSessionController(
        IWorkoutSessionService workoutSessionService)
    {
        _workoutSessionService = workoutSessionService;
    }

    /// <summary>
    /// Starts a new workout session.
    /// </summary>
    /// <remarks>
    /// The specified workout must belong to the authenticated user.
    /// </remarks>
    /// <param name="createWorkoutSessionDto">The workout session creation data.</param>
    /// <response code="201">Workout session created successfully.</response>
    /// <response code="400">Invalid workout session data.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout not found or not owned by the current user.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(WorkoutSessionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateWorkoutSession(
        CreateWorkoutSessionDto createWorkoutSessionDto)
    {
        CreateWorkoutSessionResponse response =
            await _workoutSessionService.CreateWorkoutSessionAsync(
                createWorkoutSessionDto);

        return response.Result switch
        {
            CreateWorkoutSessionResult.Success =>
                StatusCode(StatusCodes.Status201Created, response.Session),

            CreateWorkoutSessionResult.WorkoutNotFound =>
                NotFound("Workout bulunamadı."),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    /// <summary>
    /// Marks an active workout session as completed.
    /// </summary>
    /// <remarks>
    /// The session must belong to the authenticated user.
    /// A completed session cannot be completed again.
    /// </remarks>
    /// <param name="id">The unique identifier of the workout session.</param>
    /// <response code="200">Workout session completed successfully.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout session not found or inaccessible.</response>
    /// <response code="409">Workout session is already completed.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpPatch("{id:int}/complete")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CompleteWorkoutSession(int id)
    {
        CompleteWorkoutSessionResult result =
            await _workoutSessionService.CompleteWorkoutSessionAsync(id);

        return result switch
        {
            CompleteWorkoutSessionResult.Success =>
                Ok("Antrenman başarıyla tamamlandı."),

            CompleteWorkoutSessionResult.NotFound =>
                NotFound("Antrenman bulunamadı."),

            CompleteWorkoutSessionResult.AlreadyCompleted =>
                Conflict("Bu antrenman zaten tamamlanmış."),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                "Beklenmeyen bir hata oluştu.")
        };
    }

    /// <summary>
    /// Returns the workout session history of the authenticated user.
    /// </summary>
    /// <remarks>
    /// Workout sessions belonging to other users are excluded.
    /// </remarks>
    /// <response code="200">Workout session history retrieved successfully.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpGet("history")]
    [ProducesResponseType(typeof(List<WorkoutSessionHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutSessionHistory()
    {
        List<WorkoutSessionHistoryDto> history =
            await _workoutSessionService.GetWorkoutSessionHistoryAsync();

        return Ok(history);
    }

    /// <summary>Returns unfinished workout sessions belonging to the authenticated user.</summary>
    [Authorize]
    [HttpGet("active")]
    [ProducesResponseType(typeof(List<WorkoutSessionHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetActiveWorkoutSessions()
    {
        return Ok(await _workoutSessionService.GetActiveWorkoutSessionsAsync());
    }

    /// <summary>
    /// Returns detailed information about a workout session.
    /// </summary>
    /// <remarks>
    /// Includes session information, exercises and recorded sets.
    /// The session must belong to the authenticated user.
    /// </remarks>
    /// <param name="id">The unique identifier of the workout session.</param>
    /// <response code="200">Workout session details retrieved successfully.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout session not found or inaccessible.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(WorkoutSessionDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutSessionDetail(int id)
    {
        WorkoutSessionDetailDto? detail =
            await _workoutSessionService.GetWorkoutSessionDetailAsync(id);

        if (detail is null)
        {
            return NotFound("Antrenman oturumu bulunamadı.");
        }

        return Ok(detail);
    }

    /// <summary>
    /// Returns the previous recorded performance for an exercise.
    /// </summary>
    /// <remarks>
    /// Performance data is restricted to the authenticated user.
    /// Includes previously recorded exercise set information.
    /// </remarks>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <response code="200">Previous exercise performance retrieved successfully.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">No previous performance found for the exercise.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize]
    [HttpGet("exercises/{exerciseId:int}/previous-performance")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutSessionPreviousPerformance(
        int exerciseId)
    {
        var sessionExercise =
            await _workoutSessionService.GetPreviousExercisePerformanceAsync(
                exerciseId);

        if (sessionExercise is null)
        {
            return NotFound();
        }

        return Ok(sessionExercise);
    }
}