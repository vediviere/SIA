using SIA.AcademicService.Domain.Entities;

namespace SIA.AcademicService.Tests.Domain.Entities
{
    public class SubjectTests
    {
        private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime FixedUpdatedAtUtc = new(2026, 8, 2, 12, 30, 0, DateTimeKind.Utc);

        [Fact]
        public void Constructor_WithValidData_ShouldCreateSubject()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act
            var subject = new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Assert
            Assert.NotEqual(Guid.Empty, subject.Id);
            Assert.Equal(tenantId, subject.TenantId);
            Assert.Equal("MAT-001", subject.Code);
            Assert.Equal("Matemáticas", subject.Name);
            Assert.Equal(1, subject.Semester);
            Assert.Equal(4, subject.TheoryHours);
            Assert.Equal(2, subject.PracticeHours);
            Assert.Equal(6, subject.Credits);
            Assert.True(subject.Status);
            Assert.Equal(FixedCreatedAtUtc, subject.CreatedAtUtc);
            Assert.Null(subject.UpdatedAtUtc);
        }

        [Fact]
        public void Constructor_WithEmptyTenantId_ShouldThrowArgumentException()
        {
            // Arrange
            var tenantId = Guid.Empty;

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithEmptyCode_ShouldThrowArgumentException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new Subject(tenantId, string.Empty, "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithWhitespaceCode_ShouldThrowArgumentException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new Subject(tenantId, "   ", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithCodeContainingSpaces_ShouldNormalizeCode()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act
            var subject = new Subject(tenantId, "  mat-001  ", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Assert
            Assert.Equal("MAT-001", subject.Code);
        }

        [Fact]
        public void Constructor_WithEmptyName_ShouldThrowArgumentException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new Subject(tenantId, "MAT-001", string.Empty, 1, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithWhitespaceName_ShouldThrowArgumentException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new Subject(tenantId, "MAT-001", "   ", 1, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithNameContainingSpaces_ShouldNormalizeName()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act
            var subject = new Subject(tenantId, "MAT-001", "  Matemáticas  ", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Assert
            Assert.Equal("Matemáticas", subject.Name);
        }

        [Fact]
        public void Constructor_WithZeroSemester_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", 0, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithNegativeSemester_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", -1, 4, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithNegativeTheoryHours_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", 1, -1, 2, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithNegativePracticeHours_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, -1, 6, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithNegativeCredits_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, 2, -1, FixedCreatedAtUtc));
        }

        [Fact]
        public void Constructor_WithZeroCredits_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, 2, 0, FixedCreatedAtUtc));
        }

        [Fact]
        public void Update_WithValidData_ShouldUpdateSubject()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act
            subject.Update("MAT-002", "Cálculo", 2, 5, 3, 8, FixedUpdatedAtUtc);

            // Assert
            Assert.Equal("MAT-002", subject.Code);
            Assert.Equal("Cálculo", subject.Name);
            Assert.Equal(2, subject.Semester);
            Assert.Equal(5, subject.TheoryHours);
            Assert.Equal(3, subject.PracticeHours);
            Assert.Equal(8, subject.Credits);
        }

        [Fact]
        public void Update_WithUnnormalizedData_ShouldNormalizeSubject()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act
            subject.Update("  mat-002  ", "  Cálculo  ", 2, 5, 3, 8, FixedUpdatedAtUtc);

            // Assert
            Assert.Equal("MAT-002", subject.Code);
            Assert.Equal("Cálculo", subject.Name);
        }

        [Fact]
        public void Update_WithValidData_ShouldSetUpdatedAtUtc()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act
            subject.Update("MAT-002", "Cálculo", 2, 5, 3, 8, FixedUpdatedAtUtc);

            // Assert
            Assert.Equal(FixedUpdatedAtUtc, subject.UpdatedAtUtc);
        }

        [Fact]
        public void Update_WithValidData_ShouldPreserveCreatedAtUtc()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act
            subject.Update("MAT-002", "Cálculo", 2, 5, 3, 8, FixedUpdatedAtUtc);

            // Assert
            Assert.Equal(FixedCreatedAtUtc, subject.CreatedAtUtc);
        }

        [Fact]
        public void Update_WithEmptyCode_ShouldThrowArgumentException()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                subject.Update(string.Empty, "Cálculo", 2, 5, 3, 8, FixedUpdatedAtUtc));
        }

        [Fact]
        public void Update_WithWhitespaceCode_ShouldThrowArgumentException()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                subject.Update("   ", "Cálculo", 2, 5, 3, 8, FixedUpdatedAtUtc));
        }

        [Fact]
        public void Update_WithEmptyName_ShouldThrowArgumentException()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                subject.Update("MAT-001", string.Empty, 1, 2, 2, 6, FixedUpdatedAtUtc));
        }

        [Fact]
        public void Update_WithWhitespaceName_ShouldThrowArgumentException()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                subject.Update("MAT-001", "   ", 1, 2, 2, 6, FixedUpdatedAtUtc));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Update_WithInvalidSemester_ShouldThrowArgumentOutOfRangeException(int semester)
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                subject.Update("MAT-001", "Matemáticas", semester, 2, 2, 6, FixedUpdatedAtUtc));
        }

        [Fact]
        public void Update_WithNegativeTheoryHours_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                subject.Update("MAT-001", "Matemáticas", 1, -1, 2, 6, FixedUpdatedAtUtc));
        }

        [Fact]
        public void Update_WithNegativePracticeHours_ShouldThrowArgumentOutOfRangeException()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                subject.Update("MAT-001", "Matemáticas", 1, 4, -1, 6, FixedUpdatedAtUtc));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Update_WithInvalidCredits_ShouldThrowArgumentOutOfRangeException(int credits)
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                subject.Update("MAT-001", "Matemáticas", 1, 2, 2, credits, FixedUpdatedAtUtc));
        }

        [Fact]
        public void SoftDelete_ShouldSetStatusToFalse()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act
            subject.SoftDelete(FixedUpdatedAtUtc);

            // Assert
            Assert.False(subject.Status);
        }

        [Fact]
        public void SoftDelete_ShouldSetUpdatedAtUtc()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

            // Act
            subject.SoftDelete(FixedUpdatedAtUtc);

            // Assert
            Assert.Equal(FixedUpdatedAtUtc, subject.UpdatedAtUtc);
        }

        [Fact]
        public void Restore_ShouldSetStatusToTrue()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);
            subject.SoftDelete(FixedUpdatedAtUtc);

            // Act
            subject.Restore(FixedUpdatedAtUtc.AddHours(1));

            // Assert
            Assert.True(subject.Status);
        }

        [Fact]
        public void Restore_ShouldSetUpdatedAtUtc()
        {
            // Arrange
            var subject = new Subject(Guid.NewGuid(), "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);
            subject.SoftDelete(FixedUpdatedAtUtc);
            var restoredAtUtc = FixedUpdatedAtUtc.AddHours(1);

            // Act
            subject.Restore(restoredAtUtc);

            // Assert
            Assert.Equal(restoredAtUtc, subject.UpdatedAtUtc);
        }
    }
}
