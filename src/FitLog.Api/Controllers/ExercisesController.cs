using FitLog.Api.Dtos;
using FitLog.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitLog.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
public class ExercisesController: ControllerBase
{    
    private readonly IExerciseService  _exerciseService;

    public ExercisesController(IExerciseService  exerciseService)
    {
        _exerciseService = exerciseService;
    }
    
    [Authorize]
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateExercise(CreateExerciseDto dto)
    {
        await _exerciseService.CreateExerciseAsync(dto);
        return Ok(dto); 
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAllExercisesAsync()
    {
      List<ExerciseDto> exercises= await _exerciseService.GetAllExercisesAsync();
        return Ok(exercises);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetExerciseByIdAsync(int id)
    {
        ExerciseDto? exerciseDto= await _exerciseService.GetExerciseByIdAsync(id);
        if (exerciseDto == null)
        {
            return NotFound();
        }
        return Ok(exerciseDto);
    }
    
    [Authorize]
    [Authorize(Roles = "Admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateExerciseAsync([FromRoute] int id, [FromBody] UpdateExerciseDto dto)
    {
        bool isUpdated = await _exerciseService.UpdateExerciseAsync(id, dto);

        if (!isUpdated)
        {
            return NotFound();
        }

        return NoContent();
    }

    [Authorize]
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteExerciseAsync(int id)
    {
        bool isDeleted = await _exerciseService.DeleteExerciseAsync(id);
        
        if (!isDeleted)
        {
            return NotFound();
        }
        return NoContent();
    }
}
