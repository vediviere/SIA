using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Domain;

public sealed class DocumentContentTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("", 1)]
    [InlineData("   ", 1)]
    [InlineData("{}", 0)]
    public void Create_WithInvalidSnapshotOrTemplate_ShouldThrow(string snapshot, int templateVersion)
    {
        Assert.ThrowsAny<ArgumentException>(() => new DocumentContent(snapshot, templateVersion, Guid.NewGuid()));
    }

    [Fact]
    public void Create_WithoutLetterhead_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => new DocumentContent("{}", 1, Guid.Empty));
    }

    [Fact]
    public void EachVersion_ShouldKeepItsOwnContent()
    {
        var firstContent = new DocumentContent("{\"v\":1}", 1, Guid.NewGuid());
        var secondContent = new DocumentContent("{\"v\":2}", 2, Guid.NewGuid());

        var first = Document.CreateFirstVersion(Guid.NewGuid(), DocumentType.AcademicLoadIndividual, "AcademicLoad", Guid.NewGuid(), SampleDocumentData.ScopeFor(DocumentType.AcademicLoadIndividual), firstContent, Guid.NewGuid(), Now);
        var second = first.CreateNextVersion(secondContent, Guid.NewGuid(), Now.AddDays(1));

        Assert.Equal("{\"v\":1}", first.DataSnapshot);
        Assert.Equal(1, first.TemplateVersion);
        Assert.Equal(firstContent.LetterheadId, first.LetterheadId);
        Assert.Equal("{\"v\":2}", second.DataSnapshot);
        Assert.Equal(2, second.TemplateVersion);
        Assert.Equal(secondContent.LetterheadId, second.LetterheadId);
    }
}
