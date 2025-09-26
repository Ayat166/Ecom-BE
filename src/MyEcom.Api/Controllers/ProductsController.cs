using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyEcom.Application.Interfaces;
using MyEcom.Domain.Entities;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace MyEcom.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(IProductService productService, ILogger<ProductsController> logger)
        {
            _productService = productService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userName = User.FindFirst(ClaimTypes.Name)?.Value;

                _logger.LogInformation("User {UserName} ({UserId}) is accessing products", userName, userId);

                var products = await _productService.GetProductsAsync();

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var productsWithFullUrls = products.Select(p => new
                {
                    p.Id,
                    p.Category,
                    p.ProductCode,
                    p.Name,
                    ImagePath = !string.IsNullOrEmpty(p.ImagePath) ? $"{baseUrl}{p.ImagePath}" : null,
                    p.Price,
                    p.MinimumQuantity,
                    p.DiscountRate
                });

                return Ok(productsWithFullUrls);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access attempt to products");
                return Unauthorized("Access denied. Authentication required.");
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument when retrieving products");
                return BadRequest($"Invalid request: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Service operation failed when retrieving products");
                return StatusCode(503, "Service temporarily unavailable. Please try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error retrieving products");
                return StatusCode(500, "An unexpected error occurred while retrieving products.");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return BadRequest("Invalid product ID format.");
                }

                var product = await _productService.GetProductByIdAsync(id);
                if (product == null)
                {
                    return NotFound($"Product with ID {id} was not found.");
                }

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var productWithFullUrl = new
                {
                    product.Id,
                    product.Category,
                    product.ProductCode,
                    product.Name,
                    ImagePath = !string.IsNullOrEmpty(product.ImagePath) ? $"{baseUrl}{product.ImagePath}" : null,
                    product.Price,
                    product.MinimumQuantity,
                    product.DiscountRate
                };

                return Ok(productWithFullUrl);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument when retrieving product {ProductId}", id);
                return BadRequest($"Invalid request: {ex.Message}");
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Product {ProductId} not found", id);
                return NotFound($"Product with ID {id} was not found.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error retrieving product {ProductId}", id);
                return StatusCode(500, "An unexpected error occurred while retrieving the product.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromForm] ProductFormDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage));
                    return BadRequest(new { Errors = errors });
                }

                // Additional validation
                if (string.IsNullOrWhiteSpace(dto.ProductCode))
                    return BadRequest("Product code is required.");

                if (string.IsNullOrWhiteSpace(dto.Name))
                    return BadRequest("Product name is required.");

                if (dto.Price <= 0)
                    return BadRequest("Price must be greater than zero.");

                if (dto.MinimumQuantity <= 0)
                    return BadRequest("Minimum quantity must be greater than zero.");

                if (dto.DiscountRate < 0 || dto.DiscountRate > 1)
                    return BadRequest("Discount rate must be between 0 and 1.");

                byte[]? imageBytes = null;
                string? fileName = null;

                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
                    var fileExtension = Path.GetExtension(dto.ImageFile.FileName).ToLower();
                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        return BadRequest($"Invalid file type. Allowed types: {string.Join(", ", allowedExtensions)}");
                    }

                    if (dto.ImageFile.Length > 5 * 1024 * 1024)
                    {
                        return BadRequest("File size too large. Maximum size is 5MB.");
                    }

                    using var ms = new MemoryStream();
                    await dto.ImageFile.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                    fileName = dto.ImageFile.FileName;
                }

                var product = new Product
                {
                    Id = Guid.NewGuid(),
                    ProductCode = dto.ProductCode.Trim(),
                    Category = dto.Category?.Trim(),
                    Name = dto.Name.Trim(),
                    Price = dto.Price,
                    MinimumQuantity = dto.MinimumQuantity,
                    DiscountRate = dto.DiscountRate
                };

                var created = await _productService.CreateProductAsync(product, imageBytes, fileName);

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var result = new
                {
                    created.Id,
                    created.Category,
                    created.ProductCode,
                    created.Name,
                    ImagePath = !string.IsNullOrEmpty(created.ImagePath) ? $"{baseUrl}{created.ImagePath}" : null,
                    created.Price,
                    created.MinimumQuantity,
                    created.DiscountRate
                };

                return CreatedAtAction(nameof(GetById), new { id = created.Id }, result);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
            {
                _logger.LogWarning(ex, "Duplicate product code attempt: {ProductCode}", dto.ProductCode);
                return Conflict($"A product with code '{dto.ProductCode}' already exists.");
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument when creating product");
                return BadRequest($"Invalid product data: {ex.Message}");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "IO error when saving product image");
                return StatusCode(507, "Insufficient storage. Unable to save product image.");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized attempt to create product");
                return Unauthorized("You do not have permission to create products.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error when creating product");
                return StatusCode(503, "Database error. Please try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating product");
                return StatusCode(500, "An unexpected error occurred while creating the product.");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromForm] ProductFormDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage));
                    return BadRequest(new { Errors = errors });
                }

                if (id == Guid.Empty)
                {
                    return BadRequest("Invalid product ID format.");
                }

                // Additional validation
                if (string.IsNullOrWhiteSpace(dto.ProductCode))
                    return BadRequest("Product code is required.");

                if (string.IsNullOrWhiteSpace(dto.Name))
                    return BadRequest("Product name is required.");

                if (dto.Price <= 0)
                    return BadRequest("Price must be greater than zero.");

                if (dto.MinimumQuantity <= 0)
                    return BadRequest("Minimum quantity must be greater than zero.");

                byte[]? imageBytes = null;
                string? fileName = null;

                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
                    var fileExtension = Path.GetExtension(dto.ImageFile.FileName).ToLower();
                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        return BadRequest($"Invalid file type. Allowed types: {string.Join(", ", allowedExtensions)}");
                    }

                    if (dto.ImageFile.Length > 5 * 1024 * 1024)
                    {
                        return BadRequest("File size too large. Maximum size is 5MB.");
                    }

                    using var ms = new MemoryStream();
                    await dto.ImageFile.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                    fileName = dto.ImageFile.FileName;
                }

                var product = new Product
                {
                    ProductCode = dto.ProductCode.Trim(),
                    Category = dto.Category?.Trim(),
                    Name = dto.Name.Trim(),
                    Price = dto.Price,
                    MinimumQuantity = dto.MinimumQuantity,
                    DiscountRate = dto.DiscountRate
                };

                var updated = await _productService.UpdateProductAsync(id, product, imageBytes, fileName);
                if (updated == null)
                {
                    return NotFound($"Product with ID {id} was not found.");
                }

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var result = new
                {
                    updated.Id,
                    updated.Category,
                    updated.ProductCode,
                    updated.Name,
                    ImagePath = !string.IsNullOrEmpty(updated.ImagePath) ? $"{baseUrl}{updated.ImagePath}" : null,
                    updated.Price,
                    updated.MinimumQuantity,
                    updated.DiscountRate
                };

                return Ok(result);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
            {
                _logger.LogWarning(ex, "Duplicate product code attempt during update: {ProductCode}", dto.ProductCode);
                return Conflict($"A product with code '{dto.ProductCode}' already exists.");
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument when updating product {ProductId}", id);
                return BadRequest($"Invalid product data: {ex.Message}");
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Product {ProductId} not found for update", id);
                return NotFound($"Product with ID {id} was not found.");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "IO error when updating product image for product {ProductId}", id);
                return StatusCode(507, "Insufficient storage. Unable to update product image.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error when updating product {ProductId}", id);
                return StatusCode(503, "Database error. Please try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating product {ProductId}", id);
                return StatusCode(500, "An unexpected error occurred while updating the product.");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return BadRequest("Invalid product ID format.");
                }

                var deleted = await _productService.DeleteProductAsync(id);
                if (!deleted)
                {
                    return NotFound($"Product with ID {id} was not found.");
                }

                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Product {ProductId} not found for deletion", id);
                return NotFound($"Product with ID {id} was not found.");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "IO error when deleting product image for product {ProductId}", id);
                return StatusCode(507, "Error deleting product image. The product record was removed but the image file could not be deleted.");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized attempt to delete product {ProductId}", id);
                return Unauthorized("You do not have permission to delete products.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error when deleting product {ProductId}", id);
                return StatusCode(503, "Database error. Please try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error deleting product {ProductId}", id);
                return StatusCode(500, "An unexpected error occurred while deleting the product.");
            }
        }
    }


}