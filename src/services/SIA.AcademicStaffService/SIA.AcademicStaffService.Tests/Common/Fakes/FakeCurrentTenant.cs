using SIA.BuildingBlocks.Application.Tenancy;

namespace SIA.AcademicStaffService.Tests.Common.Fakes;

public sealed class FakeCurrentTenant : ICurrentTenant
{
    public FakeCurrentTenant(Guid? tenantId)
    {
        TenantId = tenantId;
    }

    public Guid? TenantId { get; set; }
}
