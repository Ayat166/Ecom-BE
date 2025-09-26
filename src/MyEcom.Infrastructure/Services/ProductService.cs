using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using MyEcom.Application.Interfaces;
using MyEcom.Domain.Entities;
using MyEcom.Persistence;

namespace MyEcom.Infrastructure.Services
{
    public class ProductService : IProductService
    {
        private readonly MyEcomDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly string _imagePath;

        public ProductService(MyEcomDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
            _imagePath = Path.Combine(_environment.WebRootPath, "images");

            if (!Directory.Exists(_imagePath))
                Directory.CreateDirectory(_imagePath);
        }

        private string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return fileName;

            // Remove path characters and replace spaces with underscores
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = new string(fileName
                .Where(ch => !invalidChars.Contains(ch))
                .ToArray())
                .Replace(" ", "_")
                .Replace("%20", "_");

            return sanitized;
        }

        public async Task<Product> CreateProductAsync(Product product, byte[] imageBytes, string fileName)
        {
            if (await _context.Products.AnyAsync(p => p.ProductCode == product.ProductCode))
                throw new InvalidOperationException("Product code already exists"); // Changed from Exception

            if (imageBytes != null && imageBytes.Length > 0 && !string.IsNullOrEmpty(fileName))
            {
                var sanitizedFileName = SanitizeFileName(fileName);
                var savedFileName = $"{product.ProductCode}_{sanitizedFileName}";
                var filePath = Path.Combine(_imagePath, savedFileName);

                // Log for debugging
                Console.WriteLine($"Saving image to: {filePath}");

                await File.WriteAllBytesAsync(filePath, imageBytes);

                // Verify file was created
                if (File.Exists(filePath))
                {
                    Console.WriteLine($"File successfully created: {savedFileName}");
                    product.ImagePath = $"/images/{savedFileName}";
                }
                else
                {
                    Console.WriteLine("ERROR: File was not created");
                    throw new IOException("Failed to save image file"); // Changed from Exception
                }
            }

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return product;
        }

        public async Task<IEnumerable<Product>> GetProductsAsync()
            => await _context.Products.ToListAsync();

        public async Task<Product?> GetProductByIdAsync(Guid id)
            => await _context.Products.FirstOrDefaultAsync(p => p.Id == id);

        public async Task<Product?> UpdateProductAsync(Guid id, Product product, byte[]? imageBytes, string? fileName)
        {
            var existing = await _context.Products.FindAsync(id);
            if (existing == null) return null;

            // Only update product code if it's different
            if (existing.ProductCode != product.ProductCode)
            {
                if (await _context.Products.AnyAsync(p => p.ProductCode == product.ProductCode && p.Id != id))
                    throw new InvalidOperationException("Product code already exists"); // Changed from Exception

                existing.ProductCode = product.ProductCode;
            }

            existing.Category = product.Category;
            existing.Name = product.Name;
            existing.Price = product.Price;
            existing.MinimumQuantity = product.MinimumQuantity;
            existing.DiscountRate = product.DiscountRate;

            if (imageBytes != null && imageBytes.Length > 0 && !string.IsNullOrEmpty(fileName))
            {
                var sanitizedFileName = SanitizeFileName(fileName);
                var savedFileName = $"{existing.ProductCode}_{sanitizedFileName}";
                var filePath = Path.Combine(_imagePath, savedFileName);

                // Delete old image if it exists
                if (!string.IsNullOrEmpty(existing.ImagePath))
                {
                    var oldFilePath = Path.Combine(_environment.WebRootPath, existing.ImagePath.TrimStart('/'));
                    if (File.Exists(oldFilePath))
                    {
                        File.Delete(oldFilePath);
                    }
                }

                await File.WriteAllBytesAsync(filePath, imageBytes);
                existing.ImagePath = $"/images/{savedFileName}";
            }

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteProductAsync(Guid id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return false;

            // Delete associated image file
            if (!string.IsNullOrEmpty(product.ImagePath))
            {
                var filePath = Path.Combine(_environment.WebRootPath, product.ImagePath.TrimStart('/'));
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}