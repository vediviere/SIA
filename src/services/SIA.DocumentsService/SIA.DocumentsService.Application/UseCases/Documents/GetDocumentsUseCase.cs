using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Documents;

namespace SIA.DocumentsService.Application.UseCases.Documents;

/// <summary>
/// Oficios que el usuario puede consultar (PLAN-09, sección 7): el docente, sus oficios individuales; el Jefe de
/// División, los individuales y generales de los programas que tiene asociados. Incluye periodos anteriores
/// (RF-14) y, si se pide, las versiones reemplazadas (RF-21).
/// </summary>
public sealed class GetDocumentsUseCase
{
    private readonly IDocumentQueries _queries;

    public GetDocumentsUseCase(IDocumentQueries queries)
    {
        _queries = queries;
    }

    public async Task<IReadOnlyList<DocumentResponse>> ExecuteAsync(
        DocumentViewer viewer,
        Guid? academicPeriodId,
        bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        if (!viewer.IsTeacher && !viewer.IsDivisionHead)
        {
            return [];
        }

        var scope = (await _queries.GetAccessScopeAsync(viewer.UserId, cancellationToken)).RestrictTo(viewer);

        if (scope.IsEmpty)
        {
            return [];
        }

        return await _queries.ListAsync(scope, academicPeriodId, includeSuperseded, cancellationToken);
    }
}
