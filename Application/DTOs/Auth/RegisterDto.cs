using Domain.Enum;

namespace Application.DTOs
{
    public class RegisterDto
    {
        public string? UserName { get; set; } 
        public string? Email { get; set; } 
        public string? Password { get; set; } 
        public Gender? Gender { get; set; }
    }
}
