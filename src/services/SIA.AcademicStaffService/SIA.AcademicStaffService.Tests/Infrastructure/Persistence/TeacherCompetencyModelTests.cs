using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.AcademicStaffService.Tests.Common.Fakes;

namespace SIA.AcademicStaffService.Tests.Infrastructure.Persistence;

/// <summary>
/// Regresión: la navegación Teacher.TeacherCompetencies debe usar la FK TeacherId. Si se configura con
/// WithMany() vacío, EF crea la FK sombra TeacherId1 y la consulta de candidatos falla con
/// "Invalid column name 'TeacherId1'".
/// </summary>
public sealed class TeacherCompetencyModelTests
{
    [Fact]
    public void Model_TeacherCompetencies_ShouldHaveSingleRelationshipThroughTeacherId()
    {
        var options = new DbContextOptionsBuilder<AcademicStaffDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Trusted_Connection=True;")
            .Options;

        // Solo se inspecciona el modelo; el tenant no interviene.
        using var dbContext = new AcademicStaffDbContext(options, new FakeCurrentTenant(Guid.NewGuid()));

        var competencyType = dbContext.Model.FindEntityType(typeof(TeacherCompetency))!;
        var teacherType = dbContext.Model.FindEntityType(typeof(Teacher))!;

        var foreignKey = Assert.Single(competencyType.GetForeignKeys(), key => key.PrincipalEntityType == teacherType);
        Assert.Equal(nameof(TeacherCompetency.TeacherId), Assert.Single(foreignKey.Properties).Name);
        Assert.Equal(nameof(Teacher.TeacherCompetencies), foreignKey.PrincipalToDependent?.Name);

        Assert.DoesNotContain(competencyType.GetProperties(), property => property.IsShadowProperty() && property.Name.StartsWith("TeacherId"));
    }
}
