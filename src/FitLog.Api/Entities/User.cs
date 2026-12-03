using FitLog.Api.Enums;

namespace FitLog.Api.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; }

    public UserRole Role { get; set; } = UserRole.User;
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public DateTime CreatedAt { get; set; }
    
    
    public ICollection<Workout> Workouts { get; set; }=new List<Workout>();
}


