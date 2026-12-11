
using Application.Contracts.InfrastructureContracts;
using Application.Configurations;
using Application.DTOs;
using Application.DTOs.ValidationDto;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.InfrastructureServices
{
    public class AuthService(
        UserManager<ApplicationUser> userManager,
        IOptions<JwtOptions> jwtOptions,
        SignInManager<ApplicationUser> signInManager) : IAuthService
    {
        private readonly JwtOptions JWTOptions = jwtOptions.Value;

        public async Task<RegisterResult> RegisterAsync(RegisterDto registerDto)
        {
            // It handles duplicates and returns IdentityErrors if user creation fails.
            var identityResult = await userManager.CreateAsync(
                new ApplicationUser()
                {
                    UserName = registerDto.UserName,
                    Email = registerDto.Email
                },
                registerDto.Password!
            );

            if (!identityResult.Succeeded)
            {
                var errors = identityResult.Errors.Select(e => new AuthError(
                    Field: e.Code switch
                    {
                        // Email
                        nameof(IdentityErrorDescriber.DuplicateEmail) => "Email",
                        nameof(IdentityErrorDescriber.InvalidEmail) => "Email",

                        // Username
                        nameof(IdentityErrorDescriber.DuplicateUserName) => "Username",
                        nameof(IdentityErrorDescriber.InvalidUserName) => "Username",

                        // Password
                        nameof(IdentityErrorDescriber.PasswordTooShort) => "Password",
                        nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "Password",
                        nameof(IdentityErrorDescriber.PasswordRequiresLower) => "Password",
                        nameof(IdentityErrorDescriber.PasswordRequiresUpper) => "Password",
                        nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => "Password",
                        nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "Password",
                        nameof(IdentityErrorDescriber.PasswordMismatch) => "Password",

                        // Roles
                        nameof(IdentityErrorDescriber.DuplicateRoleName) => "RoleName",
                        nameof(IdentityErrorDescriber.InvalidRoleName) => "RoleName",

                        // Top-level banner fallback
                        _ => string.Empty
                    },
                    Description: e.Description
                )).ToList();

                return RegisterResult.Failure(errors);
            }

            return RegisterResult.Success();
        }

        public async Task<LoginResult> LoginAsync(LoginDto loginDTO)
        {
            // 1. Find user by username.
            var dbUser = await userManager.FindByNameAsync(loginDTO.UserName!);

            if (dbUser is null)
                return LoginResult.Failure(
                    "InvalidCredentials",
                    "Invalid email or password."
                );

            // 2. Check password and apply lockout rules.
            var result = await signInManager.CheckPasswordSignInAsync(
                dbUser,
                loginDTO.Password!,
                lockoutOnFailure: true
            );

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                    return LoginResult.Failure(
                        "UserName",
                        "Account is locked due to multiple failed attempts."
                    );

                if (result.IsNotAllowed)
                    return LoginResult.Failure(
                        "Email",
                        "You must confirm your email before logging in."
                    );

                return LoginResult.Failure(
                    "InvalidCredentials",
                    "Invalid email or password."
                );
            }

            // 3. Generate Access Token.
            (string token, DateTime expirationUtc) =
                await CreateTokenAsync(dbUser);

            // 4. Generate and save Refresh Token.
            var refreshToken =
                await GenerateAndSaveRefreshTokenAsync(dbUser);

            // 5. Return login result.
            return new LoginResult
            {
                Succeeded = true,

                TokenResponse = new TokenResponse
                {
                    AccessToken = token,
                    RefreshToken = refreshToken
                },

                ExpirationUtc = expirationUtc
            };
        }

        private async Task<string> GenerateAndSaveRefreshTokenAsync(
            ApplicationUser user)
        {
            string refreshToken = GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTimeOffset.UtcNow.AddDays(3);

            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                var errors = string.Join("; ",updateResult.Errors.Select(e => e.Description));

                throw new InvalidOperationException($"Failed to save Refresh Token: {errors}");
            }

            return refreshToken;
        }

        private string GenerateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(bytes);
        }

        private async Task<(string Token, DateTime ExpirationUtc)>CreateTokenAsync(ApplicationUser dbUser)
        {
            var userRoles = await userManager.GetRolesAsync(dbUser);

            List<Claim> userClaims =
            [
                new Claim(ClaimTypes.NameIdentifier, dbUser.Id),
                new Claim(ClaimTypes.Name, dbUser.UserName!),

                ..userRoles.Select(r =>
                    new Claim(ClaimTypes.Role, r)),

                // JWT standard claim: JTI (JWT ID).
                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()
                )
            ];

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(JWTOptions.Token)
            );

            var signingCredentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256
            );

            var expiration = DateTime.UtcNow.AddMinutes(
                JWTOptions.ExpiryMinutes
            );

            JwtSecurityToken myToken = new JwtSecurityToken(
                issuer: JWTOptions.Issuer,
                audience: JWTOptions.Audience,
                expires: expiration,
                claims: userClaims,
                signingCredentials: signingCredentials
            );

            string token = new JwtSecurityTokenHandler()
                .WriteToken(myToken);

            return (token, expiration);
        }

        public async Task<TokenResponse?> RefreshTokensAsync(
            RefreshTokenRequestDto request)
        {
            if (request is null ||
                string.IsNullOrEmpty(request.RefreshToken))
            {
                return null;
            }

            ApplicationUser? user = await ValidateRefreshToken(
                request.RefreshToken,
                request.UserId
            );

            if (user is null)
                return null;

            return await GenreateTokenResponseAsync(user);
        }

        public async Task<TokenResponse> GenreateTokenResponseAsync(
            ApplicationUser user)
        {
            var token = await CreateTokenAsync(user);

            return new TokenResponse
            {
                RefreshToken = await GenerateAndSaveRefreshTokenAsync(user),

                AccessToken = token.Token
            };
        }

        private async Task<ApplicationUser?> ValidateRefreshToken(
            string refreshToken,
            Guid userId)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());

            if (user is null ||
                user.RefreshToken != refreshToken ||
                user.RefreshTokenExpiryTime is null ||
                user.RefreshTokenExpiryTime.Value <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            return user;
        }
    }
}
