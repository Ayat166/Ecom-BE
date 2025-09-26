using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyEcom.Domain.Entities
{
    public class RefreshToken
    {
        public Guid Id { get; set; }

        public string Token { get; set; } = string.Empty;

        public DateTime Expires { get; set; }

        public DateTime Created { get; set; } = DateTime.UtcNow;

        public DateTime? Revoked { get; set; }

        // A refresh token is valid if it’s not expired and not revoked
        public bool IsActive => Revoked == null && !IsExpired;

        public bool IsExpired => DateTime.UtcNow >= Expires;

        // Foreign key to User
        public Guid UserId { get; set; }
        public User User { get; set; }
    }
    

}
