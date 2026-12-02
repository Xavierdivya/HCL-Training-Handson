using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace Enrollora.Tests.Services;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_ValidRequest_AddsPendingStudentAndSaves()
    {
        var students = CreateRepository<Student>();
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();
        Student? addedStudent = null;

        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<Student>()));
        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        hasher.Setup(x => x.Hash("TestPassword123!"))
            .Returns("hashed-test-password");
        students.Setup(x => x.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()))
            .Callback<Student, CancellationToken>((student, _) => addedStudent = student)
            .Returns(Task.CompletedTask);
        students.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = CreateService(students, admins, hasher, tokens);
        var request = new RegisterStudentRequest
        {
            Name = "Test Student",
            Email = "student@example.com",
            Password = "TestPassword123!",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.5m
        };

        await service.RegisterAsync(request, CancellationToken.None);

        Assert.NotNull(addedStudent);
        Assert.Equal("Test Student", addedStudent.Name);
        Assert.Equal("student@example.com", addedStudent.Email);
        Assert.Equal("hashed-test-password", addedStudent.PasswordHash);
        Assert.Equal("Computer Science", addedStudent.Department);
        Assert.Equal(21, addedStudent.Age);
        Assert.Equal(8.5m, addedStudent.CGPA);
        Assert.Equal(StudentStatus.Pending, addedStudent.Status);
        Assert.NotEqual(default, addedStudent.RegisteredAt);
        hasher.Verify(x => x.Hash("TestPassword123!"), Times.Once);
        students.Verify(x => x.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()), Times.Once);
        students.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_NormalizesEmailBeforeDuplicateCheckAndStorage()
    {
        var students = CreateRepository<Student>();
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();
        Student? addedStudent = null;

        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<Student>()));
        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        hasher.Setup(x => x.Hash(It.IsAny<string>())).Returns("normalized-test-hash");
        students.Setup(x => x.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()))
            .Callback<Student, CancellationToken>((student, _) => addedStudent = student)
            .Returns(Task.CompletedTask);
        students.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = CreateService(students, admins, hasher, tokens);
        var request = new RegisterStudentRequest
        {
            Name = "  Test Student  ",
            Email = "  STUDENT@EXAMPLE.COM  ",
            Password = "TestPassword123!",
            Department = "  Computer Science  ",
            Age = 21,
            CGPA = 8.5m
        };

        await service.RegisterAsync(request, CancellationToken.None);

        Assert.NotNull(addedStudent);
        Assert.Equal("student@example.com", addedStudent.Email);
        Assert.Equal("Test Student", addedStudent.Name);
        Assert.Equal("Computer Science", addedStudent.Department);
        hasher.Verify(x => x.Hash("TestPassword123!"), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateStudentEmail_ThrowsInvalidOperationException()
    {
        var existingStudent = new Student { Email = "student@example.com" };
        var students = CreateRepository(existingStudent);
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();

        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { existingStudent }));

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(
            CreateRegistrationRequest("STUDENT@example.com"), CancellationToken.None));

        Assert.Equal("An account with this email already exists.", exception.Message);
        hasher.Verify(x => x.Hash(It.IsAny<string>()), Times.Never);
        students.Verify(x => x.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()), Times.Never);
        students.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        admins.Verify(x => x.Query(It.IsAny<bool>()), Times.Never);
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_DuplicateAdministratorEmail_ThrowsInvalidOperationException()
    {
        var existingAdmin = new AdminUser { Email = "admin@example.com" };
        var students = CreateRepository<Student>();
        var admins = CreateRepository(existingAdmin);
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();

        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<Student>()));
        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { existingAdmin }));

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(
            CreateRegistrationRequest(" admin@example.com "), CancellationToken.None));

        Assert.Equal("An account with this email already exists.", exception.Message);
        hasher.Verify(x => x.Hash(It.IsAny<string>()), Times.Never);
        students.Verify(x => x.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()), Times.Never);
        students.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LoginAsync_ValidAdministrator_ReturnsAdministratorToken()
    {
        var admin = new AdminUser
        {
            AdminUserId = 7,
            Name = "Test Administrator",
            Email = "admin@example.com",
            PasswordHash = "stored-admin-hash",
            IsActive = true
        };
        var students = CreateRepository<Student>();
        var admins = CreateRepository(admin);
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();
        var expected = new LoginResponse(
            "admin-token", "Administrator", admin.Name, admin.Email, DateTime.UtcNow.AddMinutes(30));

        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { admin }));
        hasher.Setup(x => x.Verify("stored-admin-hash", "AdminPassword123!"))
            .Returns(true);
        tokens.Setup(x => x.CreateToken("7", admin.Name, admin.Email, "Administrator"))
            .Returns(expected);

        var service = CreateService(students, admins, hasher, tokens);
        var result = await service.LoginAsync(
            new LoginRequest { Email = " ADMIN@EXAMPLE.COM ", Password = "AdminPassword123!" },
            CancellationToken.None);

        Assert.Same(expected, result);
        Assert.Equal("Administrator", result.Role);
        hasher.Verify(x => x.Verify("stored-admin-hash", "AdminPassword123!"), Times.Once);
        tokens.Verify(x => x.CreateToken("7", admin.Name, admin.Email, "Administrator"), Times.Once);
        students.Verify(x => x.Query(It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_InactiveAdministrator_ThrowsUnauthorizedAccessException()
    {
        var admin = new AdminUser
        {
            AdminUserId = 7,
            Name = "Inactive Administrator",
            Email = "admin@example.com",
            PasswordHash = "stored-admin-hash",
            IsActive = false
        };
        var students = CreateRepository<Student>();
        var admins = CreateRepository(admin);
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();
        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { admin }));

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = "admin@example.com", Password = "AdminPassword123!" },
            CancellationToken.None));

        Assert.Equal("Invalid email or password.", exception.Message);
        hasher.Verify(x => x.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        tokens.Verify(x => x.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        students.Verify(x => x.Query(It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_InvalidAdministratorPassword_ThrowsUnauthorizedAccessException()
    {
        var admin = new AdminUser
        {
            AdminUserId = 7,
            Name = "Test Administrator",
            Email = "admin@example.com",
            PasswordHash = "stored-admin-hash",
            IsActive = true
        };
        var students = CreateRepository<Student>();
        var admins = CreateRepository(admin);
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();
        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { admin }));
        hasher.Setup(x => x.Verify("stored-admin-hash", "WrongPassword123!"))
            .Returns(false);

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = "admin@example.com", Password = "WrongPassword123!" },
            CancellationToken.None));

        Assert.Equal("Invalid email or password.", exception.Message);
        hasher.Verify(x => x.Verify("stored-admin-hash", "WrongPassword123!"), Times.Once);
        tokens.Verify(x => x.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        students.Verify(x => x.Query(It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ValidApprovedStudent_ReturnsStudentToken()
    {
        var student = new Student
        {
            StudentId = 12,
            Name = "Approved Student",
            Email = "student@example.com",
            PasswordHash = "stored-student-hash",
            Status = StudentStatus.Approved
        };
        var students = CreateRepository(student);
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();
        var expected = new LoginResponse(
            "student-token", "Student", student.Name, student.Email, DateTime.UtcNow.AddMinutes(30));

        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { student }));
        hasher.Setup(x => x.Verify("stored-student-hash", "StudentPassword123!"))
            .Returns(true);
        tokens.Setup(x => x.CreateToken("12", student.Name, student.Email, "Student"))
            .Returns(expected);

        var service = CreateService(students, admins, hasher, tokens);
        var result = await service.LoginAsync(
            new LoginRequest { Email = "student@example.com", Password = "StudentPassword123!" },
            CancellationToken.None);

        Assert.Same(expected, result);
        Assert.Equal("Student", result.Role);
        hasher.Verify(x => x.Verify("stored-student-hash", "StudentPassword123!"), Times.Once);
        tokens.Verify(x => x.CreateToken("12", student.Name, student.Email, "Student"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_InvalidStudentPassword_ThrowsUnauthorizedAccessException()
    {
        var student = new Student
        {
            StudentId = 12,
            Email = "student@example.com",
            PasswordHash = "stored-student-hash",
            Status = StudentStatus.Approved
        };
        var students = CreateRepository(student);
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();

        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { student }));
        hasher.Setup(x => x.Verify("stored-student-hash", "WrongPassword123!"))
            .Returns(false);

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = "student@example.com", Password = "WrongPassword123!" },
            CancellationToken.None));

        Assert.Equal("Invalid email or password.", exception.Message);
        hasher.Verify(x => x.Verify("stored-student-hash", "WrongPassword123!"), Times.Once);
        tokens.Verify(x => x.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_PendingStudent_ThrowsUnauthorizedAccessException()
    {
        var student = new Student
        {
            StudentId = 12,
            Email = "student@example.com",
            PasswordHash = "stored-student-hash",
            Status = StudentStatus.Pending
        };
        var students = CreateRepository(student);
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();

        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { student }));
        hasher.Setup(x => x.Verify("stored-student-hash", "StudentPassword123!"))
            .Returns(true);

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = "student@example.com", Password = "StudentPassword123!" },
            CancellationToken.None));

        Assert.Equal("Your account is pending administrator approval.", exception.Message);
        tokens.Verify(x => x.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_RejectedStudent_ThrowsUnauthorizedAccessException()
    {
        var student = new Student
        {
            StudentId = 12,
            Email = "student@example.com",
            PasswordHash = "stored-student-hash",
            Status = StudentStatus.Rejected
        };
        var students = CreateRepository(student);
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();

        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(new[] { student }));
        hasher.Setup(x => x.Verify("stored-student-hash", "StudentPassword123!"))
            .Returns(true);

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = "student@example.com", Password = "StudentPassword123!" },
            CancellationToken.None));

        Assert.Equal("Your registration was rejected. Contact the administrator.", exception.Message);
        tokens.Verify(x => x.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_MissingStudent_ThrowsUnauthorizedAccessException()
    {
        var students = CreateRepository<Student>();
        var admins = CreateRepository<AdminUser>();
        var hasher = new Mock<IPasswordHasher>();
        var tokens = new Mock<ITokenService>();

        admins.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<AdminUser>()));
        students.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(Array.Empty<Student>()));

        var service = CreateService(students, admins, hasher, tokens);
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = "missing@example.com", Password = "StudentPassword123!" },
            CancellationToken.None));

        Assert.Equal("Invalid email or password.", exception.Message);
        hasher.Verify(x => x.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        tokens.Verify(x => x.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    private static AuthService CreateService(
        Mock<IRepository<Student>> students,
        Mock<IRepository<AdminUser>> admins,
        Mock<IPasswordHasher> hasher,
        Mock<ITokenService> tokens) =>
        new(students.Object, admins.Object, hasher.Object, tokens.Object);

    private static Mock<IRepository<TEntity>> CreateRepository<TEntity>(params TEntity[] entities)
        where TEntity : class
    {
        var repository = new Mock<IRepository<TEntity>>();
        repository.Setup(x => x.Query(It.IsAny<bool>())).Returns(AsyncQueryable(entities));
        return repository;
    }

    private static RegisterStudentRequest CreateRegistrationRequest(string email) => new()
    {
        Name = "Test Student",
        Email = email,
        Password = "TestPassword123!",
        Department = "Computer Science",
        Age = 21,
        CGPA = 8.5m
    };

    private static IQueryable<TEntity> AsyncQueryable<TEntity>(IEnumerable<TEntity> source) =>
        new TestAsyncEnumerable<TEntity>(source);
}

internal sealed class TestAsyncQueryProvider<TEntity>(IQueryProvider inner) : IAsyncQueryProvider
{
    public IQueryable CreateQuery(Expression expression) =>
        (IQueryable)Activator.CreateInstance(
            typeof(TestAsyncEnumerable<>).MakeGenericType(expression.Type.GetGenericArguments()[0]),
            this,
            expression)!;

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
        new TestAsyncEnumerable<TElement>(this, expression);

    public object? Execute(Expression expression) => inner.Execute(expression);

    public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);

    public TResult ExecuteAsync<TResult>(
        Expression expression,
        CancellationToken cancellationToken = default)
    {
        var resultType = typeof(TResult).GetGenericArguments()[0];
        var executeMethod = typeof(IQueryProvider).GetMethods()
            .Single(x => x.Name == nameof(IQueryProvider.Execute)
                && x.IsGenericMethodDefinition
                && x.GetParameters().Length == 1)
            .MakeGenericMethod(resultType);
        var executionResult = executeMethod.Invoke(inner, new object[] { expression });
        var task = typeof(Task).GetMethod(nameof(Task.FromResult))!
            .MakeGenericMethod(resultType)
            .Invoke(null, new[] { executionResult });
        return (TResult)task!;
    }
}

internal sealed class TestAsyncEnumerable<TEntity> : EnumerableQuery<TEntity>, IAsyncEnumerable<TEntity>, IQueryable<TEntity>
{
    private readonly IQueryProvider provider;

    public TestAsyncEnumerable(IEnumerable<TEntity> enumerable)
        : base(enumerable)
    {
        provider = new TestAsyncQueryProvider<TEntity>(this);
    }

    public TestAsyncEnumerable(IQueryProvider provider, Expression expression)
        : base(expression)
    {
        this.provider = provider;
    }

    IQueryProvider IQueryable.Provider => provider;

    public IAsyncEnumerator<TEntity> GetAsyncEnumerator(
        CancellationToken cancellationToken = default) =>
        new TestAsyncEnumerator<TEntity>(((IEnumerable<TEntity>)this).GetEnumerator());
}

internal sealed class TestAsyncEnumerator<TEntity>(IEnumerator<TEntity> inner) : IAsyncEnumerator<TEntity>
{
    public TEntity Current => inner.Current;

    public ValueTask<bool> MoveNextAsync() =>
        new(inner.MoveNext());

    public ValueTask DisposeAsync()
    {
        inner.Dispose();
        return ValueTask.CompletedTask;
    }
}
