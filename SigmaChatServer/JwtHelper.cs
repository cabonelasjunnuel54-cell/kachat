using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace SigmaChatServer
{
    public static class JwtHelper
    {
        // In production, this should be stored securely (e.g., in configuration or environment variables)
        private static readonly string SecretKey = "YourSecretKeyHere_MakeItLongAndSecure_AtLeast256Bits_ForProduction";
        private static readonly string Issuer = "SigmaChat";
        private static readonly string Audience = "SigmaChat-API";

        public static string GenerateToken(string username, int userId, TimeSpan? expiry = null)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(SecretKey);
            
            var expiryTime = expiry ?? TimeSpan.FromDays(7); // Default 7 days

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, username),
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim("username", username),
                    new Claim("userId", userId.ToString())
                }),
                Expires = DateTime.UtcNow.Add(expiryTime),
                Issuer = Issuer,
                Audience = Audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public static ClaimsPrincipal ValidateToken(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(SecretKey);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                SecurityToken validatedToken;
                var principal = tokenHandler.ValidateToken(token, validationParameters, out validatedToken);
                return principal;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string GetUsernameFromToken(string token)
        {
            try
            {
                var principal = ValidateToken(token);
                return principal?.FindFirst("username")?.Value;
            }
            catch
            {
                return null;
            }
        }

        public static int GetUserIdFromToken(string token)
        {
            try
            {
                var principal = ValidateToken(token);
                var userIdClaim = principal?.FindFirst("userId")?.Value;
                return int.TryParse(userIdClaim, out int userId) ? userId : -1;
            }
            catch
            {
                return -1;
            }
        }

        public static bool IsTokenValid(string token)
        {
            return ValidateToken(token) != null;
        }
    }
} 