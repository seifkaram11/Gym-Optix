using Domain.Enum;
using Microsoft.AspNetCore.Identity;
// using Domain.Enums;

namespace Infrastructure.Data
{
    public class ApplicationUser : IdentityUser
    {
        public Gender Gender { get; set; }
        public string? RefreshToken{get;set;}
        public DateTimeOffset? RefreshTokenExpiryTime{get;set;}
    }
}
