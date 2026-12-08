using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class CreateSessionSetDto
{
    [Range(1, 100)]
    public int SetNumber { get; set; }

    [Range(typeof(decimal), "0", "2000")]
    public decimal Weight { get; set; }

    [Range(1, 1000)]
    public int RepetitionCount { get; set; }
}