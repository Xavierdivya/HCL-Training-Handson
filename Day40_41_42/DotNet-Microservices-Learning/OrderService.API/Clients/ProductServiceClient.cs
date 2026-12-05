
using System.Net;
using System.Net.Http.Json;
using OrderService.API.DTOs;

namespace OrderService.API.Clients;

public class ProductServiceClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ProductServiceClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<ProductServiceResponse?> GetProductByIdAsync(int productId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient("ProductService");

            var response = await httpClient.GetAsync(
                $"api/products/{productId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var product = await response.Content
                .ReadFromJsonAsync<ProductServiceResponse>();

            if (product is null)
            {
                throw new HttpRequestException(
                    "ProductService returned an empty response.");
            }

            return product;
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException(
                "Unable to communicate with ProductService.", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new HttpRequestException(
                "ProductService request timed out or was cancelled.", ex);
        }
    }
}
