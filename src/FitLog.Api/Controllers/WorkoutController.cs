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

    [HttpPost]
    public async Task<IActionResult> CreateWorkoutAsync(
        WorkoutDto workoutDto)
    {
        await _workoutService.CreateWorkoutAsync(workoutDto);

        return Ok(workoutDto);
    }

    [HttpGet]
    public async Task<IActionResult> GetWorkoutsAsync()
    {
        List<WorkoutDto> workouts =
            await _workoutService.GetAllWorkoutsAsync();

        return Ok(workouts);
    }

    [HttpGet("{id}")]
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

    [HttpPut("{id}")]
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

    [HttpDelete("{id}")]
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

    [HttpPost("{workoutId}/exercises")]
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

    [HttpGet("{workoutId}/exercises")]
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

    [HttpPut("{workoutId}/exercises/{exerciseId}")]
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

    [HttpDelete("{workoutId}/exercises/{exerciseId}")]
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

    [HttpPost("{workoutId}/exercises/{exerciseId}/sets")]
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

    [HttpGet("{workoutId}/exercises/{exerciseId}/sets")]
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

    [HttpPut("{workoutId}/exercises/{exerciseId}/sets/{setId}")]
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

    [HttpDelete("{workoutId}/exercises/{exerciseId}/sets/{setId}")]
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