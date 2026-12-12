using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ECommerceAPI.Data;
using ECommerceAPI.DTOs.Auth;
using ECommerceAPI.Models;
using ECommerceAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceAPI.Tests;

public class AuthServiceTests
{
    private const string TestIssuer = "ECommerceAPI.Test";
    private const string TestAudience = "ECommerceClient.Test";
    private static readonly string TestKeyBase64 =
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("TestSigningKeyMustBeAtLeast32BytesLong!"));

    private static ECommerceDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ECommerceDbContext(options);
    }

    private static IConfiguration CreateTestConfiguration(int expiryMinutes = 60)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = TestKeyBase64,
            ["Jwt:Issuer"] = TestIssuer,
            ["Jwt:Audience"] = TestAudience,
            ["Jwt:ExpiryMinutes"] = expiryMinutes.ToString()
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static AuthService CreateService(ECommerceDbContext context, int expiryMinutes = 60)
    {
        return new AuthService(
            context,
            new PasswordHasher<User>(),
            CreateTestConfiguration(expiryMinutes));
    }

    [Fact]
    public async Task RegisterAsync_ValidUser_CreatesCustomerWithNormalizedEmailAndHashedPassword()
    {
        await using var context = CreateInMemoryContext();
        var service = CreateService(context);

        var request = new RegisterRequest
        {
            Name = "  Divya Xavier  ",
            Email = "  Divya.Test@Example.COM ",
            Password = "Password123!"
        };

        var result = await service.RegisterAsync(request);

        Assert.True(result);

        var savedUser = await context.Users.SingleAsync();
        Assert.Equal("Divya Xavier", savedUser.Name);
        Assert.Equal("divya.test@example.com", savedUser.Email);
        Assert.Equal("Customer", savedUser.Role);
        Assert.True(savedUser.IsActive);
        Assert.NotEqual(request.Password, savedUser.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(savedUser.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ReturnsFalse()
    {
        await using var context = CreateInMemoryContext();
        var service = CreateService(context);

        var firstResult = await service.RegisterAsync(new RegisterRequest
        {
            Name = "User One",
            Email = "duplicate@example.com",
            Password = "Password123!"
        });

        var duplicateResult = await service.RegisterAsync(new RegisterRequest
        {
            Name = "User Two",
            Email = "  DUPLICATE@Example.COM ",
            Password = "AnotherPassword123!"
        });

        Assert.True(firstResult);
        Assert.False(duplicateResult);
        Assert.Equal(1, await context.Users.CountAsync());
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly()
    {
        var hasher = new PasswordHasher<User>();
        var user = new User { Email = "hash@example.com", Name = "Hasher" };
        const string plainPassword = "StrongPassword#2026";

        var hash1 = hasher.HashPassword(user, plainPassword);
        var hash2 = hasher.HashPassword(user, plainPassword);

        Assert.NotEqual(plainPassword, hash1);
        Assert.NotEqual(hash1, hash2);

        Assert.Equal(
            PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(user, hash1, plainPassword));
        Assert.Equal(
            PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, hash1, "WrongPassword!"));
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsAuthResponseWithValidJwt()
    {
        await using var context = CreateInMemoryContext();
        var service = CreateService(context);

        await service.RegisterAsync(new RegisterRequest
        {
            Name = "Test Customer",
            Email = "customer@example.com",
            Password = "Password123!"
        });

        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "  CUSTOMER@Example.COM ",
            Password = "Password123!"
        });

        Assert.NotNull(response);
        Assert.Equal("Test Customer", response!.Name);
        Assert.Equal("customer@example.com", response.Email);
        Assert.Equal("Customer", response.Role);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = TestIssuer,
            ValidateAudience = true,
            ValidAudience = TestAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(TestKeyBase64)),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };

        var principal = handler.ValidateToken(response.Token, validationParameters, out var validatedToken);

        Assert.NotNull(validatedToken);
        Assert.Equal("Test Customer", principal.FindFirst(ClaimTypes.Name)?.Value);
        Assert.Equal("customer@example.com", principal.FindFirst(ClaimTypes.Email)?.Value);
        Assert.Equal("Customer", principal.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public async Task LoginAsync_InvalidPassword_ReturnsNull()
    {
        await using var context = CreateInMemoryContext();
        var service = CreateService(context);

        await service.RegisterAsync(new RegisterRequest
        {
            Name = "Test User",
            Email = "user@example.com",
            Password = "CorrectPassword123!"
        });

        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "user@example.com",
            Password = "WrongPassword123!"
        });

        Assert.Null(response);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ReturnsNull()
    {
        await using var context = CreateInMemoryContext();
        var service = CreateService(context);

        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "Password123!"
        });

        Assert.Null(response);
    }

    [Fact]
    public async Task LoginAsync_InactiveUser_ReturnsNull()
    {
        await using var context = CreateInMemoryContext();
        var hasher = new PasswordHasher<User>();
        var inactiveUser = new User
        {
            Name = "Inactive User",
            Email = "inactive@example.com",
            Role = "Customer",
            IsActive = false
        };
        inactiveUser.PasswordHash = hasher.HashPassword(inactiveUser, "Password123!");
        context.Users.Add(inactiveUser);
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "inactive@example.com",
            Password = "Password123!"
        });

        Assert.Null(response);
    }

    [Fact]
    public async Task JwtValidation_InvalidSignature_IsRejected()
    {
        await using var context = CreateInMemoryContext();
        var service = CreateService(context);

        await service.RegisterAsync(new RegisterRequest
        {
            Name = "Sig Test",
            Email = "sig@example.com",
            Password = "Password123!"
        });

        var login = await service.LoginAsync(new LoginRequest
        {
            Email = "sig@example.com",
            Password = "Password123!"
        });

        var wrongKey = new SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes("DifferentSigningKeyThatMustFailValidation!"));

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = TestIssuer,
            ValidateAudience = true,
            ValidAudience = TestAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = wrongKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(login!.Token, parameters, out _));
    }

    [Fact]
    public void JwtValidation_ExpiredToken_IsRejected()
    {
        var key = new SymmetricSecurityKey(Convert.FromBase64String(TestKeyBase64));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiredToken = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: new[] { new Claim(ClaimTypes.Role, "Customer") },
            notBefore: DateTime.UtcNow.AddMinutes(-15),
            expires: DateTime.UtcNow.AddMinutes(-5),
            signingCredentials: credentials);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var tokenString = handler.WriteToken(expiredToken);

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = TestIssuer,
            ValidateAudience = true,
            ValidAudience = TestAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero
        };

        Assert.Throws<SecurityTokenExpiredException>(() =>
            handler.ValidateToken(tokenString, parameters, out _));
    }
}
