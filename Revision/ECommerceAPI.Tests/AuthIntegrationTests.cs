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
    private static string CreateJwtToken(string keyBase64, string role, DateTime expiresUtc, int userId = 99, string email = "tokenuser@example.com")
    {
        var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(keyBase64));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: AuthApiFactory.TestIssuer,
            audience: AuthApiFactory.TestAudience,
            claims: new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "Token User"),
                new Claim(ClaimTypes.Email, email),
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

    [Fact]
    public async Task Register_EmailLongerThanCustomerSchemaLimit_Returns400BadRequest()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var tooLongEmail = new string('a', 90) + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = "Long Email", Email = tooLongEmail, Password = "Password123!"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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
    public async Task CustomerToken_CanReadCatalogueButCannotManageProductsCategoriesOrCustomers()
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
        var productsPut = await client.PutAsJsonAsync("/api/products/1", new { productName = "Forbidden", price = 12, stockQuantity = 1, categoryId = 1, isActive = true });
        var productsDelete = await client.DeleteAsync("/api/products/1");
        var categoriesGet = await client.GetAsync("/api/categories");
        var categoriesPost = await client.PostAsJsonAsync("/api/categories", new
        {
            categoryName = "Forbidden Category",
            description = "Test"
        });
        var categoriesPut = await client.PutAsJsonAsync("/api/categories/1", new { categoryName = "Forbidden", isActive = true });
        var categoriesDelete = await client.DeleteAsync("/api/categories/1");
        var customersGet = await client.GetAsync("/api/customers");
        var customersPost = await client.PostAsJsonAsync("/api/customers", new
        {
            firstName = "Forbidden",
            lastName = "Customer",
            email = "forbidden@example.com",
            password = "Password123!"
        });
        var catalogueProducts = await client.GetAsync("/api/catalog/products");
        var catalogueCategories = await client.GetAsync("/api/catalog/categories");

        Assert.Equal(HttpStatusCode.Forbidden, productsGet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, productsPost.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, productsPut.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, productsDelete.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categoriesGet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categoriesPost.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categoriesPut.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categoriesDelete.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customersGet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customersPost.StatusCode);
        Assert.Equal(HttpStatusCode.OK, catalogueProducts.StatusCode);
        Assert.Equal(HttpStatusCode.OK, catalogueCategories.StatusCode);
    }

    [Fact]
    public async Task CustomerToken_CannotReadOrModifyAnotherCustomersRecord()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var token = CreateJwtToken(AuthApiFactory.TestKeyBase64, "Customer", DateTime.UtcNow.AddMinutes(30));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var getAll = await client.GetAsync("/api/customers");
        var create = await client.PostAsJsonAsync("/api/customers", new
        {
            firstName = "New", lastName = "Record", email = "new@example.com", password = "Password123!"
        });
        var update = await client.PutAsJsonAsync("/api/customers/1", new
        {
            firstName = "Changed", lastName = "Record", email = "changed@example.com"
        });
        var delete = await client.DeleteAsync("/api/customers/1");

        Assert.Equal(HttpStatusCode.Forbidden, getAll.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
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
        var customersGet = await client.GetAsync("/api/customers");
        var catalogueProducts = await client.GetAsync("/api/catalog/products");
        var catalogueCategories = await client.GetAsync("/api/catalog/categories");
        var createCustomer = await client.PostAsJsonAsync("/api/customers", new
        {
            firstName = "Allowed", lastName = "Customer", email = "allowed@example.com",
            password = "Password123!", phone = "1234567890"
        });
        using var customerJson = JsonDocument.Parse(await createCustomer.Content.ReadAsStringAsync());
        var customerId = customerJson.RootElement.GetProperty("customerId").GetInt32();
        var updateCustomer = await client.PutAsJsonAsync($"/api/customers/{customerId}", new
        {
            firstName = "Updated", lastName = "Customer", email = "allowed@example.com", phone = "1234567890"
        });
        var deleteCustomer = await client.DeleteAsync($"/api/customers/{customerId}");

        Assert.Equal(HttpStatusCode.OK, categoriesGet.StatusCode);
        Assert.Equal(HttpStatusCode.OK, productsGet.StatusCode);
        Assert.Equal(HttpStatusCode.Created, createCategory.StatusCode);
        Assert.Equal(HttpStatusCode.OK, customersGet.StatusCode);
        Assert.Equal(HttpStatusCode.OK, catalogueProducts.StatusCode);
        Assert.Equal(HttpStatusCode.OK, catalogueCategories.StatusCode);
        Assert.Equal(HttpStatusCode.Created, createCustomer.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updateCustomer.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteCustomer.StatusCode);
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

    private static async Task SeedCatalogueAsync(AuthApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ECommerceDbContext>();
        db.Users.Add(new User { UserId = 99, Name = "Cart Customer", Email = "cart@example.com", PasswordHash = "test", Role = "Customer", IsActive = true });
        db.Customers.AddRange(
            new Customer { CustomerId = 7, FirstName = "Cart", LastName = "Customer", Email = "tokenuser@example.com", PasswordHash = "test" },
            new Customer { CustomerId = 8, FirstName = "Other", LastName = "Customer", Email = "other@example.com", PasswordHash = "test" });
        var category = new Category { CategoryName = "Test Store", IsActive = true };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        db.Products.AddRange(
            new Product { ProductName = "Phone Alpha", Price = 100, StockQuantity = 5, CategoryId = category.CategoryId, IsActive = true },
            new Product { ProductName = "Phone Beta", Price = 200, StockQuantity = 2, CategoryId = category.CategoryId, IsActive = true },
            new Product { ProductName = "Inactive Phone", Price = 50, StockQuantity = 5, CategoryId = category.CategoryId, IsActive = false });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Catalogue_SearchFiltersSortsAndPaginatesForCustomer()
    {
        await using var factory = new AuthApiFactory();
        await SeedCatalogueAsync(factory);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CreateJwtToken(AuthApiFactory.TestKeyBase64, "Customer", DateTime.UtcNow.AddMinutes(30)));

        var response = await client.GetAsync("/api/catalog/products?q=phone&minPrice=80&sort=priceDesc&page=1&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, body.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal("Phone Beta", body.RootElement.GetProperty("items")[0].GetProperty("productName").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/catalog/categories")).StatusCode);
    }

    [Fact]
    public async Task CustomerCartMergesDuplicateAddsValidatesStockAndStaysCustomerSpecific()
    {
        await using var factory = new AuthApiFactory();
        await SeedCatalogueAsync(factory);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CreateJwtToken(AuthApiFactory.TestKeyBase64, "Customer", DateTime.UtcNow.AddMinutes(30)));

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/cart/items", new { productId = 1, quantity = 2 })).StatusCode);
        var second = await client.PostAsJsonAsync("/api/cart/items", new { productId = 1, quantity = 2 });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        using var cart = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal(4, cart.RootElement.GetProperty("items")[0].GetProperty("quantity").GetInt32());
        Assert.Equal(400m, cart.RootElement.GetProperty("total").GetDecimal());

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CreateJwtToken(AuthApiFactory.TestKeyBase64, "Customer", DateTime.UtcNow.AddMinutes(30), userId: 100, email: "other@example.com"));
        using var otherCart = JsonDocument.Parse(await (await client.GetAsync("/api/cart")).Content.ReadAsStringAsync());
        Assert.Empty(otherCart.RootElement.GetProperty("items").EnumerateArray());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CreateJwtToken(AuthApiFactory.TestKeyBase64, "Customer", DateTime.UtcNow.AddMinutes(30)));

        var overStock = await client.PostAsJsonAsync("/api/cart/items", new { productId = 1, quantity = 2 });
        Assert.Equal(HttpStatusCode.Conflict, overStock.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/cart/items/1", new { quantity = 6 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/cart/items/1", new { quantity = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/api/cart/items/1")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CreateJwtToken(AuthApiFactory.TestKeyBase64, "Admin", DateTime.UtcNow.AddMinutes(30)));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/cart")).StatusCode);
    }
}
