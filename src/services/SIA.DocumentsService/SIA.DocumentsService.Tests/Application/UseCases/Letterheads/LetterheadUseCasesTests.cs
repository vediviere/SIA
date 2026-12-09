using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.UseCases.Letterheads;
using SIA.DocumentsService.Contracts.Responses.Letterheads;
using SIA.DocumentsService.Tests.Common;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Application.UseCases.Letterheads;

public sealed class LetterheadUseCasesTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 9, 15, 12, 0, 0, TimeSpan.Zero));

    private static readonly CurrentAcademicPeriodResponse CurrentPeriod =
        new(Guid.NewGuid(), "2026-2", "Agosto-Diciembre 2026", new DateOnly(2026, 8, 10), new DateOnly(2026, 12, 18));

    [Fact]
    public async Task ExecuteAsync_WithValidData_ShouldCreateLetterheadForTenantAndUser()
    {
        var dataStore = new FakeLetterheadDataStore();
        var useCase = new CreateLetterheadUseCase(dataStore, Clock);

        var response = await useCase.ExecuteAsync(CreateCommand(new DateOnly(2026, 8, 10)), CancellationToken.None);

        var saved = Assert.Single(dataStore.Letterheads);
        Assert.Equal(TenantId, saved.TenantId);
        Assert.Equal(UserId, saved.UploadedByUserId);
        Assert.Equal(Clock.GetUtcNow().UtcDateTime, saved.CreatedAtUtc);
        Assert.Equal(saved.Id, response.LetterheadId);
        Assert.Equal("image/png", response.HeaderImageContentType);
        Assert.False(response.HasFooterImage);
    }

    [Fact]
    public async Task ExecuteAsync_WhenValidFromAlreadyExists_ShouldThrowConflict()
    {
        var dataStore = new FakeLetterheadDataStore();
        var useCase = new CreateLetterheadUseCase(dataStore, Clock);
        await useCase.ExecuteAsync(CreateCommand(new DateOnly(2026, 8, 10)), CancellationToken.None);

        await Assert.ThrowsAsync<DuplicateLetterheadException>(() =>
            useCase.ExecuteAsync(CreateCommand(new DateOnly(2026, 8, 10)), CancellationToken.None));

        Assert.Single(dataStore.Letterheads);
    }

    [Fact]
    public async Task Status_WithoutLetterhead_ShouldRequireUpdate()
    {
        var queries = new FakeLetterheadQueries { CurrentPeriod = CurrentPeriod };

        var status = await new GetLetterheadStatusUseCase(queries, Clock).ExecuteAsync(CancellationToken.None);

        Assert.True(status.RequiresUpdate);
        Assert.Null(status.EffectiveLetterhead);
    }

    [Fact]
    public async Task Status_WhenEffectiveLetterheadIsFromPreviousPeriod_ShouldRequireUpdate()
    {
        var queries = new FakeLetterheadQueries { CurrentPeriod = CurrentPeriod };
        queries.Letterheads.Add(CreateResponse(new DateOnly(2026, 1, 15)));

        var status = await new GetLetterheadStatusUseCase(queries, Clock).ExecuteAsync(CancellationToken.None);

        Assert.True(status.RequiresUpdate);
        Assert.Equal(CurrentPeriod, status.CurrentAcademicPeriod);
        Assert.Equal(new DateOnly(2026, 1, 15), status.EffectiveLetterhead!.ValidFrom);
    }

    [Fact]
    public async Task Status_WhenCurrentPeriodHasItsLetterhead_ShouldNotRequireUpdate()
    {
        var queries = new FakeLetterheadQueries { CurrentPeriod = CurrentPeriod };
        queries.Letterheads.Add(CreateResponse(new DateOnly(2026, 1, 15)));
        queries.Letterheads.Add(CreateResponse(new DateOnly(2026, 8, 10)));
        // Uno futuro no debe tomarse como vigente.
        queries.Letterheads.Add(CreateResponse(new DateOnly(2027, 1, 15)));

        var status = await new GetLetterheadStatusUseCase(queries, Clock).ExecuteAsync(CancellationToken.None);

        Assert.False(status.RequiresUpdate);
        Assert.Equal(new DateOnly(2026, 8, 10), status.EffectiveLetterhead!.ValidFrom);
    }

    [Fact]
    public async Task Status_WithoutCurrentPeriod_ShouldNotRequireUpdate()
    {
        var queries = new FakeLetterheadQueries();
        queries.Letterheads.Add(CreateResponse(new DateOnly(2026, 1, 15)));

        var status = await new GetLetterheadStatusUseCase(queries, Clock).ExecuteAsync(CancellationToken.None);

        Assert.False(status.RequiresUpdate);
        Assert.Null(status.CurrentAcademicPeriod);
    }

    [Fact]
    public async Task GetImage_WhenFooterIsMissing_ShouldThrowImageNotFound()
    {
        var queries = new FakeLetterheadQueries();
        var letterheadId = Guid.NewGuid();
        queries.Images[(letterheadId, LetterheadImageKind.Header)] = new LetterheadImageDto(TestImages.Png, "image/png");
        var useCase = new GetLetterheadImageUseCase(queries);

        await Assert.ThrowsAsync<LetterheadImageNotFoundException>(() =>
            useCase.ExecuteAsync(letterheadId, LetterheadImageKind.Footer, CancellationToken.None));
    }

    [Fact]
    public async Task GetImage_WhenLetterheadDoesNotExist_ShouldThrowNotFound()
    {
        var useCase = new GetLetterheadImageUseCase(new FakeLetterheadQueries());

        await Assert.ThrowsAsync<LetterheadNotFoundException>(() =>
            useCase.ExecuteAsync(Guid.NewGuid(), LetterheadImageKind.Header, CancellationToken.None));
    }

    private static CreateLetterheadCommand CreateCommand(DateOnly validFrom)
    {
        return new CreateLetterheadCommand(TenantId, validFrom, "Instituto Tecnológico", "Ciudad de México", TestImages.Png, null, UserId);
    }

    private static LetterheadResponse CreateResponse(DateOnly validFrom)
    {
        return new LetterheadResponse(Guid.NewGuid(), validFrom, "Instituto", "CDMX", "image/png", false, UserId, DateTime.UtcNow);
    }
}
