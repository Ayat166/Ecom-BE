using Microsoft.EntityFrameworkCore;
using MyEcom.Application.Interfaces;
using MyEcom.Domain.Entities;
using System.Threading.Tasks;

namespace MyEcom.Persistence.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly MyEcomDbContext _context;

        public UserRepository(MyEcomDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByIdAsync(Guid id) =>
            await _context.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Id == id);

        public async Task<User?> GetByUserNameAsync(string userName) =>
            await _context.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.UserName == userName);

        public async Task<User?> GetByEmailAsync(string email) =>
            await _context.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Email == email);

        public async Task AddAsync(User user) => await _context.Users.AddAsync(user);

        public Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
    }
}
