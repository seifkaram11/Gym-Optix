using Domain.Enum;
using Microsoft.AspNetCore.Identity;
// using Domain.Enums;

namespace Infrastructure.Data
{
    public class ApplicationUser : IdentityUser
    {
        public Gender Gender { get; set; }
    }
}
