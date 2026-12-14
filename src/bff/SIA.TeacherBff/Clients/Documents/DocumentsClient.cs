using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using SIA.TeacherBff.Configuration;
using SIA.TeacherBff.Infrastructure.Errors;

namespace SIA.TeacherBff.Clients.Documents;

public sealed class DocumentsClient : IDocumentsClient
{
    // Alcance de docente: no incluye lo que la cuenta vea como Jefe de División.
    private const string DocumentsPath = "api/documents/me";
    private const string PdfContentType = "application/pdf";

    private readonly HttpClient _httpClient;

    public DocumentsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(
        Guid? academicPeriodId,
        bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        var query = new List<string>();

        if (academicPeriodId.HasValue)
        {
            query.Add($"academicPeriodId={academicPeriodId.Value}");
        }

        if (includeSuperseded)
        {
            query.Add("includeSuperseded=true");
        }

        var path = query.Count == 0 ? DocumentsPath : $"{DocumentsPath}?{string.Join('&', query)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureInternalSuccess(ServiceConfig.Documents);

        return await response.Content.ReadFromJsonAsync<IReadOnlyList<DocumentDto>>(cancellationToken) ?? [];
    }

    public async Task<DocumentFileDto?> DownloadAsync(Guid documentId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{DocumentsPath}/{documentId}/pdf");
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureInternalSuccess(ServiceConfig.Documents);

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var disposition = response.Content.Headers.ContentDisposition;
        var fileName = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"');

        return new DocumentFileDto(
            content,
            response.Content.Headers.ContentType?.MediaType ?? PdfContentType,
            string.IsNullOrWhiteSpace(fileName) ? DefaultFileName(documentId) : fileName);
    }

    private static string DefaultFileName(Guid documentId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"oficio-{documentId}.pdf");
    }
}
