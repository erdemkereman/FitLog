using FitLog.Api.Dtos;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitLog.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ExercisesController : ControllerBase
{
    private readonly IExerciseService _exerciseService;

    public ExercisesController(IExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
    }

    /// <summary>
    /// Creates a new exercise in the exercise catalog.
    /// </summary>
    /// <remarks>
    /// Requires authentication and the Admin role.
    /// </remarks>
    /// <response code="200">Exercise created successfully.</response>
    /// <response code="400">Invalid exercise data.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="403">Admin role is required.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ProducesResponseType(typeof(CreateExerciseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateExercise(CreateExerciseDto dto)
    {
        await _exerciseService.CreateExerciseAsync(dto);

        return Ok(dto);
    }

    /// <summary>
    /// Returns all exercises in the exercise catalog.
    /// </summary>
    /// <remarks>
    /// A valid JWT access token is required.
    /// </remarks>
    /// <response code="200">Exercise list retrieved successfully.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<ExerciseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllExercisesAsync()
    {
        List<ExerciseDto> exercises =
            await _exerciseService.GetAllExercisesAsync();

        return Ok(exercises);
    }

    /// <summary>
    /// Returns an exercise by its ID.
    /// </summary>
    /// <param name="id">The unique identifier of the exercise.</param>
    /// <response code="200">Exercise retrieved successfully.</response>
    /// <response code="400">Invalid exercise ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Exercise not found.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ExerciseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetExerciseByIdAsync(int id)
    {
        ExerciseDto? exerciseDto =
            await _exerciseService.GetExerciseByIdAsync(id);

        if (exerciseDto == null)
        {
            return NotFound();
        }

        return Ok(exerciseDto);
    }

    /// <summary>
    /// Updates an existing exercise.
    /// </summary>
    /// <remarks>
    /// Requires authentication and the Admin role.
    /// </remarks>
    /// <param name="id">The unique identifier of the exercise.</param>
    /// <param name="dto">The updated exercise data.</param>
    /// <response code="204">Exercise updated successfully.</response>
    /// <response code="400">Invalid exercise data or ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="403">Admin role is required.</response>
    /// <response code="404">Exercise not found.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize(Roles = "Admin")]
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateExerciseAsync(
        [FromRoute] int id,
        [FromBody] UpdateExerciseDto dto)
    {
        bool isUpdated =
            await _exerciseService.UpdateExerciseAsync(id, dto);

        if (!isUpdated)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Deletes an exercise from the exercise catalog.
    /// </summary>
    /// <remarks>
    /// Requires authentication and the Admin role.
    /// </remarks>
    /// <param name="id">The unique identifier of the exercise.</param>
    /// <response code="204">Exercise deleted successfully.</response>
    /// <response code="400">Invalid exercise ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="403">Admin role is required.</response>
    /// <response code="404">Exercise not found.</response>
    /// <response code="500">Unexpected server error.</response>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteExerciseAsync(int id)
    {
        bool isDeleted =
            await _exerciseService.DeleteExerciseAsync(id);

        if (!isDeleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}