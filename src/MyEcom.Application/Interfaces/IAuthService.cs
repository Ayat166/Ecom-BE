using System.Threading.Tasks;
using MyEcom.Application.Models;
using MyEcom.Domain.Entities;

namespace MyEcom.Application.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(string username, string email, string password);
        Task<AuthResult> LoginAsync(string username, string password);
        Task<AuthResult> RefreshTokenAsync(string refreshToken);
    }
}
