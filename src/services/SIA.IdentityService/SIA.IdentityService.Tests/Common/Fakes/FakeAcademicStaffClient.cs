using SIA.IdentityService.Application.Interfaces.ExternalServices;
using SIA.IdentityService.Contracts.Responses.Users;

namespace SIA.IdentityService.Tests.Common.Fakes;

public sealed class FakeAcademicStaffClient : IAcademicStaffClient
{
    public bool LinkedResult { get; set; } = true;

    public int LinkCallCount { get; private set; }
    public int UnlinkCallCount { get; private set; }

    public Guid? LastPersonId { get; private set; }
    public Guid? LastUserId { get; private set; }
    public string? LastEmail { get; private set; }
    public Guid? LastCorrelationId { get; private set; }

    public Task<LinkStaffProfileResponse> LinkAccountAsync(Guid personId, Guid userId, string email, Guid correlationId, CancellationToken cancellationToken)
    {
        LinkCallCount++;
        LastPersonId = personId;
        LastUserId = userId;
        LastEmail = email;
        LastCorrelationId = correlationId;

        return Task.FromResult(new LinkStaffProfileResponse
        {
            PersonId = personId,
            UserId = userId,
            Linked = LinkedResult
        });
    }

    public Task UnlinkAccountAsync(Guid personId, Guid userId, Guid correlationId, CancellationToken cancellationToken)
    {
        UnlinkCallCount++;
        LastPersonId = personId;
        LastUserId = userId;
        LastCorrelationId = correlationId;

        return Task.CompletedTask;
    }
}
