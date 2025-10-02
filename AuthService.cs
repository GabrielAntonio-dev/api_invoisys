using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Serviço responsável pela autenticação e geração de tokens JWT
/// </summary>
public class AuthService
{
    private readonly JwtSettings _jwtSettings;
    private readonly List<User> _users;

    public AuthService(JwtSettings jwtSettings)
    {
        _jwtSettings = jwtSettings;
        _users = new List<User>
        {
            new User
            {
                Id = Guid.NewGuid(),
                Username = "admin",
                PasswordHash = HashPassword("admin123"),
                Email = "admin@exemplo.com",
                FullName = "Administrador do Sistema",
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                Id = Guid.NewGuid(),
                Username = "user",
                PasswordHash = HashPassword("user123"),
                Email = "user@exemplo.com",
                FullName = "Usuário Padrão",
                Role = UserRole.User,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        };
    }

    /// <summary>
    /// Autentica um usuário e retorna um token JWT
    /// </summary>
    /// <param name="username">Nome de usuário</param>
    /// <param name="password">Senha</param>
    /// <returns>Token JWT se autenticação for bem-sucedida, null caso contrário</returns>
    public AuthResponse? Authenticate(string username, string password)
    {
        var user = _users.FirstOrDefault(u => u.Username == username);
        
        if (user == null || !VerifyPassword(password, user.PasswordHash) || !user.IsActive)
        {
            return null;
        }

        // Atualizar último login
        user.LastLoginAt = DateTime.UtcNow;

        var token = GenerateJwtToken(user);
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes);

        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            Username = user.Username
        };
    }

    /// <summary>
    /// Gera um token JWT para o usuário
    /// </summary>
    private string GenerateJwtToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtSettings.SecretKey);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim("FullName", user.FullName ?? "")
            }),
            Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    /// <summary>
    /// Gera hash da senha usando SHA256
    /// </summary>
    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }

    /// <summary>
    /// Verifica se a senha fornecida corresponde ao hash armazenado
    /// </summary>
    private bool VerifyPassword(string password, string hash)
    {
        var hashedPassword = HashPassword(password);
        return hashedPassword == hash;
    }
}
