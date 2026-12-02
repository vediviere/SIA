using Microsoft.EntityFrameworkCore;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Letterheads;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.Queries;

/// <summary>
/// Consultas de solo lectura; el filtro global limita todo al tenant actual (ADR-03).
/// </summary>
public sealed class LetterheadQueries : ILetterheadQueries
{
    private readonly DocumentsDbContext _dbContext;

    public LetterheadQueries(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<LetterheadResponse>> ListAsync(CancellationToken cancellationToken)
    {
        return await ProjectWithoutImages(_dbContext.Letterheads.AsNoTracking().OrderByDescending(letterhead => letterhead.ValidFrom))
            .ToListAsync(cancellationToken);
    }

    public Task<LetterheadResponse?> GetEffectiveAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var query = _dbContext.Letterheads
            .AsNoTracking()
            .Where(letterhead => letterhead.ValidFrom <= date)
            .OrderByDescending(letterhead => letterhead.ValidFrom);

        return ProjectWithoutImages(query).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<LetterheadImageDto?> GetImageAsync(Guid letterheadId, LetterheadImageKind kind, CancellationToken cancellationToken)
    {
        var query = _dbContext.Letterheads.AsNoTracking().Where(letterhead => letterhead.Id == letterheadId);

        return kind == LetterheadImageKind.Header
            ? query
                .Select(letterhead => new LetterheadImageDto(letterhead.HeaderImage.Content, letterhead.HeaderImage.ContentType))
                .FirstOrDefaultAsync(cancellationToken)
            : query
                .Where(letterhead => letterhead.FooterImage != null)
                .Select(letterhead => new LetterheadImageDto(letterhead.FooterImage!.Content, letterhead.FooterImage.ContentType))
                .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<CurrentAcademicPeriodResponse?> GetCurrentAcademicPeriodAsync(DateOnly date, CancellationToken cancellationToken)
    {
        return _dbContext.AcademicPeriodReferences
            .AsNoTracking()
            .Where(period => period.IsActive && period.StartDate <= date && period.EndDate >= date)
            .OrderByDescending(period => period.StartDate)
            .Select(period => new CurrentAcademicPeriodResponse(period.Id, period.Code, period.Name, period.StartDate, period.EndDate))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static IQueryable<LetterheadResponse> ProjectWithoutImages(IQueryable<Letterhead> query)
    {
        return query.Select(letterhead => new LetterheadResponse(
            letterhead.Id,
            letterhead.ValidFrom,
            letterhead.InstitutionName,
            letterhead.Place,
            letterhead.HeaderImage.ContentType,
            letterhead.FooterImage != null,
            letterhead.UploadedByUserId,
            letterhead.CreatedAtUtc));
    }
}
