using SIA.NotificationsService.Infrastructure.Persistence.Entities;

namespace SIA.NotificationsService.Tests.Infrastructure.Persistence.Entities;

public sealed class InboxMessageTests
{
    [Fact]
    public void MarkAsFailed_WhenMessageIsPending_ShouldIncrementRetryAndStoreError()
    {
        var message = CreateMessage();
        const string error = "Error de procesamiento.";

        message.MarkAsFailed(error);

        Assert.Equal(1, message.RetryCount);
        Assert.Equal(error, message.Error);
        Assert.Null(message.ProcessedAtUtc);
    }

    [Fact]
    public void MarkAsFailed_WhenMessageIsProcessed_ShouldThrowAndPreserveState()
    {
        var message = CreateMessage();
        message.MarkAsFailed("Error previo.");
        message.MarkAsProcessed();

        var retryCount = message.RetryCount;
        var error = message.Error;
        var processedAtUtc = message.ProcessedAtUtc;

        var exception = Assert.Throws<InvalidOperationException>(() => message.MarkAsFailed("Nuevo error."));

        Assert.Equal("Un mensaje procesado no puede marcarse como fallido.", exception.Message);
        Assert.Equal(retryCount, message.RetryCount);
        Assert.Equal(error, message.Error);
        Assert.Equal(processedAtUtc, message.ProcessedAtUtc);
    }

    private static InboxMessage CreateMessage()
    {
        return new InboxMessage(
            Guid.NewGuid(),
            "AcademicLoadApprovedIntegrationEvent.v1",
            "SIA.SchedulingService",
            Guid.NewGuid(),
            Guid.NewGuid());
    }
}
