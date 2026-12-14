using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.IntegrationEvents.AcademicPeriods;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.DivisionHeads;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Teacher;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Application.UseCases.References;
using SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Infrastructure.Persistence.DataStores;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Infrastructure.MessageBus;

/// <summary>
/// Los consumidores fijan el tenant del evento, pasan por el Inbox y guardan la copia local con el filtro de tenant activo.
/// </summary>
public sealed class ReferenceConsumersTests
{
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task PersonCreatedThenUpdated_ShouldKeepLatestDataInEventTenant()
    {
        var database = Guid.NewGuid().ToString();
        var personId = Guid.NewGuid();
        await using var provider = CreateServiceProvider(database);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await PublishAsync(harness, CreatePersonCreated(TenantA, personId, "Lic.", Earlier));
        Assert.True(await harness.Consumed.Any<PersonCreatedIntegrationEvent>());

        await PublishAsync(harness, CreatePersonUpdated(TenantA, personId, "Mtra.", Later));
        Assert.True(await harness.Consumed.Any<PersonUpdatedIntegrationEvent>());
        await harness.InactivityTask;

        await using var dbContext = CreateVerificationContext(database, TenantA);
        var person = Assert.Single(await dbContext.PersonReferences.ToListAsync());
        Assert.Equal(personId, person.Id);
        Assert.Equal(TenantA, person.TenantId);
        Assert.Equal("Mtra.", person.AcademicDegree);
        var inboxMessages = await dbContext.InboxMessages.ToListAsync();
        Assert.Equal(2, inboxMessages.Count);
        Assert.All(inboxMessages, message =>
        {
            Assert.True(message.IsProcessed);
            Assert.Equal(TenantA, message.TenantId);
        });
    }

    [Fact]
    public async Task UpdatedBeforeCreated_ShouldKeepNewerData()
    {
        var database = Guid.NewGuid().ToString();
        var personId = Guid.NewGuid();
        await using var provider = CreateServiceProvider(database);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await PublishAsync(harness, CreatePersonUpdated(TenantA, personId, "Mtra.", Later));
        Assert.True(await harness.Consumed.Any<PersonUpdatedIntegrationEvent>());

        await PublishAsync(harness, CreatePersonCreated(TenantA, personId, "Lic.", Earlier));
        Assert.True(await harness.Consumed.Any<PersonCreatedIntegrationEvent>());
        await harness.InactivityTask;

        await using var dbContext = CreateVerificationContext(database, TenantA);
        var person = Assert.Single(await dbContext.PersonReferences.ToListAsync());
        Assert.Equal("Mtra.", person.AcademicDegree);
        Assert.Equal(Later, person.SourceOccurredAtUtc);
    }

    [Fact]
    public async Task EventOfAnotherTenant_ShouldNotBeVisibleToCurrentTenant()
    {
        var database = Guid.NewGuid().ToString();
        await using var provider = CreateServiceProvider(database);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await PublishAsync(harness, CreatePersonCreated(TenantB, Guid.NewGuid(), "Lic.", Earlier));
        Assert.True(await harness.Consumed.Any<PersonCreatedIntegrationEvent>());
        await harness.InactivityTask;

        await using var tenantAContext = CreateVerificationContext(database, TenantA);
        Assert.Empty(await tenantAContext.PersonReferences.ToListAsync());

        await using var tenantBContext = CreateVerificationContext(database, TenantB);
        Assert.Single(await tenantBContext.PersonReferences.ToListAsync());
    }

    [Fact]
    public async Task EachReferenceEvent_ShouldStoreItsCopy()
    {
        var database = Guid.NewGuid().ToString();
        await using var provider = CreateServiceProvider(database);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await PublishAsync(harness, new TeacherCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Earlier, TenantId = TenantA,
            TeacherId = Guid.NewGuid(), PersonId = Guid.NewGuid(), ProfessionalProfile = "Ingeniería",
            ContractType = "Base", ContractHours = 40, Status = true
        });
        await PublishAsync(harness, new DivisionHeadCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Earlier, TenantId = TenantA,
            DivisionHeadId = Guid.NewGuid(), ProgramId = Guid.NewGuid(), PersonId = Guid.NewGuid(), Status = true
        });
        await PublishAsync(harness, new AcademicPeriodCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Earlier, TenantId = TenantA,
            AcademicPeriodId = Guid.NewGuid(), Code = "2026-2", Name = "Agosto-Diciembre 2026",
            StartDate = new DateOnly(2026, 8, 10), EndDate = new DateOnly(2026, 12, 18),
            AcademicLoadProcessStartDate = new DateOnly(2026, 6, 1), AcademicLoadProcessEndDate = new DateOnly(2026, 7, 15),
            EnrollmentProcessStartDate = new DateOnly(2026, 7, 20), EnrollmentProcessEndDate = new DateOnly(2026, 8, 5),
            PlanningSubmissionDate = new DateOnly(2026, 8, 28), FirstPartialGradeReportDate = new DateOnly(2026, 9, 25),
            SecondPartialGradeReportDate = new DateOnly(2026, 10, 30), ThirdPartialGradeReportDate = new DateOnly(2026, 11, 27),
            FinalMinutesSubmissionDate = new DateOnly(2026, 12, 11), Status = true
        });
        await PublishAsync(harness, new EducationalProgramCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Earlier, TenantId = TenantA,
            EducationalProgramId = Guid.NewGuid(), Code = "ISC", Name = "Ingeniería en Sistemas Computacionales",
            Level = "Licenciatura", Status = true
        });
        await PublishAsync(harness, new SubjectCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Earlier, TenantId = TenantA,
            SubjectId = Guid.NewGuid(), Code = "SCD-1001", Name = "Programación Orientada a Objetos", Semester = 2,
            TheoryHours = 3, PracticeHours = 2, Credits = 5, Status = true
        });

        Assert.True(await harness.Consumed.Any<TeacherCreatedIntegrationEvent>());
        Assert.True(await harness.Consumed.Any<DivisionHeadCreatedIntegrationEvent>());
        Assert.True(await harness.Consumed.Any<AcademicPeriodCreatedIntegrationEvent>());
        Assert.True(await harness.Consumed.Any<EducationalProgramCreatedIntegrationEvent>());
        Assert.True(await harness.Consumed.Any<SubjectCreatedIntegrationEvent>());
        await harness.InactivityTask;

        await using var dbContext = CreateVerificationContext(database, TenantA);
        Assert.Equal("Base", Assert.Single(await dbContext.TeacherReferences.ToListAsync()).ContractType);
        Assert.Single(await dbContext.DivisionHeadReferences.ToListAsync());
        Assert.Equal("Agosto-Diciembre 2026", Assert.Single(await dbContext.AcademicPeriodReferences.ToListAsync()).Name);
        Assert.Single(await dbContext.EducationalProgramReferences.ToListAsync());
        Assert.Equal(5, Assert.Single(await dbContext.SubjectReferences.ToListAsync()).Credits);
    }

    [Fact]
    public async Task PersonAccountLinkedThenUnlinked_ShouldKeepInactiveLinkInEventTenant()
    {
        var database = Guid.NewGuid().ToString();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var provider = CreateServiceProvider(database);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await PublishAsync(harness, new PersonAccountLinkedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Earlier, TenantId = TenantA,
            PersonId = personId, UserId = userId, LinkedByUserId = Guid.NewGuid()
        });
        Assert.True(await harness.Consumed.Any<PersonAccountLinkedIntegrationEvent>());

        await using (var linkedContext = CreateVerificationContext(database, TenantA))
        {
            var linked = Assert.Single(await linkedContext.PersonAccountReferences.ToListAsync());
            Assert.Equal(personId, linked.Id);
            Assert.Equal(userId, linked.UserId);
            Assert.True(linked.IsActive);
        }

        await PublishAsync(harness, new PersonAccountUnlinkedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = Later, TenantId = TenantA,
            PersonId = personId, UserId = userId, UnlinkedByUserId = Guid.NewGuid()
        });
        Assert.True(await harness.Consumed.Any<PersonAccountUnlinkedIntegrationEvent>());
        await harness.InactivityTask;

        await using var dbContext = CreateVerificationContext(database, TenantA);
        var account = Assert.Single(await dbContext.PersonAccountReferences.ToListAsync());
        Assert.False(account.IsActive);
        Assert.Equal(Later, account.SourceOccurredAtUtc);

        await using var tenantBContext = CreateVerificationContext(database, TenantB);
        Assert.Empty(await tenantBContext.PersonAccountReferences.ToListAsync());
    }

    private static Task PublishAsync<T>(ITestHarness harness, T message)
        where T : class
    {
        return harness.Bus.Publish(message, context => context.MessageId = Guid.NewGuid());
    }

    private static PersonCreatedIntegrationEvent CreatePersonCreated(Guid tenantId, Guid personId, string degree, DateTime occurredAtUtc)
    {
        return new PersonCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = occurredAtUtc, TenantId = tenantId,
            PersonId = personId, EmployeeNumber = "E-001", FirstName = "Ana", PaternalLastName = "López",
            MaternalLastName = "Ruiz", AcademicDegree = degree, Email = "ana@example.test", Phone = "0000000000", Status = true
        };
    }

    private static PersonUpdatedIntegrationEvent CreatePersonUpdated(Guid tenantId, Guid personId, string degree, DateTime occurredAtUtc)
    {
        return new PersonUpdatedIntegrationEvent
        {
            EventId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), OccurredAtUtc = occurredAtUtc, TenantId = tenantId,
            PersonId = personId, EmployeeNumber = "E-001", FirstName = "Ana", PaternalLastName = "López",
            MaternalLastName = "Ruiz", AcademicDegree = degree, Email = "ana@example.test", Phone = "0000000000", Status = true
        };
    }

    private static ServiceProvider CreateServiceProvider(string database)
    {
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<TenantScope>()
            .AddScoped<ICurrentTenant, ScopedCurrentTenant>()
            .AddDbContext<DocumentsDbContext>(options => options
                .UseInMemoryDatabase(database)
                .AddInterceptors(new TenantWriteGuardInterceptor()))
            .AddScoped<IInboxStore, InboxStore>()
            .AddScoped<IReferenceDataStore, ReferenceDataStore>()
            .AddScoped<SyncPersonReferenceUseCase>()
            .AddScoped<SyncPersonAccountReferenceUseCase>()
            .AddScoped<SyncTeacherReferenceUseCase>()
            .AddScoped<SyncDivisionHeadReferenceUseCase>()
            .AddScoped<SyncAcademicPeriodReferenceUseCase>()
            .AddScoped<SyncEducationalProgramReferenceUseCase>()
            .AddScoped<SyncSubjectReferenceUseCase>()
            .AddMassTransitTestHarness(configurator =>
            {
                // Con el valor por omisión (1.2 s) el harness puede darse por inactivo antes de consumir el
                // siguiente mensaje cuando la suite completa corre en paralelo, y Consumed.Any devuelve false.
                configurator.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromSeconds(3));
                configurator.AddConsumer<PersonReferenceConsumer>();
                configurator.AddConsumer<PersonAccountReferenceConsumer>();
                configurator.AddConsumer<TeacherReferenceConsumer>();
                configurator.AddConsumer<DivisionHeadReferenceConsumer>();
                configurator.AddConsumer<AcademicPeriodReferenceConsumer>();
                configurator.AddConsumer<EducationalProgramReferenceConsumer>();
                configurator.AddConsumer<SubjectReferenceConsumer>();
                configurator.UsingInMemory((context, bus) =>
                {
                    bus.UseConsumeFilter(typeof(InboxConsumeFilter<>), context);
                    bus.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(true);
    }

    private static DocumentsDbContext CreateVerificationContext(string database, Guid tenantId)
    {
        var options = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseInMemoryDatabase(database)
            .Options;

        return new DocumentsDbContext(options, new FakeCurrentTenant(tenantId));
    }
}
