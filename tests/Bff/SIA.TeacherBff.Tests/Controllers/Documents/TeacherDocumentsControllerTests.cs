using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SIA.TeacherBff.Clients.Documents;
using SIA.TeacherBff.Contracts.Documents;
using SIA.TeacherBff.Infrastructure.Errors;
using SIA.TeacherBff.Tests.Support;

namespace SIA.TeacherBff.Tests.Controllers.Documents;

public sealed class TeacherDocumentsControllerTests : IClassFixture<BffFactory>
{
    private static readonly Guid ProgramId = Guid.NewGuid();
    private static readonly Guid PeriodId = Guid.NewGuid();

    private readonly BffFactory _factory;

    public TeacherDocumentsControllerTests(BffFactory factory)
    {
        _factory = factory;
        _factory.DocumentsService.Reset(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task GetAll_WithoutToken_ShouldReturnUnauthorizedWithoutCallingDocuments()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/documents");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_factory.DocumentsService.Requests);
    }

    [Fact]
    public async Task GetAll_WithoutTeacherRole_ShouldReturnForbiddenWithoutCallingDocuments()
    {
        using var client = CreateClient();
        using var request = CreateRequest("/documents", _factory.CreateToken(Guid.NewGuid(), "DivisionHead"));

        var response = await client.SendAsync(request);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("FORBIDDEN", error?.Code);
        Assert.Empty(_factory.DocumentsService.Requests);
    }

    [Fact]
    public async Task GetAll_WithTeacher_ShouldPropagateContextAndAskOnlyForOwnDocuments()
    {
        var own = CreateDocument("AcademicLoadIndividual", "Current");
        _factory.DocumentsService.Reset(_ => JsonResponse(new[] { own }));

        var token = _factory.CreateToken(Guid.NewGuid(), "Teacher", "DivisionHead");
        var correlationId = Guid.NewGuid().ToString();
        using var client = CreateClient();
        using var request = CreateRequest($"/documents?academicPeriodId={PeriodId}&includeSuperseded=true", token, correlationId);

        var response = await client.SendAsync(request);
        var documents = await response.Content.ReadFromJsonAsync<List<TeacherDocumentResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = Assert.Single(documents!);
        Assert.Equal(own.DocumentId, document.DocumentId);
        Assert.Equal(ProgramId, document.EducationalProgramId);
        Assert.Equal(PeriodId, document.AcademicPeriodId);

        var forwarded = Assert.Single(_factory.DocumentsService.Requests);
        Assert.Equal($"/api/documents/me?academicPeriodId={PeriodId}&includeSuperseded=true", forwarded.PathAndQuery);
        Assert.Equal($"Bearer {token}", forwarded.Authorization);
        Assert.Equal(correlationId, forwarded.CorrelationId);
        Assert.Equal(correlationId, response.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task GetAll_WithoutFilters_ShouldCallDocumentsWithoutQuery()
    {
        _factory.DocumentsService.Reset(_ => JsonResponse(Array.Empty<DocumentDto>()));
        using var client = CreateClient();
        using var request = CreateRequest("/documents", _factory.CreateToken(Guid.NewGuid(), "Teacher"));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/api/documents/me", Assert.Single(_factory.DocumentsService.Requests).PathAndQuery);
    }

    [Fact]
    public async Task GetAll_WhenDocumentsFails_ShouldReturnNormalizedBadGateway()
    {
        _factory.DocumentsService.Reset(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = CreateClient();
        using var request = CreateRequest("/documents", _factory.CreateToken(Guid.NewGuid(), "Teacher"));

        var response = await client.SendAsync(request);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("INTERNAL_SERVICE_ERROR", error?.Code);
    }

    [Fact]
    public async Task Download_WithTeacher_ShouldReturnPdfFromDocuments()
    {
        var documentId = Guid.NewGuid();
        var pdf = "%PDF-1.7 prueba"u8.ToArray();
        _factory.DocumentsService.Reset(_ =>
        {
            var content = new ByteArrayContent(pdf);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = "oficio-carga.pdf" };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        });

        var token = _factory.CreateToken(Guid.NewGuid(), "Teacher");
        using var client = CreateClient();
        using var request = CreateRequest($"/documents/{documentId}/pdf", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("oficio-carga.pdf", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        Assert.Equal(pdf, await response.Content.ReadAsByteArrayAsync());

        var forwarded = Assert.Single(_factory.DocumentsService.Requests);
        Assert.Equal($"/api/documents/me/{documentId}/pdf", forwarded.PathAndQuery);
        Assert.Equal($"Bearer {token}", forwarded.Authorization);
    }

    [Fact]
    public async Task Download_WhenDocumentDoesNotExistOrIsNotOwned_ShouldReturnNormalizedNotFound()
    {
        var correlationId = Guid.NewGuid();
        using var client = CreateClient();
        using var request = CreateRequest($"/documents/{Guid.NewGuid()}/pdf", _factory.CreateToken(Guid.NewGuid(), "Teacher"), correlationId.ToString());

        var response = await client.SendAsync(request);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("RESOURCE_NOT_FOUND", error?.Code);
        Assert.Equal(correlationId, error?.CorrelationId);
    }

    [Fact]
    public async Task Download_WhenDocumentsReturnsConflict_ShouldReturnNormalizedConflict()
    {
        _factory.DocumentsService.Reset(_ => new HttpResponseMessage(HttpStatusCode.Conflict));
        using var client = CreateClient();
        using var request = CreateRequest($"/documents/{Guid.NewGuid()}/pdf", _factory.CreateToken(Guid.NewGuid(), "Teacher"));

        var response = await client.SendAsync(request);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CONFLICT", error?.Code);
    }

    [Fact]
    public async Task Download_WhenDocumentsIsUnavailable_ShouldReturnServiceUnavailable()
    {
        _factory.DocumentsService.Reset(_ => throw new HttpRequestException("Sin conexión."));
        using var client = CreateClient();
        using var request = CreateRequest($"/documents/{Guid.NewGuid()}/pdf", _factory.CreateToken(Guid.NewGuid(), "Teacher"));

        var response = await client.SendAsync(request);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("SERVICE_UNAVAILABLE", error?.Code);
    }

    [Fact]
    public async Task Download_WithoutToken_ShouldReturnUnauthorizedWithoutCallingDocuments()
    {
        using var client = CreateClient();

        var response = await client.GetAsync($"/documents/{Guid.NewGuid()}/pdf");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_factory.DocumentsService.Requests);
    }

    private static DocumentDto CreateDocument(string type, string status)
    {
        return new DocumentDto(Guid.NewGuid(), type, 1, status, ProgramId, PeriodId, null, DateTime.UtcNow, null);
    }

    private static HttpResponseMessage JsonResponse<T>(T body)
    {
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
    }

    private static HttpRequestMessage CreateRequest(string path, string token, string? correlationId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (correlationId is not null)
        {
            request.Headers.Add("X-Correlation-Id", correlationId);
        }

        return request;
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }
}
