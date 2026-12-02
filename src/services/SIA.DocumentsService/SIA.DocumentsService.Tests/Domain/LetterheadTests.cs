using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Domain;

public sealed class LetterheadTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateOnly ValidFrom = new(2026, 8, 1);
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithPngHeader_ShouldDetectContentTypeAndTrimTexts()
    {
        var letterhead = Letterhead.Create(TenantId, ValidFrom, " Instituto Tecnológico ", " Ciudad de México ", TestImages.Png, null, UserId, Now);

        Assert.Equal(TenantId, letterhead.TenantId);
        Assert.Equal("Instituto Tecnológico", letterhead.InstitutionName);
        Assert.Equal("Ciudad de México", letterhead.Place);
        Assert.Equal(LetterheadImage.PngContentType, letterhead.HeaderImage.ContentType);
        Assert.Null(letterhead.FooterImage);
    }

    [Fact]
    public void Create_WithJpegFooter_ShouldKeepFooter()
    {
        var letterhead = Letterhead.Create(TenantId, ValidFrom, "Instituto", "CDMX", TestImages.Png, TestImages.Jpeg, UserId, Now);

        Assert.Equal(LetterheadImage.JpegContentType, letterhead.FooterImage!.ContentType);
    }

    [Theory]
    [MemberData(nameof(InvalidImages))]
    public void Create_WithInvalidImage_ShouldThrow(byte[]? image)
    {
        Assert.Throws<ArgumentException>(() =>
            Letterhead.Create(TenantId, ValidFrom, "Instituto", "CDMX", image!, null, UserId, Now));
    }

    [Fact]
    public void Create_WithInvalidFooter_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Letterhead.Create(TenantId, ValidFrom, "Instituto", "CDMX", TestImages.Png, TestImages.Gif, UserId, Now));
    }

    [Theory]
    [InlineData("", "CDMX")]
    [InlineData("Instituto", " ")]
    public void Create_WithoutRequiredText_ShouldThrow(string institutionName, string place)
    {
        Assert.Throws<ArgumentException>(() =>
            Letterhead.Create(TenantId, ValidFrom, institutionName, place, TestImages.Png, null, UserId, Now));
    }

    [Fact]
    public void Create_WithoutTenantOrUser_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Letterhead.Create(Guid.Empty, ValidFrom, "Instituto", "CDMX", TestImages.Png, null, UserId, Now));
        Assert.Throws<ArgumentException>(() =>
            Letterhead.Create(TenantId, ValidFrom, "Instituto", "CDMX", TestImages.Png, null, Guid.Empty, Now));
    }

    [Fact]
    public void Create_WithoutValidFrom_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Letterhead.Create(TenantId, default, "Instituto", "CDMX", TestImages.Png, null, UserId, Now));
    }

    public static TheoryData<byte[]?> InvalidImages() => new()
    {
        null,
        Array.Empty<byte>(),
        TestImages.Gif,
        TestImages.Text,
        TestImages.OversizedPng()
    };
}
