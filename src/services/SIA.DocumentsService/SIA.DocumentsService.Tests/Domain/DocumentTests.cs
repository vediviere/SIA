using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Tests.Domain;

public sealed class DocumentTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DocumentContent Content = new("{\"schemaVersion\":1}", 1, Guid.NewGuid());

    [Fact]
    public void CreateFirstVersion_WithValidData_ShouldCreateCurrentVersionOne()
    {
        var tenantId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var document = Document.CreateFirstVersion(tenantId, DocumentType.AcademicLoadIndividual, " AcademicLoad ", sourceId, Content, correlationId, Now);

        Assert.NotEqual(Guid.Empty, document.Id);
        Assert.Equal(tenantId, document.TenantId);
        Assert.Equal(DocumentType.AcademicLoadIndividual, document.DocumentType);
        Assert.Equal("AcademicLoad", document.SourceType);
        Assert.Equal(sourceId, document.SourceId);
        Assert.Equal(1, document.Version);
        Assert.Equal(DocumentStatus.Current, document.Status);
        Assert.Equal(correlationId, document.CorrelationId);
        Assert.Equal(Now, document.CreatedAtUtc);
        Assert.Null(document.SupersededAtUtc);
    }

    [Fact]
    public void CreateNextVersion_ShouldSupersedeCurrentAndKeepSameSource()
    {
        var first = CreateDocument();
        var later = Now.AddDays(3);
        var correlationId = Guid.NewGuid();

        var second = first.CreateNextVersion(Content, correlationId, later);

        Assert.Equal(DocumentStatus.Superseded, first.Status);
        Assert.Equal(later, first.SupersededAtUtc);
        Assert.Equal(2, second.Version);
        Assert.Equal(DocumentStatus.Current, second.Status);
        Assert.Equal(first.TenantId, second.TenantId);
        Assert.Equal(first.DocumentType, second.DocumentType);
        Assert.Equal(first.SourceType, second.SourceType);
        Assert.Equal(first.SourceId, second.SourceId);
        Assert.Equal(correlationId, second.CorrelationId);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void CreateNextVersion_FromSupersededVersion_ShouldThrow()
    {
        var first = CreateDocument();
        first.CreateNextVersion(Content, Guid.NewGuid(), Now.AddDays(1));

        Assert.Throws<InvalidOperationException>(() => first.CreateNextVersion(Content, Guid.NewGuid(), Now.AddDays(2)));
    }

    [Fact]
    public void CreateFirstVersion_WithEmptyTenant_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Document.CreateFirstVersion(Guid.Empty, DocumentType.AcademicLoadGeneral, "AcademicLoad", Guid.NewGuid(), Content, Guid.NewGuid(), Now));
    }

    [Fact]
    public void CreateFirstVersion_WithUndefinedType_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Document.CreateFirstVersion(Guid.NewGuid(), (DocumentType)99, "AcademicLoad", Guid.NewGuid(), Content, Guid.NewGuid(), Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFirstVersion_WithoutSourceType_ShouldThrow(string sourceType)
    {
        Assert.Throws<ArgumentException>(() =>
            Document.CreateFirstVersion(Guid.NewGuid(), DocumentType.AcademicLoadGeneral, sourceType, Guid.NewGuid(), Content, Guid.NewGuid(), Now));
    }

    [Fact]
    public void CreateFirstVersion_WithTooLongSourceType_ShouldThrow()
    {
        var sourceType = new string('x', Document.SourceTypeMaxLength + 1);

        Assert.Throws<ArgumentException>(() =>
            Document.CreateFirstVersion(Guid.NewGuid(), DocumentType.AcademicLoadGeneral, sourceType, Guid.NewGuid(), Content, Guid.NewGuid(), Now));
    }

    [Fact]
    public void CreateFirstVersion_WithEmptySourceId_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Document.CreateFirstVersion(Guid.NewGuid(), DocumentType.AcademicLoadGeneral, "AcademicLoad", Guid.Empty, Content, Guid.NewGuid(), Now));
    }

    [Fact]
    public void CreateFirstVersion_WithEmptyCorrelationId_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Document.CreateFirstVersion(Guid.NewGuid(), DocumentType.AcademicLoadGeneral, "AcademicLoad", Guid.NewGuid(), Content, Guid.Empty, Now));
    }

    private static Document CreateDocument()
    {
        return Document.CreateFirstVersion(Guid.NewGuid(), DocumentType.AcademicLoadIndividual, "AcademicLoad", Guid.NewGuid(), Content, Guid.NewGuid(), Now);
    }
}
