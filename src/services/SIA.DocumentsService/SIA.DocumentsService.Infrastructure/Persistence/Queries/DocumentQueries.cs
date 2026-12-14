using Microsoft.EntityFrameworkCore;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Documents;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.Queries;

/// <summary>
/// Consultas de solo lectura; el filtro global limita todo al tenant actual (ADR-03).
/// </summary>
public sealed class DocumentQueries : IDocumentQueries
{
    private readonly DocumentsDbContext _dbContext;

    public DocumentQueries(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<DocumentContentDto?> GetContentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.Id == documentId)
            .Select(document => new DocumentContentDto(
                document.Id,
                document.DocumentType,
                document.Version,
                document.DataSnapshot,
                document.TemplateVersion,
                document.LetterheadId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<DocumentAccessDto?> GetAccessAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.Id == documentId)
            .Select(document => new DocumentAccessDto(
                document.Id,
                document.DocumentType,
                document.EducationalProgramId,
                document.TeacherId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DocumentAccessScope> GetAccessScopeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var personIds = await _dbContext.PersonAccountReferences
            .AsNoTracking()
            .Where(account => account.UserId == userId && account.IsActive)
            .Select(account => account.Id)
            .ToListAsync(cancellationToken);

        if (personIds.Count == 0)
        {
            return DocumentAccessScope.None;
        }

        var teacherIds = await _dbContext.TeacherReferences
            .AsNoTracking()
            .Where(teacher => teacher.IsActive && personIds.Contains(teacher.PersonId))
            .Select(teacher => teacher.Id)
            .ToListAsync(cancellationToken);

        var programIds = await _dbContext.DivisionHeadReferences
            .AsNoTracking()
            .Where(divisionHead => divisionHead.IsActive && personIds.Contains(divisionHead.PersonId))
            .Select(divisionHead => divisionHead.EducationalProgramId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return new DocumentAccessScope(teacherIds, programIds);
    }

    public async Task<IReadOnlyList<DocumentResponse>> ListAsync(
        DocumentAccessScope scope,
        Guid? academicPeriodId,
        bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (scope.IsEmpty)
        {
            return [];
        }

        var teacherIds = scope.TeacherIds.ToList();
        var programIds = scope.EducationalProgramIds.ToList();

        var query = _dbContext.Documents
            .AsNoTracking()
            .Where(document =>
                programIds.Contains(document.EducationalProgramId)
                || (document.DocumentType == DocumentType.AcademicLoadIndividual
                    && document.TeacherId != null
                    && teacherIds.Contains(document.TeacherId.Value)));

        if (academicPeriodId is { } periodId)
        {
            query = query.Where(document => document.AcademicPeriodId == periodId);
        }

        if (!includeSuperseded)
        {
            query = query.Where(document => document.Status == DocumentStatus.Current);
        }

        var rows = await query
            .OrderByDescending(document => document.CreatedAtUtc)
            .Select(document => new
            {
                document.Id,
                document.DocumentType,
                document.Version,
                document.Status,
                document.EducationalProgramId,
                document.AcademicPeriodId,
                document.TeacherId,
                document.CreatedAtUtc,
                document.SupersededAtUtc
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new DocumentResponse(
                row.Id,
                row.DocumentType.ToString(),
                row.Version,
                row.Status.ToString(),
                row.EducationalProgramId,
                row.AcademicPeriodId,
                row.TeacherId,
                row.CreatedAtUtc,
                row.SupersededAtUtc))
            .ToList();
    }
}
