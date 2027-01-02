using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;

namespace FitLog.Api.Services;

public class WorkoutService : IWorkoutService
{
    private readonly IWorkoutRepository _workoutRepository;
    private readonly IExerciseRepository _exerciseRepository;
    private readonly ICurrentUserService _currentUser;

    public WorkoutService(
        IExerciseRepository exerciseRepository,
        IWorkoutRepository workoutRepository,
        ICurrentUserService currentUser)
    {
        _workoutRepository = workoutRepository;
        _exerciseRepository = exerciseRepository;
        _currentUser = currentUser;
    }

    public async Task CreateWorkoutAsync(WorkoutDto dto)
    {
        int userId = GetCurrentUserId();

        Workout workout = new Workout
        {
            UserId = userId,
            Name = dto.Name,
            Description = dto.Description,
            WorkoutDate = dto.WorkoutDate,
            CreatedAt = DateTime.UtcNow,
        };

        await _workoutRepository.WorkoutCreateAsync(workout);
        dto.Id = workout.Id;
    }

    public async Task<List<WorkoutDto>> GetAllWorkoutsAsync()
    {
        int userId = GetCurrentUserId();

        List<Workout> workouts =
            await _workoutRepository.GetAllWorkoutsAsync(userId);

        List<WorkoutDto> workoutDtos = workouts.Select(p => new WorkoutDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            WorkoutDate = p.WorkoutDate
        }).ToList();

        return workoutDtos;
    }

    public async Task<WorkoutDto?> GetWorkoutByIdAsync(int id)
    {
        int userId = GetCurrentUserId();

        Workout? workout =
            await _workoutRepository.GetWorkoutByIdAsync(id, userId);

        if (workout is null)
        {
            return null;
        }

        WorkoutDto workoutDto = new WorkoutDto
        {
            Id = workout.Id,
            Name = workout.Name,
            Description = workout.Description,
            WorkoutDate = workout.WorkoutDate
        };

        return workoutDto;
    }

    public async Task<bool> UpdateWorkoutAsync(
        int id,
        UpdateWorkoutDto updateWorkoutDto)
    {
        int userId = GetCurrentUserId();

        Workout? workout =
            await _workoutRepository.GetWorkoutByIdAsync(id, userId);

        if (workout is null)
        {
            return false;
        }

        workout.Name = updateWorkoutDto.Name;
        workout.Description = updateWorkoutDto.Description;
        workout.WorkoutDate = updateWorkoutDto.WorkoutDate;

        await _workoutRepository.UpdateWorkoutAsync(workout);

        return true;
    }

    public async Task<bool> DeleteWorkoutAsync(int id)
    {
        int userId = GetCurrentUserId();

        Workout? workout =
            await _workoutRepository.GetWorkoutByIdAsync(id, userId);

        if (workout is null)
        {
            return false;
        }

        await _workoutRepository.DeleteWorkoutAsync(workout);

        return true;
    }

    public async Task<AddExerciseToWorkoutResult> CreateWorkoutExerciseAsync(
        int workoutId,
        AddExerciseToWorkoutDto addExerciseToWorkoutDto)
    {
        int userId = GetCurrentUserId();

        Workout? workout =
            await _workoutRepository.GetWorkoutByIdAsync(workoutId, userId);

        if (workout is null)
        {
            return AddExerciseToWorkoutResult.WorkoutNotFound;
        }

        Exercise? exercise =
            await _exerciseRepository.GetExerciseAsync(
                addExerciseToWorkoutDto.ExerciseId);

        if (exercise is null)
        {
            return AddExerciseToWorkoutResult.ExerciseNotFound;
        }

        bool alreadyExists =
            await _workoutRepository.WorkoutExerciseExistsAsync(
                workoutId,
                addExerciseToWorkoutDto.ExerciseId);

        if (alreadyExists)
        {
            return AddExerciseToWorkoutResult.AlreadyExists;
        }

        WorkoutExercise workoutExercise = new WorkoutExercise
        {
            WorkoutId = workout.Id,
            ExerciseId = exercise.Id,
            Weight = addExerciseToWorkoutDto.Weight,
            RepetitionCount = addExerciseToWorkoutDto.RepetitionCount,
            SetCount = addExerciseToWorkoutDto.SetCount
        };

        await _workoutRepository.AddWorkoutExerciseAsync(workoutExercise);

        return AddExerciseToWorkoutResult.Success;
    }

    public async Task<List<WorkoutExerciseDto>?> GetWorkoutExercisesAsync(
        int workoutId)
    {
        int userId = GetCurrentUserId();

        Workout? workout =
            await _workoutRepository.GetWorkoutByIdAsync(workoutId, userId);

        if (workout is null)
        {
            return null;
        }

        List<WorkoutExercise> workoutExercises =
            await _workoutRepository.GetWorkoutExercisesAsync(workoutId);

        List<WorkoutExerciseDto> workoutExerciseDtos =
            workoutExercises.Select(x => new WorkoutExerciseDto
            {
                ExerciseId = x.ExerciseId,
                ExerciseName = x.Exercise.Name,
                Weight = x.Weight,
                RepetitionCount = x.RepetitionCount,
                SetCount = x.SetCount
            }).ToList();

        return workoutExerciseDtos;
    }

    public async Task<bool> UpdateWorkoutExerciseAsync(
        int workoutId,
        int exerciseId,
        UpdateWorkoutExerciseDto dto)
    {
        int userId = GetCurrentUserId();

        WorkoutExercise? workoutExercise =
            await _workoutRepository.GetWorkoutExerciseAsync(
                workoutId,
                exerciseId,
                userId);

        if (workoutExercise is null)
        {
            return false;
        }

        workoutExercise.Weight = dto.Weight;
        workoutExercise.RepetitionCount = dto.RepetitionCount;
        workoutExercise.SetCount = dto.SetCount;

        await _workoutRepository.UpdateWorkoutExerciseAsync(workoutExercise);

        return true;
    }

    public async Task<bool> DeleteWorkoutExerciseAsync(
        int workoutId,
        int exerciseId)
    {
        int userId = GetCurrentUserId();

        WorkoutExercise? workoutExercise =
            await _workoutRepository.GetWorkoutExerciseAsync(
                workoutId,
                exerciseId,
                userId);

        if (workoutExercise is null)
        {
            return false;
        }

        await _workoutRepository.DeleteWorkoutExerciseAsync(workoutExercise);

        return true;
    }

    public async Task<AddWorkoutSetResult> CreateWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        CreateWorkoutSetDto dto)
    {
        int userId = GetCurrentUserId();

        WorkoutExercise? workoutExercise =
            await _workoutRepository.GetWorkoutExerciseAsync(
                workoutId,
                exerciseId,
                userId);

        if (workoutExercise is null)
        {
            return AddWorkoutSetResult.WorkoutExerciseNotFound;
        }

        bool setAlreadyExists =
            await _workoutRepository.WorkoutSetExistsAsync(
                workoutExercise.Id,
                dto.SetNumber);

        if (setAlreadyExists)
        {
            return AddWorkoutSetResult.AlreadyExists;
        }

        WorkoutSet workoutSet = new WorkoutSet
        {
            WorkoutExerciseId = workoutExercise.Id,
            SetNumber = dto.SetNumber,
            Weight = dto.Weight,
            RepetitionCount = dto.RepetitionCount
        };

        await _workoutRepository.AddWorkoutSetAsync(workoutSet);

        return AddWorkoutSetResult.Success;
    }

    public async Task<List<WorkoutSetDto>?> GetWorkoutSetsAsync(
        int workoutId,
        int exerciseId)
    {
        int userId = GetCurrentUserId();

        WorkoutExercise? workoutExercise =
            await _workoutRepository.GetWorkoutExerciseAsync(
                workoutId,
                exerciseId,
                userId);

        if (workoutExercise is null)
        {
            return null;
        }

        List<WorkoutSet> workoutSets =
            await _workoutRepository.GetWorkoutSetsAsync(workoutExercise.Id);

        List<WorkoutSetDto> workoutSetDtos =
            workoutSets.Select(x => new WorkoutSetDto
            {
                Id = x.Id,
                SetNumber = x.SetNumber,
                Weight = x.Weight,
                RepetitionCount = x.RepetitionCount
            }).ToList();

        return workoutSetDtos;
    }

    public async Task<UpdateWorkoutSetResult> UpdateWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        int workoutSetId,
        UpdateWorkoutSetDto dto)
    {
        int userId = GetCurrentUserId();

        WorkoutSet? workoutSet =
            await _workoutRepository.GetWorkoutSetAsync(
                workoutId,
                exerciseId,
                workoutSetId,
                userId);

        if (workoutSet is null)
        {
            return UpdateWorkoutSetResult.WorkoutSetNotFound;
        }

        bool setAlreadyExists =
            await _workoutRepository.WorkoutSetExistsForUpdateAsync(
                workoutSet.WorkoutExerciseId,
                dto.SetNumber,
                workoutSetId);

        if (setAlreadyExists)
        {
            return UpdateWorkoutSetResult.AlreadyExists;
        }

        workoutSet.SetNumber = dto.SetNumber;
        workoutSet.Weight = dto.Weight;
        workoutSet.RepetitionCount = dto.RepetitionCount;

        await _workoutRepository.UpdateWorkoutSetAsync(workoutSet);

        return UpdateWorkoutSetResult.Success;
    }

    public async Task<bool> DeleteWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        int workoutSetId)
    {
        int userId = GetCurrentUserId();

        WorkoutSet? workoutSet =
            await _workoutRepository.GetWorkoutSetAsync(
                workoutId,
                exerciseId,
                workoutSetId,
                userId);

        if (workoutSet is null)
        {
            return false;
        }

        await _workoutRepository.DeleteWorkoutSetAsync(workoutSet);

        return true;
    }

    private int GetCurrentUserId()
    {
        int? userId = _currentUser.UserId;

        if (userId is null)
        {
            throw new UnauthorizedAccessException("User not logged in");
        }

        return userId.Value;
    }
}