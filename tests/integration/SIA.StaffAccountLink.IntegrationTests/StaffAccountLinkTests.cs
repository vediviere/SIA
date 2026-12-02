using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.IdentityService.Domain.Entities;
using SIA.StaffAccountLink.IntegrationTests.Infrastructure;

namespace SIA.StaffAccountLink.IntegrationTests;

/// <summary>
/// Paso 7 del PLAN-11: vínculo cuenta–perfil de extremo a extremo entre IdentityService y AcademicStaffService
/// (criterios de aceptación de la sección 11).
/// </summary>
public sealed class StaffAccountLinkTests
{
    private const string Email = "docente@institucion.edu";

    [Fact]
    public async Task Link_WithEligibleAccountAndPerson_ShouldLinkAndPublishEvent()
    {
        // Criterios 1 y 5.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");
        var personId = await SeedPersonAsync(environment, tenantId);
        var correlationId = Guid.NewGuid();

        var response = await LinkAsync(environment, tenantId, userId, personId, correlationId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LinkResponse>();
        Assert.Equal(new LinkResponse(userId, personId, true), body);
        Assert.Equal(userId, await GetLinkedUserIdAsync(environment, tenantId, personId));

        var events = await GetEventsAsync(environment, tenantId);
        var linked = Assert.Single(events, message => message.EventType == AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1);
        Assert.Equal(correlationId, linked.CorrelationId);

        // Los roles de la cuenta no cambian.
        Assert.Equal(["Teacher"], await GetActiveRoleCodesAsync(environment, userId));
    }

    [Fact]
    public async Task Link_WithAccountOfAnotherTenant_ShouldReturn404WithoutChanges()
    {
        // Criterio 2.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userOfOtherTenant = await SeedAccountAsync(environment, Guid.NewGuid(), "Teacher");
        var personId = await SeedPersonAsync(environment, tenantId);

        var response = await LinkAsync(environment, tenantId, userOfOtherTenant, personId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, tenantId, personId));
    }

    [Fact]
    public async Task Link_WithPersonOfAnotherTenant_ShouldReturn404WithoutChanges()
    {
        // Criterio 2.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");
        var personOfOtherTenant = await SeedPersonAsync(environment, otherTenantId);

        var response = await LinkAsync(environment, tenantId, userId, personOfOtherTenant);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, otherTenantId, personOfOtherTenant));
    }

    [Fact]
    public async Task DirectCallToAcademicStaff_WithoutServiceKey_ShouldReturn403()
    {
        // Criterio 3: el administrador no puede saltarse IdentityService.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var personId = await SeedPersonAsync(environment, tenantId);
        var client = environment.CreateAcademicStaffClient(StaffLinkEnvironment.CreateAdministratorToken(tenantId));

        var link = await client.PutAsJsonAsync($"/api/internal/persons/{personId}/account-link", new { userId = Guid.NewGuid(), email = Email });
        var unlink = await client.DeleteAsync($"/api/internal/persons/{personId}/account-link/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, link.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, unlink.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, tenantId, personId));
    }

    [Fact]
    public async Task StaffProfileMe_AfterLink_ShouldReturnTeacherId()
    {
        // Criterio 4.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");
        var personId = await SeedPersonAsync(environment, tenantId);
        var teacherId = await SeedTeacherAsync(environment, tenantId, personId);
        await LinkAsync(environment, tenantId, userId, personId);

        var client = environment.CreateAcademicStaffClient(StaffLinkEnvironment.CreateUserToken(tenantId, userId, "Teacher"));
        var profile = await client.GetFromJsonAsync<ProfileResponse>("/api/internal/staff-profiles/me");

        Assert.NotNull(profile);
        Assert.Equal(personId, profile.PersonId);
        Assert.Equal(teacherId, profile.TeacherId);
    }

    [Theory]
    [InlineData(AccountState.Locked)]
    [InlineData(AccountState.Inactive)]
    [InlineData(AccountState.WithoutStaffRole)]
    public async Task Link_WithIneligibleAccount_ShouldReturn409WithoutChanges(AccountState state)
    {
        // Criterio 6.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, state == AccountState.WithoutStaffRole ? "Administrator" : "Teacher", state);
        var personId = await SeedPersonAsync(environment, tenantId);

        var response = await LinkAsync(environment, tenantId, userId, personId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, tenantId, personId));
    }

    [Fact]
    public async Task Link_WithInactivePerson_ShouldReturn409()
    {
        // Criterio 7.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");
        var personId = await SeedPersonAsync(environment, tenantId, active: false);

        var response = await LinkAsync(environment, tenantId, userId, personId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, tenantId, personId));
    }

    [Fact]
    public async Task Link_Repeated_ShouldReturnNotLinkedWithoutSecondEvent()
    {
        // Criterio 8.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");
        var personId = await SeedPersonAsync(environment, tenantId);
        await LinkAsync(environment, tenantId, userId, personId);

        var response = await LinkAsync(environment, tenantId, userId, personId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await response.Content.ReadFromJsonAsync<LinkResponse>())!.Linked);
        Assert.Single(await GetEventsAsync(environment, tenantId));
    }

    [Fact]
    public async Task Unlink_ThenLinkAgain_ShouldPublishBothEvents()
    {
        // Criterio 9.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");
        var personId = await SeedPersonAsync(environment, tenantId);
        await LinkAsync(environment, tenantId, userId, personId);
        var client = environment.CreateIdentityClient(StaffLinkEnvironment.CreateAdministratorToken(tenantId));

        var unlink = await client.DeleteAsync($"/api/users/{userId}/staff-profile/{personId}");

        Assert.Equal(HttpStatusCode.NoContent, unlink.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, tenantId, personId));

        var relink = await LinkAsync(environment, tenantId, userId, personId);

        Assert.Equal(HttpStatusCode.OK, relink.StatusCode);
        Assert.True((await relink.Content.ReadFromJsonAsync<LinkResponse>())!.Linked);
        Assert.Equal(
            [
                AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1,
                AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
                AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1
            ],
            (await GetEventsAsync(environment, tenantId)).OrderBy(message => message.OccurredAtUtc).Select(message => message.EventType));
    }

    [Fact]
    public async Task Link_WhenAcademicStaffIsUnreachable_ShouldReturn503()
    {
        // Criterio 10.
        await using var environment = await StaffLinkEnvironment.StartAsync(academicStaffReachable: false);
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher");

        var response = await LinkAsync(environment, tenantId, userId, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Link_WhenEmailDiffers_ShouldReturn409WithoutChanges()
    {
        // Criterio 12.
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var userId = await SeedAccountAsync(environment, tenantId, "Teacher", email: "otra.cuenta@institucion.edu");
        var personId = await SeedPersonAsync(environment, tenantId);

        var response = await LinkAsync(environment, tenantId, userId, personId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Null(await GetLinkedUserIdAsync(environment, tenantId, personId));
        Assert.Empty(await GetEventsAsync(environment, tenantId));
    }

    [Fact]
    public async Task Link_WithoutUsersManagePermission_ShouldReturn403()
    {
        await using var environment = await StaffLinkEnvironment.StartAsync();
        var tenantId = Guid.NewGuid();
        var client = environment.CreateIdentityClient(StaffLinkEnvironment.CreateAdministratorToken(tenantId, withPermission: false));

        var response = await client.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}/staff-profile", new { personId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public enum AccountState
    {
        Active,
        Locked,
        Inactive,
        WithoutStaffRole
    }

    private static async Task<HttpResponseMessage> LinkAsync(
        StaffLinkEnvironment environment,
        Guid tenantId,
        Guid userId,
        Guid personId,
        Guid? correlationId = null)
    {
        var client = environment.CreateIdentityClient(StaffLinkEnvironment.CreateAdministratorToken(tenantId));
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/users/{userId}/staff-profile")
        {
            Content = JsonContent.Create(new { personId })
        };
        request.Headers.Add("X-Correlation-Id", (correlationId ?? Guid.NewGuid()).ToString());

        return await client.SendAsync(request);
    }

    private static async Task<Guid> SeedAccountAsync(
        StaffLinkEnvironment environment,
        Guid tenantId,
        string roleCode,
        AccountState state = AccountState.Active,
        string email = Email)
    {
        var userId = Guid.Empty;

        await environment.WithIdentityDbAsync(async dbContext =>
        {
            var user = new User(tenantId, email, "hash-de-prueba");

            if (state == AccountState.Locked)
            {
                user.Lock();
            }
            else if (state == AccountState.Inactive)
            {
                user.Deactivate();
            }

            var role = await dbContext.Roles.SingleAsync(item => item.Code == roleCode);
            dbContext.Users.Add(user);
            dbContext.UserRoles.Add(new UserRole(user.Id, role.Id));
            await dbContext.SaveChangesAsync();
            userId = user.Id;
        });

        return userId;
    }

    private static async Task<Guid> SeedPersonAsync(StaffLinkEnvironment environment, Guid tenantId, bool active = true)
    {
        var personId = Guid.Empty;

        await environment.WithAcademicStaffDbAsync(tenantId, async dbContext =>
        {
            // El correo de la persona se compara sin mayúsculas ni espacios con el de la cuenta.
            var person = new Person(tenantId, $"E-{Guid.NewGuid():N}"[..20], "Ana", "García", "López", "Maestría", "  DOCENTE@institucion.edu ", "7821234567");

            if (!active)
            {
                person.Deactivate();
            }

            dbContext.Persons.Add(person);
            await dbContext.SaveChangesAsync();
            personId = person.Id;
        });

        return personId;
    }

    private static async Task<Guid> SeedTeacherAsync(StaffLinkEnvironment environment, Guid tenantId, Guid personId)
    {
        var teacherId = Guid.Empty;

        await environment.WithAcademicStaffDbAsync(tenantId, async dbContext =>
        {
            var teacher = new Teacher(tenantId, personId, "Ingeniería", "Tiempo completo", 40);
            dbContext.Teachers.Add(teacher);
            await dbContext.SaveChangesAsync();
            teacherId = teacher.Id;
        });

        return teacherId;
    }

    private static async Task<Guid?> GetLinkedUserIdAsync(StaffLinkEnvironment environment, Guid tenantId, Guid personId)
    {
        Guid? userId = null;

        await environment.WithAcademicStaffDbAsync(tenantId, async dbContext =>
        {
            userId = await dbContext.Persons.AsNoTracking()
                .Where(person => person.Id == personId)
                .Select(person => person.UserId)
                .SingleAsync();
        });

        return userId;
    }

    private static async Task<IReadOnlyList<SIA.BuildingBlocks.Messaging.Outbox.OutboxMessage>> GetEventsAsync(StaffLinkEnvironment environment, Guid tenantId)
    {
        IReadOnlyList<SIA.BuildingBlocks.Messaging.Outbox.OutboxMessage> events = [];

        await environment.WithAcademicStaffDbAsync(tenantId, async dbContext =>
        {
            events = await dbContext.OutboxMessages.AsNoTracking()
                .Where(message => message.EventType == AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1
                    || message.EventType == AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1)
                .ToListAsync();
        });

        return events;
    }

    private static async Task<IReadOnlyList<string>> GetActiveRoleCodesAsync(StaffLinkEnvironment environment, Guid userId)
    {
        IReadOnlyList<string> codes = [];

        await environment.WithIdentityDbAsync(async dbContext =>
        {
            codes = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == userId && userRole.RevokedAtUtc == null
                select role.Code).ToListAsync();
        });

        return codes;
    }

    private sealed record LinkResponse(Guid UserId, Guid PersonId, bool Linked);

    private sealed record ProfileResponse(Guid UserId, Guid PersonId, Guid? TeacherId);
}
