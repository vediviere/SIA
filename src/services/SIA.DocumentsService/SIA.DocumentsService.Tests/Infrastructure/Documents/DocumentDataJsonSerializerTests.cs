using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Infrastructure.Documents;

public sealed class DocumentDataJsonSerializerTests
{
    private readonly DocumentDataJsonSerializer _serializer = new();

    [Fact]
    public void RoundTrip_ShouldKeepAllData()
    {
        var original = SampleDocumentData.Individual();

        var json = _serializer.Serialize(original);
        var restored = _serializer.Deserialize(json);

        Assert.Equal(original.SchemaVersion, restored.SchemaVersion);
        Assert.Equal(original.DocumentType, restored.DocumentType);
        Assert.Equal(original.IssuedOn, restored.IssuedOn);
        Assert.Equal(original.Institution, restored.Institution);
        Assert.Equal(original.Period, restored.Period);
        Assert.Equal(original.Program, restored.Program);
        Assert.Equal(original.DivisionHead, restored.DivisionHead);
        Assert.Equal(original.Teacher, restored.Teacher);
        Assert.Equal(original.Subjects, restored.Subjects);
        Assert.Equal(original.SupportActivities, restored.SupportActivities);
        Assert.Equal(original.CalculateTotals(), restored.CalculateTotals());
    }

    [Fact]
    public void Serialize_ShouldWriteEnumsAsText()
    {
        var json = _serializer.Serialize(SampleDocumentData.General());

        Assert.Contains("\"AcademicLoadGeneral\"", json);
    }

    [Fact]
    public void Deserialize_WithInvalidStoredData_ShouldThrow()
    {
        var json = _serializer.Serialize(SampleDocumentData.Individual()).Replace("\"theoryHours\":3", "\"theoryHours\":-3");

        Assert.ThrowsAny<Exception>(() => _serializer.Deserialize(json));
    }

    [Fact]
    public void Deserialize_WithUnknownSchemaVersion_ShouldThrow()
    {
        var json = _serializer.Serialize(SampleDocumentData.Individual())
            .Replace($"\"schemaVersion\":{AcademicLoadDocumentData.CurrentSchemaVersion}", "\"schemaVersion\":99");

        Assert.Throws<InvalidOperationException>(() => _serializer.Deserialize(json));
    }
}
