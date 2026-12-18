using SIA.AcademicService.Domain.Entities;

namespace SIA.AcademicService.Tests.Domain.Entities
{
    public class EducationalProgramTests
    {
        private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime FixedUpdatedAtUtc = new(2026, 8, 2, 12, 30, 0, DateTimeKind.Utc);

        [Fact]
        public void Constructor_WithValidData_ShouldCreateEducationalProgram()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act
            var program = new EducationalProgram(
                tenantId,
                "ISC",
                "Ingeniería en Sistemas Computacionales",
                "Licenciatura",
                FixedCreatedAtUtc);

            // Assert
            Assert.NotEqual(Guid.Empty, program.Id);
            Assert.Equal(tenantId, program.TenantId);
            Assert.Equal("ISC", program.Code);
            Assert.Equal("Ingeniería en Sistemas Computacionales", program.Name);
            Assert.Equal("Licenciatura", program.Level);
            Assert.True(program.Status);
            Assert.Equal(FixedCreatedAtUtc, program.CreatedAtUtc);
            Assert.Null(program.UpdatedAtUtc);
        }

        [Fact]
        public void Constructor_WithEmptyTenantId_ShouldThrowArgumentException()
        {
            // Arrange
            var tenantId = Guid.Empty;

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new EducationalProgram(
                    tenantId,
                    "ISC",
                    "Ingeniería en Sistemas Computacionales",
                    "Licenciatura",
                    FixedCreatedAtUtc));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_WithInvalidCode_ShouldThrowArgumentException(string code)
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new EducationalProgram(
                    tenantId,
                    code,
                    "Ingeniería en Sistemas Computacionales",
                    "Licenciatura",
                    FixedCreatedAtUtc));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_WithInvalidName_ShouldThrowArgumentException(string name)
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new EducationalProgram(
                    tenantId,
                    "ISC",
                    name,
                    "Licenciatura",
                    FixedCreatedAtUtc));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_WithInvalidLevel_ShouldThrowArgumentException(string level)
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new EducationalProgram(
                    tenantId,
                    "ISC",
                    "Ingeniería en Sistemas Computacionales",
                    level,
                    FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithCodeContainingSpaces_ShouldNormalizeCode()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var code = "  isc  ";

            // Act
            var program = new EducationalProgram(
                tenantId,
                code,
                "Ingeniería en Sistemas Computacionales",
                "Licenciatura",
                FixedCreatedAtUtc);

            // Assert
            Assert.Equal("ISC", program.Code);
        }

        [Fact]
        public void Constructor_WithNameContainingSpaces_ShouldNormalizeName()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var name = "  Ingeniería en Sistemas Computacionales  ";

            // Act
            var program = new EducationalProgram(
                tenantId,
                "ISC",
                name,
                "Licenciatura",
                FixedCreatedAtUtc);

            // Assert
            Assert.Equal("Ingeniería en Sistemas Computacionales", program.Name);
        }

        [Fact]
        public void Constructor_WithLevelContainingSpaces_ShouldNormalizeLevel()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var level = "  Licenciatura  ";

            // Act
            var program = new EducationalProgram(
                tenantId,
                "ISC",
                "Ingeniería en Sistemas Computacionales",
                level,
                FixedCreatedAtUtc);

            // Assert
            Assert.Equal("Licenciatura", program.Level);
        }

        [Fact]
        public void Desactivate_ShouldSetStatusToFalse()
        {
            // Arrange
            var program = CreateValidProgram();

            // Act
            program.Desactivate(FixedUpdatedAtUtc);

            // Assert
            Assert.False(program.Status);
        }

        [Fact]
        public void Desactivate_ShouldSetUpdatedAtUtc()
        {
            // Arrange
            var program = CreateValidProgram();

            // Act
            program.Desactivate(FixedUpdatedAtUtc);

            // Assert
            Assert.Equal(FixedUpdatedAtUtc, program.UpdatedAtUtc);
        }

        [Fact]
        public void Activate_ShouldSetStatusToTrue()
        {
            // Arrange
            var program = CreateValidProgram();
            program.Desactivate(FixedUpdatedAtUtc);

            // Act
            program.Activate(FixedUpdatedAtUtc.AddHours(1));

            // Assert
            Assert.True(program.Status);
        }

        [Fact]
        public void Activate_ShouldSetUpdatedAtUtc()
        {
            // Arrange
            var program = CreateValidProgram();
            program.Desactivate(FixedUpdatedAtUtc);
            var activatedAtUtc = FixedUpdatedAtUtc.AddHours(1);

            // Act
            program.Activate(activatedAtUtc);

            // Assert
            Assert.Equal(activatedAtUtc, program.UpdatedAtUtc);
        }

        [Fact]
        public void UpdateDetails_WithValidData_ShouldUpdateEducationalProgram()
        {
            // Arrange
            var program = CreateValidProgram();

            // Act
            program.UpdateDetails(
                "  ISE  ",
                "  Ingeniería en Software  ",
                "  Ingeniería  ",
                FixedUpdatedAtUtc);

            // Assert
            Assert.Equal("ISE", program.Code);
            Assert.Equal("Ingeniería en Software", program.Name);
            Assert.Equal("Ingeniería", program.Level);
            Assert.Equal(FixedUpdatedAtUtc, program.UpdatedAtUtc);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void UpdateDetails_WithInvalidCode_ShouldThrowArgumentException(string code)
        {
            // Arrange
            var program = CreateValidProgram();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                program.UpdateDetails(
                    code,
                    "Ingeniería en Software",
                    "Licenciatura",
                    FixedUpdatedAtUtc));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void UpdateDetails_WithInvalidName_ShouldThrowArgumentException(string name)
        {
            // Arrange
            var program = CreateValidProgram();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                program.UpdateDetails(
                    "ISE",
                    name,
                    "Licenciatura",
                    FixedUpdatedAtUtc));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void UpdateDetails_WithInvalidLevel_ShouldThrowArgumentException(string level)
        {
            // Arrange
            var program = CreateValidProgram();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                program.UpdateDetails(
                    "ISE",
                    "Ingeniería en Software",
                    level,
                    FixedUpdatedAtUtc));
        }

        private static EducationalProgram CreateValidProgram()
        {
            return new EducationalProgram(
                Guid.NewGuid(),
                "ISC",
                "Ingeniería en Sistemas Computacionales",
                "Licenciatura",
                FixedCreatedAtUtc);
        }
    }
}
