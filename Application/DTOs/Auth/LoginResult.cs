using Application.DTOs;

namespace Application.DTOs.ValidationDto
{
    public class LoginResult
    {
        public bool Succeeded { get; set; }
        public TokenResponse? TokenResponse { get; set; }
        public DateTime? ExpirationUtc { get; set; }

        public AuthError? Error { get; set; }
        public static LoginResult Success(string accessToken, string refreshToken,DateTime expires)
            => new LoginResult { Succeeded = true, TokenResponse = new TokenResponse{AccessToken= accessToken, RefreshToken= refreshToken}, ExpirationUtc = expires };
        public static LoginResult Failure(string field, string description)
            => new LoginResult { Succeeded = false, Error = new AuthError(field, description) };
    }
}

