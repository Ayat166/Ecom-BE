using MyEcom.Domain.Entities;

namespace MyEcom.Application.Interfaces
{
    public interface IJwtService
    {
        string GenerateAccessToken(User user);
        RefreshToken GenerateRefreshToken();
    }
}
