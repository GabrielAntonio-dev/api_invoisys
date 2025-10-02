using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Realiza login na API
    /// </summary>
    /// <param name="loginRequest">Dados de login (usuário e senha)</param>
    /// <returns>Token JWT para autenticação</returns>
    /// <response code="200">Login realizado com sucesso</response>
    /// <response code="400">Dados de login inválidos</response>
    /// <response code="401">Credenciais inválidas</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public IActionResult Login([FromBody] LoginRequest loginRequest)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var authResponse = _authService.Authenticate(loginRequest.Username, loginRequest.Password);
        
        if (authResponse == null)
        {
            return Unauthorized(new { message = "Usuário ou senha inválidos" });
        }

        return Ok(authResponse);
    }

    /// <summary>
    /// Verifica se o token JWT é válido
    /// </summary>
    /// <returns>Informações do usuário autenticado</returns>
    /// <response code="200">Token válido</response>
    /// <response code="401">Token inválido ou expirado</response>
    [HttpGet("validate")]
    [Authorize]
    [ProducesResponseType(200)]
    [ProducesResponseType(401)]
    public IActionResult ValidateToken()
    {
        var username = User.Identity?.Name ?? "Usuário";
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var fullName = User.FindFirst("FullName")?.Value;

        return Ok(new
        {
            message = "Token válido",
            username,
            userId,
            email,
            fullName
        });
    }

    /// <summary>
    /// Obtém informações sobre usuários disponíveis para teste
    /// </summary>
    /// <returns>Lista de usuários de teste</returns>
    /// <response code="200">Lista de usuários retornada com sucesso</response>
    [HttpGet("test-users")]
    [ProducesResponseType(200)]
    public IActionResult GetTestUsers()
    {
        var testUsers = new[]
        {
            new { username = "admin", password = "admin123", description = "Administrador do sistema" },
            new { username = "user", password = "user123", description = "Usuário padrão" }
        };

        return Ok(new
        {
            message = "Usuários de teste disponíveis",
            users = testUsers,
            note = "Use estes usuários para testar a autenticação"
        });
    }
}
