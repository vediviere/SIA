namespace SIA.ReportingService.Domain.Entities;

public sealed class ApprovedAcademicLoad
{
    private ApprovedAcademicLoad()
    {
    }
    public ApprovedAcademicLoad(
      Guid tenantId,
      Guid academicLoadId,
      Guid proposalId,
      Guid educationalProgramId,
      Guid academicPeriodId,
      Guid teacherId,
      Guid? divisionHeadId,
      int classHours,
      int supportHours,
      bool isOfficialized,
      int version,
      DateTime approvedAtUtc)
    {
        ValidateRequiredIdentifiers(tenantId, academicLoadId, proposalId, educationalProgramId, academicPeriodId, teacherId, divisionHeadId);
        ValidateHours(classHours, supportHours);

        if (version <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "La versión de la carga aprobada debe ser mayor a 0.");
        }

        if (approvedAtUtc == default)
        {
            throw new ArgumentException("La fecha de aprobación es obligatoria.", nameof(approvedAtUtc));
        }

        Id = Guid.NewGuid();
        TenantId = tenantId;
        AcademicLoadId = academicLoadId;
        ProposalId = proposalId;
        EducationalProgramId = educationalProgramId;
        AcademicPeriodId = academicPeriodId;
        TeacherId = teacherId;
        DivisionHeadId = divisionHeadId;
        ClassHours = classHours;
        SupportHours = supportHours;
        IsOfficialized = isOfficialized;
        Version = version;
        ApprovedAtUtc = approvedAtUtc;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid AcademicLoadId { get; private set; }
    public Guid ProposalId { get; private set; }
    public Guid EducationalProgramId { get; private set; }
    public Guid AcademicPeriodId { get; private set; }
    public Guid TeacherId { get; private set; }
    public Guid? DivisionHeadId { get; private set; }
    public int ClassHours { get; private set; }
    public int SupportHours { get; private set; }
    public int TotalHours => ClassHours + SupportHours;
    public bool IsOfficialized { get; private set; }
    public int Version { get; private set; }
    public DateTime ApprovedAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public bool ApplyProjection(
      Guid proposalId,
      Guid educationalProgramId,
      Guid academicPeriodId,
      Guid teacherId,
      Guid? divisionHeadId,
      int classHours,
      int supportHours,
      bool isOfficialized,
      int version,
      DateTime approvedAtUtc)
    {
        ValidateRequiredIdentifiers(TenantId, AcademicLoadId, proposalId, educationalProgramId, academicPeriodId, teacherId, divisionHeadId);
        ValidateHours(classHours, supportHours);

        if (version <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "La versión de la carga aprobada debe ser mayor a 0.");
        }

        if (approvedAtUtc == default)
        {
            throw new ArgumentException("La fecha de aprobación es obligatoria.", nameof(approvedAtUtc));
        }

        if (version < Version)
        {
            return false;
        }

        if (version == Version &&
            ProposalId == proposalId &&
            EducationalProgramId == educationalProgramId &&
            AcademicPeriodId == academicPeriodId &&
            TeacherId == teacherId &&
            DivisionHeadId == divisionHeadId &&
            ClassHours == classHours &&
            SupportHours == supportHours &&
            IsOfficialized == isOfficialized &&
            ApprovedAtUtc == approvedAtUtc)
        {
            return false;
        }

        ProposalId = proposalId;
        EducationalProgramId = educationalProgramId;
        AcademicPeriodId = academicPeriodId;
        TeacherId = teacherId;
        DivisionHeadId = divisionHeadId;
        ClassHours = classHours;
        SupportHours = supportHours;
        IsOfficialized = isOfficialized;
        Version = version;
        ApprovedAtUtc = approvedAtUtc;
        UpdatedAtUtc = DateTime.UtcNow;

        return true;
    }

    private static void ValidateRequiredIdentifiers(
      Guid tenantId,
      Guid academicLoadId,
      Guid proposalId,
      Guid educationalProgramId,
      Guid academicPeriodId,
      Guid teacherId,
      Guid? divisionHeadId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenantId es obligatorio.", nameof(tenantId));
        }

        if (academicLoadId == Guid.Empty)
        {
            throw new ArgumentException("La referencia de carga académica es obligatoria.", nameof(academicLoadId));
        }

        if (proposalId == Guid.Empty)
        {
            throw new ArgumentException("La propuesta de carga académica es obligatoria.", nameof(proposalId));
        }

        if (educationalProgramId == Guid.Empty)
        {
            throw new ArgumentException("El programa educativo es obligatorio.", nameof(educationalProgramId));
        }

        if (academicPeriodId == Guid.Empty)
        {
            throw new ArgumentException("El periodo académico es obligatorio.", nameof(academicPeriodId));
        }

        if (teacherId == Guid.Empty)
        {
            throw new ArgumentException("El docente es obligatorio.", nameof(teacherId));
        }

        if (divisionHeadId.HasValue && divisionHeadId.Value == Guid.Empty)
        {
            throw new ArgumentException("La división no puede ser un identificador vacío.", nameof(divisionHeadId));
        }
    }

    private static void ValidateHours(int classHours, int supportHours)
    {
        if (classHours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(classHours), "Las horas clase no pueden ser negativas.");
        }

        if (supportHours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(supportHours), "Las horas de apoyo no pueden ser negativas.");
        }

        if (classHours == 0 && supportHours == 0)
        {
            throw new ArgumentException("Las horas clase y las horas de apoyo no pueden ser ambas 0.");
        }
    }
}