namespace SIA.SchedulingService.Infrastructure.Persistence.Entities;
public sealed class SubjectProjection
{
    public Guid SubjectId { get; set; }
    public Guid TenantId { get; set; }
    public int TheoryHours { get; set; }
    public int PracticeHours { get; set; }
    public int Credits { get; set; }
    public bool Status { get; set; }
    public DateTime LastOccurredAtUtc { get; set; }
}
