using Microsoft.EntityFrameworkCore;
using MyEcom.Application.Interfaces;
using MyEcom.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MyEcom.Persistence.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly MyEcomDbContext _context;

        public ProductRepository(MyEcomDbContext context)
        {
            _context = context;
        }

        public async Task<Product?> GetByIdAsync(Guid id) =>
            await _context.Products.FirstOrDefaultAsync(p => p.Id == id);

        public async Task<Product?> GetByProductCodeAsync(string code) =>
            await _context.Products.FirstOrDefaultAsync(p => p.ProductCode == code);

        public async Task<IEnumerable<Product>> GetAllAsync() =>
            await _context.Products.ToListAsync();

        public async Task AddAsync(Product product) =>
            await _context.Products.AddAsync(product);

        public Task UpdateAsync(Product product)
        {
            _context.Products.Update(product);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Product product)
        {
            _context.Products.Remove(product);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync() =>
            await _context.SaveChangesAsync();
    }
}
