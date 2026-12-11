using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ECommerceAPI.Data;
using ECommerceAPI.DTOs.Auth;
using ECommerceAPI.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceAPI.Tests;

public class AuthApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"ECommerceTestDb_{Guid.NewGuid()}";

    public const string TestIssuer = "ECommerceAPI";
    public const string TestAudience = "ECommerceAngularClient";
    public static readonly string TestKeyBase64 =
        Convert.ToBase64String(Encoding.UTF8.GetBytes("IntegrationTestSigningKeyAtLeast32Bytes!"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("Jwt:Key", TestKeyBase64);
        builder.UseSetting("Jwt:Issuer", TestIssuer);
        builder.UseSetting("Jwt:Audience", TestAudience);
        builder.UseSetting("Jwt:ExpiryMinutes", "60");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=UnusedInMemoryTestDb;");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ECommerceDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ECommerceDbContext>>();
            services.RemoveAll<ECommerceDbContext>();

            services.AddDbContext<ECommerceDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }

    public async Task SeedAdminAsync(string email, string password, string name = "Test Admin")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ECommerceDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<User>>();

        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == normalizedEmail))
            return;

        var admin = new User
        {
            Name = name,
            Email = normalizedEmail,
            Role = "Admin",
            IsActive = true
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}

public class AuthIntegrationTests
{
    private static string CreateJwtToken(string keyBase64, string role, DateTime expiresUtc)
    {
        var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(keyBase64));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: AuthApiFactory.TestIssuer,
            audience: AuthApiFactory.TestAudience,
            claims: new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "99"),
                new Claim(ClaimTypes.Name, "Token User"),
                new Claim(ClaimTypes.Email, "tokenuser@example.com"),
                new Claim(ClaimTypes.Role, role)
            },
            notBefore: expiresUtc.AddMinutes(-30),
            expires: expiresUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task Register_AssignsCustomerRoleEvenIfRoleProvidedInPayload()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var payload = new
        {
            name = "Public User",
            email = "public@example.com",
            password = "Password123!",
            role = "Admin"
        };

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "public@example.com",
            Password = "Password123!"
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var rawJson = await loginResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", rawJson, StringComparison.OrdinalIgnoreCase);

        var auth = JsonSerializer.Deserialize<AuthResponse>(rawJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        Assert.NotNull(auth);
        Assert.Equal("Customer", auth!.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409Conflict()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var request = new RegisterRequest
        {
            Name = "First User",
            Email = "dup@example.com",
            Password = "Password123!"
        };

        var first = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = "Second User",
            Email = "DUP@example.com",
            Password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Theory]
    [InlineData("/api/products")]
    [InlineData("/api/categories")]
    [InlineData("/api/customers")]
    public async Task ProtectedEndpoints_WithoutToken_Return401Unauthorized(string url)
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CustomerToken_IsForbiddenOnAdminApis_AndAllowedOnCustomersApi()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = "Customer User",
            Email = "cust@example.com",
            Password = "Password123!"
        });

        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "cust@example.com",
            Password = "Password123!"
        });
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth!.Token);

        var productsGet = await client.GetAsync("/api/products");
        var productsPost = await client.PostAsJsonAsync("/api/products", new
        {
            productName = "Forbidden Product",
            description = "Test",
            price = 100,
            stockQuantity = 1,
            categoryId = 1
        });
        var categoriesGet = await client.GetAsync("/api/categories");
        var categoriesPost = await client.PostAsJsonAsync("/api/categories", new
        {
            categoryName = "Forbidden Category",
            description = "Test"
        });
        var customersGet = await client.GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.Forbidden, productsGet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, productsPost.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categoriesGet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categoriesPost.StatusCode);
        Assert.Equal(HttpStatusCode.OK, customersGet.StatusCode);
    }

    [Fact]
    public async Task AdminToken_AllowsAccessToAdminApis()
    {
        await using var factory = new AuthApiFactory();
        await factory.SeedAdminAsync("admin@test.com", "AdminPass123!");
        using var client = factory.CreateClient();

        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "admin@test.com",
            Password = "AdminPass123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal("Admin", auth!.Role);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);

        var categoriesGet = await client.GetAsync("/api/categories");
        var productsGet = await client.GetAsync("/api/products");
        var createCategory = await client.PostAsJsonAsync("/api/categories", new
        {
            categoryName = "Test Electronics",
            description = "Created by admin test"
        });

        Assert.Equal(HttpStatusCode.OK, categoriesGet.StatusCode);
        Assert.Equal(HttpStatusCode.OK, productsGet.StatusCode);
        Assert.Equal(HttpStatusCode.Created, createCategory.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_InvalidSignatureToken_Returns401Unauthorized()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var wrongKeyBase64 =
            Convert.ToBase64String(Encoding.UTF8.GetBytes("WrongSigningKeyForIntegrationTest12345!"));
        var tamperedToken = CreateJwtToken(wrongKeyBase64, "Admin", DateTime.UtcNow.AddMinutes(30));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tamperedToken);

        var response = await client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_ExpiredToken_Returns401Unauthorized()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var expiredToken = CreateJwtToken(
            AuthApiFactory.TestKeyBase64,
            "Admin",
            DateTime.UtcNow.AddMinutes(-5));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", expiredToken);

        var response = await client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
