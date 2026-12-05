
using Microsoft.AspNetCore.Mvc;
using ProductService.API.DTOs;
using ProductService.API.Services;

namespace ProductService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    // Diagnostic endpoint to identify which replica handles the request
    [HttpGet("instance")]
    public IActionResult GetInstance()
    {
        return Ok(new
        {
            MachineName = Environment.MachineName,
            ProcessId = Environment.ProcessId,
            LocalPort = HttpContext.Connection.LocalPort
        });
    }

    // GET: api/products
    [HttpGet]
    public ActionResult<IReadOnlyCollection<ProductResponse>> GetAll()
    {
        return Ok(_productService.GetAll());
    }

    // GET: api/products/1
    [HttpGet("{id:int}")]
    public ActionResult<ProductResponse> GetById(int id)
    {
        var product = _productService.GetById(id);

        return product is null ? NotFound() : Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public ActionResult<ProductResponse> Create(CreateProductRequest request)
    {
        var product = _productService.Create(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            product);
    }

    // PUT: api/products/1
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, UpdateProductRequest request)
    {
        return _productService.Update(id, request)
            ? NoContent()
            : NotFound();
    }

    // DELETE: api/products/1
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        return _productService.Delete(id)
            ? NoContent()
            : NotFound();
    }
}
