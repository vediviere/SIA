using Microsoft.AspNetCore.Mvc;
using SIA.AdminBff.Clients.Scheduling.Clients;
using SIA.AdminBff.Clients.Scheduling.Dtos.Load;
using SIA.AdminBff.Clients.Scheduling.Dtos.Proposal;
using SIA.AdminBff.Clients.Scheduling.Dtos.SupportHour;
using SIA.AdminBff.Clients.Scheduling.Dtos.TeacherCandidate;
using SIA.AdminBff.Contracts.Scheduling.Requests;
using SIA.AdminBff.Contracts.Scheduling.Responses;
using SIA.AdminBff.Controllers.Scheduling;

namespace SIA.AdminBff.Tests.Controllers.Scheduling;

public sealed class LoadsControllerTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_ShouldForwardHoursAndReturnCreatedLoad()
    {
        // Arrange
        var proposalId = Guid.NewGuid();
        var request = new CreateLoadRequest
        {
            TeacherId = Guid.NewGuid(),
            DivisionHeadId = Guid.NewGuid(),
            AcademicPeriodId = Guid.NewGuid(),
            OfficialLetterNumber = "OF-2027-001",
            ProposedDate = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            ClassHours = 18,
            SupportHours = 2,
            AssignmentDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var client = new SchedulingClientFake();
        var controller = new LoadsController(client);

        // Act
        var result = await controller.CreateAsync(proposalId, request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        var response = Assert.IsType<LoadResponse>(objectResult.Value);

        Assert.Equal(201, objectResult.StatusCode);
        Assert.Equal(18, response.ClassHours);
        Assert.Equal(2, response.SupportHours);

        var sent = Assert.IsType<LoadCreateDto>(client.CreatedLoad);
        Assert.Equal(proposalId, sent.ProposalId);
        Assert.Equal(request.TeacherId, sent.TeacherId);
        Assert.Equal(request.DivisionHeadId, sent.DivisionHeadId);
        Assert.Equal(request.AcademicPeriodId, sent.AcademicPeriodId);
        Assert.Equal(request.OfficialLetterNumber, sent.OfficialLetterNumber);
        Assert.Equal(request.ProposedDate, sent.ProposedDate);
        Assert.Equal(request.ClassHours, sent.ClassHours);
        Assert.Equal(request.SupportHours, sent.SupportHours);
        Assert.Equal(request.AssignmentDate, sent.AssignmentDate);
    }

    private sealed class SchedulingClientFake : ISchedulingClient
    {
        public LoadCreateDto? CreatedLoad { get; private set; }

        public Task<LoadDto> CreateLoadAsync(LoadCreateDto request, CancellationToken cancellationToken)
        {
            CreatedLoad = request;

            return Task.FromResult(new LoadDto
            {
                Id = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                ProposalId = request.ProposalId,
                TeacherId = request.TeacherId,
                DivisionHeadId = request.DivisionHeadId,
                AcademicPeriodId = request.AcademicPeriodId,
                OfficialLetterNumber = request.OfficialLetterNumber,
                ProposedDate = request.ProposedDate,
                ClassHours = request.ClassHours,
                SupportHours = request.SupportHours,
                AssignmentDate = request.AssignmentDate,
                Status = true,
                CreatedAtUtc = DateTime.UtcNow,
                CorrelationId = Guid.NewGuid()
            });
        }

        public Task<ProposalDto> CreateProposalAsync(Guid educationalProgramId, Guid academicPeriodId, Guid divisionHeadId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<ProposalDto> SubmitForReviewAsync(Guid proposalId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<TeacherCandidateDto>> GetTeacherCandidatesAsync(Guid educationalProgramId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<LoadDto> UpdateLoadAsync(Guid loadId, LoadUpdateDto request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<SupportHourDto> CreateSupportHourAsync(SupportHourCreateDto request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<SupportHourDto> UpdateSupportHourAsync(Guid supportHourId, SupportHourUpdateDto request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
