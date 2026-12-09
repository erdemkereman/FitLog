using FitLog.Api.Dtos;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitLog.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class WorkoutController : ControllerBase
{
    private readonly IWorkoutService _workoutService;

    public WorkoutController(IWorkoutService workoutService)
    {
        _workoutService = workoutService;
    }

    /// <summary>
    /// Creates a new workout for the authenticated user.
    /// </summary>
    /// <remarks>
    /// The workout is automatically assigned to the current user.
    /// </remarks>
    /// <response code="200">Workout created successfully.</response>
    /// <response code="400">Invalid workout data.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost]
    [ProducesResponseType(typeof(WorkoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateWorkoutAsync(
        WorkoutDto workoutDto)
    {
        await _workoutService.CreateWorkoutAsync(workoutDto);

        return Ok(workoutDto);
    }

    /// <summary>
    /// Returns all workouts owned by the authenticated user.
    /// </summary>
    /// <remarks>
    /// Workouts belonging to other users are excluded.
    /// </remarks>
    /// <response code="200">Workout list retrieved successfully.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<WorkoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutsAsync()
    {
        List<WorkoutDto> workouts =
            await _workoutService.GetAllWorkoutsAsync();

        return Ok(workouts);
    }

    /// <summary>
    /// Returns a workout by its ID.
    /// </summary>
    /// <remarks>
    /// Only workouts owned by the current user can be accessed.
    /// </remarks>
    /// <param name="id">The unique identifier of the workout.</param>
    /// <response code="200">Workout retrieved successfully.</response>
    /// <response code="400">Invalid workout ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout not found or not owned by the current user.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(WorkoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutAsync(int id)
    {
        WorkoutDto? workout =
            await _workoutService.GetWorkoutByIdAsync(id);

        if (workout is null)
        {
            return NotFound();
        }

        return Ok(workout);
    }

    /// <summary>
    /// Updates an existing workout.
    /// </summary>
    /// <remarks>
    /// The workout must belong to the authenticated user.
    /// </remarks>
    /// <param name="id">The unique identifier of the workout.</param>
    /// <param name="updateWorkoutDto">The updated workout data.</param>
    /// <response code="204">Workout updated successfully.</response>
    /// <response code="400">Invalid workout data or ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout not found or not owned by the current user.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateWorkoutAsync(
        [FromRoute] int id,
        UpdateWorkoutDto updateWorkoutDto)
    {
        bool isUpdated =
            await _workoutService.UpdateWorkoutAsync(
                id,
                updateWorkoutDto);

        if (!isUpdated)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Deletes an existing workout.
    /// </summary>
    /// <remarks>
    /// The workout must belong to the authenticated user.
    /// </remarks>
    /// <param name="id">The unique identifier of the workout.</param>
    /// <response code="204">Workout deleted successfully.</response>
    /// <response code="400">Invalid workout ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout not found or not owned by the current user.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteWorkoutAsync(int id)
    {
        bool isDeleted =
            await _workoutService.DeleteWorkoutAsync(id);

        if (!isDeleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Adds an exercise to an existing workout.
    /// </summary>
    /// <remarks>
    /// The workout must belong to the current user.
    /// The exercise must exist in the exercise catalog.
    /// Duplicate exercises are not allowed within the same workout.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="addExerciseToWorkoutDto">Exercise and training data.</param>
    /// <response code="204">Exercise added successfully.</response>
    /// <response code="400">Invalid exercise data or ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout or exercise not found, or workout not owned by the current user.</response>
    /// <response code="409">Exercise already exists in the workout.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost("{workoutId}/exercises")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AddExerciseToWorkout(
        int workoutId,
        AddExerciseToWorkoutDto addExerciseToWorkoutDto)
    {
        AddExerciseToWorkoutResult result =
            await _workoutService.CreateWorkoutExerciseAsync(
                workoutId,
                addExerciseToWorkoutDto);

        if (result == AddExerciseToWorkoutResult.WorkoutNotFound)
        {
            return NotFound("Workout bulunamadı.");
        }

        if (result == AddExerciseToWorkoutResult.ExerciseNotFound)
        {
            return NotFound("Exercise bulunamadı.");
        }

        if (result == AddExerciseToWorkoutResult.AlreadyExists)
        {
            return Conflict("Bu exercise zaten workout'a eklenmiş.");
        }

        return NoContent();
    }

    /// <summary>
    /// Returns all exercises assigned to a workout.
    /// </summary>
    /// <remarks>
    /// The workout must belong to the authenticated user.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <response code="200">Workout exercises retrieved successfully.</response>
    /// <response code="400">Invalid workout ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout not found or not owned by the current user.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet("{workoutId}/exercises")]
    [ProducesResponseType(typeof(List<WorkoutExerciseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutExercisesAsync(
        int workoutId)
    {
        List<WorkoutExerciseDto>? workoutExerciseDtos =
            await _workoutService.GetWorkoutExercisesAsync(workoutId);

        if (workoutExerciseDtos is null)
        {
            return NotFound();
        }

        return Ok(workoutExerciseDtos);
    }

    /// <summary>
    /// Updates the training parameters of a workout exercise.
    /// </summary>
    /// <remarks>
    /// The exercise must belong to the specified workout,
    /// and the workout must belong to the current user.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <param name="dto">Updated weight, repetition and set information.</param>
    /// <response code="204">Workout exercise updated successfully.</response>
    /// <response code="400">Invalid training data or ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout exercise not found or inaccessible.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPut("{workoutId}/exercises/{exerciseId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateWorkoutExerciseAsync(
        int workoutId,
        int exerciseId,
        UpdateWorkoutExerciseDto dto)
    {
        bool isUpdated =
            await _workoutService.UpdateWorkoutExerciseAsync(
                workoutId,
                exerciseId,
                dto);

        if (!isUpdated)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Removes an exercise from a workout.
    /// </summary>
    /// <remarks>
    /// The exercise must belong to the specified workout,
    /// and the workout must belong to the current user.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <response code="204">Workout exercise removed successfully.</response>
    /// <response code="400">Invalid ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout exercise not found or inaccessible.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpDelete("{workoutId}/exercises/{exerciseId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteWorkoutExerciseAsync(
        int workoutId,
        int exerciseId)
    {
        bool isDeleted =
            await _workoutService.DeleteWorkoutExerciseAsync(
                workoutId,
                exerciseId);

        if (!isDeleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Creates a set for a workout exercise.
    /// </summary>
    /// <remarks>
    /// The workout exercise must belong to the current user.
    /// Set numbers must be unique within the workout exercise.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <param name="createWorkoutSetDto">Set number, weight and repetition data.</param>
    /// <response code="201">Workout set created successfully.</response>
    /// <response code="204">No content returned by the fallback result.</response>
    /// <response code="400">Invalid set data or ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout exercise not found or inaccessible.</response>
    /// <response code="409">Set number already exists.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost("{workoutId}/exercises/{exerciseId}/sets")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AddExerciseToWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        CreateWorkoutSetDto createWorkoutSetDto)
    {
        AddWorkoutSetResult result =
            await _workoutService.CreateWorkoutSetAsync(
                workoutId,
                exerciseId,
                createWorkoutSetDto);

        if (result == AddWorkoutSetResult.WorkoutExerciseNotFound)
        {
            return NotFound("Workout bulunamadı.");
        }

        if (result == AddWorkoutSetResult.AlreadyExists)
        {
            return Conflict("Bu exercise zaten workout'a eklenmiş.");
        }

        if (result == AddWorkoutSetResult.Success)
        {
            return StatusCode(201);
        }

        return NoContent();
    }

    /// <summary>
    /// Returns all sets belonging to a workout exercise.
    /// </summary>
    /// <remarks>
    /// The workout must belong to the authenticated user,
    /// and the exercise must belong to the specified workout.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <response code="200">Workout sets retrieved successfully.</response>
    /// <response code="400">Invalid ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout exercise not found or inaccessible.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet("{workoutId}/exercises/{exerciseId}/sets")]
    [ProducesResponseType(typeof(List<WorkoutSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWorkoutExerciseSetsAsync(
        int workoutId,
        int exerciseId)
    {
        List<WorkoutSetDto>? workoutSets =
            await _workoutService.GetWorkoutSetsAsync(
                workoutId,
                exerciseId);

        if (workoutSets is null)
        {
            return NotFound();
        }

        return Ok(workoutSets);
    }

    /// <summary>
    /// Updates an existing workout set.
    /// </summary>
    /// <remarks>
    /// Workout, exercise and set identifiers must match
    /// the resource hierarchy owned by the current user.
    /// Duplicate set numbers are not allowed.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <param name="setId">The unique identifier of the workout set.</param>
    /// <param name="dto">The updated workout set data.</param>
    /// <response code="204">Workout set updated successfully.</response>
    /// <response code="400">Invalid set data or ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout set not found, inaccessible or parent identifiers do not match.</response>
    /// <response code="409">Set number already exists.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPut("{workoutId}/exercises/{exerciseId}/sets/{setId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        int setId,
        UpdateWorkoutSetDto dto)
    {
        UpdateWorkoutSetResult result =
            await _workoutService.UpdateWorkoutSetAsync(
                workoutId,
                exerciseId,
                setId,
                dto);

        if (result == UpdateWorkoutSetResult.WorkoutSetNotFound)
        {
            return NotFound();
        }

        if (result == UpdateWorkoutSetResult.AlreadyExists)
        {
            return Conflict("Bu set numarası zaten mevcut.");
        }

        return NoContent();
    }

    /// <summary>
    /// Deletes an existing workout set.
    /// </summary>
    /// <remarks>
    /// Workout, exercise and set identifiers must match
    /// the resource hierarchy owned by the current user.
    /// </remarks>
    /// <param name="workoutId">The unique identifier of the workout.</param>
    /// <param name="exerciseId">The unique identifier of the exercise.</param>
    /// <param name="setId">The unique identifier of the workout set.</param>
    /// <response code="204">Workout set deleted successfully.</response>
    /// <response code="400">Invalid ID format.</response>
    /// <response code="401">Authentication is required.</response>
    /// <response code="404">Workout set not found, inaccessible or parent identifiers do not match.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpDelete("{workoutId}/exercises/{exerciseId}/sets/{setId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        int setId)
    {
        bool result =
            await _workoutService.DeleteWorkoutSetAsync(
                workoutId,
                exerciseId,
                setId);

        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}