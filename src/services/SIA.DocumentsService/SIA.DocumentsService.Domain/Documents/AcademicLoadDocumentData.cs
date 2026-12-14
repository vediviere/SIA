using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Domain.Documents;

/// <summary>
/// Foto de datos de un oficio de carga académica (ADR-04, sección 2.1; contenido según PLAN-09, sección 5).
/// Se guarda en JSON con cada versión del documento y es lo único que se usa para regenerar el PDF.
/// Nunca se emite un oficio con datos incompletos (ADR-04, sección 6.2).
/// </summary>
public sealed record AcademicLoadDocumentData
{
    /// <summary>
    /// Versión del formato de la foto. Si cambia la estructura, se incrementa y las fotos anteriores se siguen leyendo.
    /// La 2 agrega el número de oficio y el tipo de contratación del docente.
    /// </summary>
    public const int CurrentSchemaVersion = 2;

    // Constructor para deserializar la foto guardada.
    public AcademicLoadDocumentData()
    {
    }

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public DocumentType DocumentType { get; init; }
    public DateOnly IssuedOn { get; init; }
    public InstitutionData Institution { get; init; } = null!;
    public DocumentPeriodData Period { get; init; } = null!;
    public EducationalProgramData Program { get; init; } = null!;
    public PersonData DivisionHead { get; init; } = null!;

    /// <summary>
    /// Docente del oficio individual; <c>null</c> en el general.
    /// </summary>
    public PersonData? Teacher { get; init; }

    /// <summary>
    /// Número de oficio capturado en la carga (SchedulingService). Solo en el oficio individual; <c>null</c> en las
    /// fotos con formato 1.
    /// </summary>
    public string? OfficialLetterNumber { get; init; }

    /// <summary>
    /// Tipo de contratación del docente, por ejemplo "Profesor de Asignatura B". Solo en el oficio individual;
    /// <c>null</c> en las fotos con formato 1.
    /// </summary>
    public string? TeacherContractType { get; init; }

    public IReadOnlyList<SubjectAssignmentData> Subjects { get; init; } = [];
    public IReadOnlyList<SupportActivityData> SupportActivities { get; init; } = [];

    public static AcademicLoadDocumentData Create(
        DocumentType documentType,
        DateOnly issuedOn,
        InstitutionData institution,
        DocumentPeriodData period,
        EducationalProgramData program,
        PersonData divisionHead,
        PersonData? teacher,
        string? officialLetterNumber,
        string? teacherContractType,
        IReadOnlyList<SubjectAssignmentData> subjects,
        IReadOnlyList<SupportActivityData> supportActivities)
    {
        if (!Enum.IsDefined(documentType))
        {
            throw new ArgumentException("El tipo de documento no es válido.", nameof(documentType));
        }

        if (issuedOn == DateOnly.MinValue)
        {
            throw new ArgumentException("La fecha de emisión es obligatoria.", nameof(issuedOn));
        }

        ArgumentNullException.ThrowIfNull(institution);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(divisionHead);
        ArgumentNullException.ThrowIfNull(subjects);
        ArgumentNullException.ThrowIfNull(supportActivities);

        if (documentType == DocumentType.AcademicLoadIndividual && teacher is null)
        {
            throw new ArgumentException("El oficio individual requiere los datos del docente.", nameof(teacher));
        }

        if (documentType == DocumentType.AcademicLoadGeneral && teacher is not null)
        {
            throw new ArgumentException("El oficio general no se dirige a un docente.", nameof(teacher));
        }

        if (documentType == DocumentType.AcademicLoadGeneral && (officialLetterNumber is not null || teacherContractType is not null))
        {
            throw new ArgumentException("El número de oficio y el tipo de contratación son del oficio individual.", nameof(officialLetterNumber));
        }

        if (documentType == DocumentType.AcademicLoadIndividual)
        {
            officialLetterNumber = InstitutionData.Required(officialLetterNumber, nameof(officialLetterNumber), "El número de oficio");
            teacherContractType = InstitutionData.Required(teacherContractType, nameof(teacherContractType), "El tipo de contratación del docente");
        }

        if (subjects.Count == 0 && supportActivities.Count == 0)
        {
            throw new ArgumentException("El oficio debe tener al menos una asignatura o una actividad de apoyo.", nameof(subjects));
        }

        return new AcademicLoadDocumentData
        {
            DocumentType = documentType,
            IssuedOn = issuedOn,
            Institution = institution,
            Period = period,
            Program = program,
            DivisionHead = divisionHead,
            Teacher = teacher,
            OfficialLetterNumber = officialLetterNumber,
            TeacherContractType = teacherContractType,
            Subjects = subjects.ToList(),
            SupportActivities = supportActivities.ToList()
        };
    }

    public AcademicLoadTotals CalculateTotals() => AcademicLoadTotals.From(Subjects, SupportActivities);
}

public sealed record InstitutionData
{
    public InstitutionData(string name, string place)
    {
        Name = Required(name, nameof(name), "El nombre de la institución");
        Place = Required(place, nameof(place), "El lugar de expedición");
    }

    public string Name { get; init; }
    public string Place { get; init; }

    internal static string Required(string? value, string paramName, string label)
    {
        return string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException($"{label} es obligatorio.", paramName)
            : value.Trim();
    }
}

/// <summary>
/// Periodo y fechas académicas que muestra el oficio individual (PLAN-09, 5.2.1 F).
/// </summary>
public sealed record DocumentPeriodData
{
    public DocumentPeriodData(
        string code,
        string name,
        DateOnly startDate,
        DateOnly endDate,
        DateOnly planningSubmissionDate,
        DateOnly firstPartialGradeReportDate,
        DateOnly secondPartialGradeReportDate,
        DateOnly thirdPartialGradeReportDate,
        DateOnly finalMinutesSubmissionDate)
    {
        Code = InstitutionData.Required(code, nameof(code), "La clave del periodo");
        Name = InstitutionData.Required(name, nameof(name), "El nombre del periodo");

        if (endDate < startDate)
        {
            throw new ArgumentException("La fecha de fin del periodo no puede ser anterior a la de inicio.", nameof(endDate));
        }

        StartDate = startDate;
        EndDate = endDate;
        PlanningSubmissionDate = planningSubmissionDate;
        FirstPartialGradeReportDate = firstPartialGradeReportDate;
        SecondPartialGradeReportDate = secondPartialGradeReportDate;
        ThirdPartialGradeReportDate = thirdPartialGradeReportDate;
        FinalMinutesSubmissionDate = finalMinutesSubmissionDate;
    }

    public string Code { get; init; }
    public string Name { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public DateOnly PlanningSubmissionDate { get; init; }
    public DateOnly FirstPartialGradeReportDate { get; init; }
    public DateOnly SecondPartialGradeReportDate { get; init; }
    public DateOnly ThirdPartialGradeReportDate { get; init; }
    public DateOnly FinalMinutesSubmissionDate { get; init; }
}

public sealed record EducationalProgramData
{
    public EducationalProgramData(string code, string name)
    {
        Code = InstitutionData.Required(code, nameof(code), "La clave del programa");
        Name = InstitutionData.Required(name, nameof(name), "El nombre del programa");
    }

    public string Code { get; init; }
    public string Name { get; init; }
}

public sealed record PersonData
{
    public PersonData(string fullName, string academicDegree)
    {
        FullName = InstitutionData.Required(fullName, nameof(fullName), "El nombre de la persona");
        AcademicDegree = academicDegree?.Trim() ?? string.Empty;
    }

    public string FullName { get; init; }

    /// <summary>
    /// Grado académico, por ejemplo "Mtra."; puede venir vacío.
    /// </summary>
    public string AcademicDegree { get; init; }

    public string DisplayName => AcademicDegree.Length > 0 ? $"{AcademicDegree} {FullName}" : FullName;
}

/// <summary>
/// Asignatura asignada. Horas teóricas, prácticas y créditos salen de la copia local de asignaturas al emitir el
/// oficio (DEC-005).
/// </summary>
public sealed record SubjectAssignmentData
{
    public SubjectAssignmentData(
        string teacherName,
        string subjectCode,
        string subjectName,
        string groupName,
        int theoryHours,
        int practiceHours,
        int credits)
    {
        TeacherName = InstitutionData.Required(teacherName, nameof(teacherName), "El docente de la asignatura");
        SubjectCode = InstitutionData.Required(subjectCode, nameof(subjectCode), "La clave de la asignatura");
        SubjectName = InstitutionData.Required(subjectName, nameof(subjectName), "El nombre de la asignatura");
        GroupName = InstitutionData.Required(groupName, nameof(groupName), "El grupo");
        TheoryHours = NonNegative(theoryHours, nameof(theoryHours), "Las horas teóricas");
        PracticeHours = NonNegative(practiceHours, nameof(practiceHours), "Las horas prácticas");
        Credits = NonNegative(credits, nameof(credits), "Los créditos");
    }

    public string TeacherName { get; init; }
    public string SubjectCode { get; init; }
    public string SubjectName { get; init; }
    public string GroupName { get; init; }
    public int TheoryHours { get; init; }
    public int PracticeHours { get; init; }
    public int Credits { get; init; }

    internal static int NonNegative(int value, string paramName, string label)
    {
        return value < 0 ? throw new ArgumentOutOfRangeException(paramName, $"{label} no pueden ser negativos.") : value;
    }
}

public sealed record SupportActivityData
{
    public SupportActivityData(string teacherName, string activityName, int hoursPerWeek, string? observations)
    {
        TeacherName = InstitutionData.Required(teacherName, nameof(teacherName), "El docente de la actividad");
        ActivityName = InstitutionData.Required(activityName, nameof(activityName), "El nombre de la actividad");
        HoursPerWeek = SubjectAssignmentData.NonNegative(hoursPerWeek, nameof(hoursPerWeek), "Las horas de la actividad");
        Observations = observations?.Trim() ?? string.Empty;
    }

    public string TeacherName { get; init; }
    public string ActivityName { get; init; }
    public int HoursPerWeek { get; init; }
    public string Observations { get; init; }
}

/// <summary>
/// Totales del oficio (PLAN-09, secciones 5.1.1 D y 5.2.1 E): horas frente a grupo = teóricas + prácticas;
/// total = frente a grupo + apoyo; los créditos se informan aparte y nunca se suman a las horas.
/// </summary>
public sealed record AcademicLoadTotals(
    int Groups,
    int Subjects,
    int Teachers,
    int TheoryHours,
    int PracticeHours,
    int FaceToFaceHours,
    int SupportHours,
    int TotalHours,
    int Credits)
{
    public static AcademicLoadTotals From(IReadOnlyCollection<SubjectAssignmentData> subjects, IReadOnlyCollection<SupportActivityData> supportActivities)
    {
        var theory = subjects.Sum(subject => subject.TheoryHours);
        var practice = subjects.Sum(subject => subject.PracticeHours);
        var support = supportActivities.Sum(activity => activity.HoursPerWeek);
        var teachers = subjects.Select(subject => subject.TeacherName)
            .Concat(supportActivities.Select(activity => activity.TeacherName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        return new AcademicLoadTotals(
            Groups: subjects.Select(subject => subject.GroupName).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            Subjects: subjects.Count,
            Teachers: teachers,
            TheoryHours: theory,
            PracticeHours: practice,
            FaceToFaceHours: theory + practice,
            SupportHours: support,
            TotalHours: theory + practice + support,
            Credits: subjects.Sum(subject => subject.Credits));
    }
}
