using FitLog.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitLog.Api.Data;

public class PostgresFitLogDbContext : FitLogDbContext
{
    public PostgresFitLogDbContext(
        DbContextOptions<PostgresFitLogDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Workout>()
            .Property(w => w.WorkoutDate)
            .HasColumnType("timestamp without time zone")
            .HasConversion(
                v => DateTime.SpecifyKind(v, DateTimeKind.Unspecified),
                v => v);
    }
}