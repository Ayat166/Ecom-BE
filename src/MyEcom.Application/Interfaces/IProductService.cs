using MyEcom.Domain.Entities;

namespace MyEcom.Application.Interfaces
{
    public interface IProductService
    {
        Task<Product> CreateProductAsync(Product product, byte[]? imageBytes, string? fileName);
        Task<Product?> UpdateProductAsync(Guid id, Product product, byte[]? imageBytes, string? fileName);
        Task<IEnumerable<Product>> GetProductsAsync();
        Task<Product?> GetProductByIdAsync(Guid id);
        Task<bool> DeleteProductAsync(Guid id);
    }
}
