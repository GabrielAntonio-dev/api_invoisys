using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// Status possíveis para um pedido
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// Pedido pendente de aprovação
    /// </summary>
    Pending = 0,
    
    /// <summary>
    /// Pedido aprovado
    /// </summary>
    Approved = 1,
    
    /// <summary>
    /// Pedido rejeitado
    /// </summary>
    Rejected = 2,
    
    /// <summary>
    /// Pedido cancelado
    /// </summary>
    Cancelled = 3,
    
    /// <summary>
    /// Pedido entregue
    /// </summary>
    Delivered = 4
}

/// <summary>
/// Papéis possíveis para um usuário
/// </summary>
public enum UserRole
{
    /// <summary>
    /// Usuário comum
    /// </summary>
    User = 0,
    
    /// <summary>
    /// Administrador do sistema
    /// </summary>
    Admin = 1,
    
    /// <summary>
    /// Gerente
    /// </summary>
    Manager = 2
}

/// <summary>
/// Representa um pedido no sistema
/// </summary>
public class Order
{
    /// <summary>
    /// Identificador único do pedido
    /// </summary>
    /// <example>123e4567-e89b-12d3-a456-426614174000</example>
    public Guid Id { get; set; }
    
    /// <summary>
    /// Número do pedido
    /// </summary>
    /// <example>1001</example>
    [StringLength(50, ErrorMessage = "O número do pedido não pode exceder 50 caracteres")]
    [RegularExpression(@"^[0-9]+$", ErrorMessage = "O número do pedido deve conter apenas dígitos")] 
    public string OrderNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Data da solicitação do pedido
    /// </summary>
    /// <example>2024-01-15T10:30:00Z</example>
    [Required(ErrorMessage = "A data da solicitação é obrigatória")]
    public DateTime RequestDate { get; set; }
    
    /// <summary>
    /// Data esperada de entrega
    /// </summary>
    /// <example>2024-01-25T17:00:00Z</example>
    [CustomValidation(typeof(OrderValidator), "ValidateDeliveryDate")]
    public DateTime? ExpectedDeliveryDate { get; set; }
    
    /// <summary>
    /// Observações adicionais sobre o pedido
    /// </summary>
    /// <example>Entrega urgente - cliente VIP</example>
    [StringLength(500, ErrorMessage = "As observações não podem exceder 500 caracteres")]
    public string? Notes { get; set; }
    
    /// <summary>
    /// Lista de itens do pedido
    /// </summary>
    public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    
    /// <summary>
    /// Status atual do pedido
    /// </summary>
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    
    /// <summary>
    /// ID do usuário que criou o pedido
    /// </summary>
    [Required(ErrorMessage = "O usuário criador é obrigatório")]
    public Guid UserId { get; set; }
    
    /// <summary>
    /// Usuário que criou o pedido (navegação)
    /// </summary>
    public User? CreatedBy { get; set; }
    
    /// <summary>
    /// Data de criação do pedido
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Data da última atualização do pedido
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
    
    /// <summary>
    /// ID do usuário que fez a última atualização
    /// </summary>
    public Guid? UpdatedBy { get; set; }
    
    /// <summary>
    /// Indica se o pedido foi excluído (soft delete)
    /// </summary>
    public bool IsDeleted { get; set; } = false;
    
    /// <summary>
    /// Data da exclusão do pedido
    /// </summary>
    public DateTime? DeletedAt { get; set; }
    
    /// <summary>
    /// ID do usuário que excluiu o pedido
    /// </summary>
    public Guid? DeletedBy { get; set; }
    
    /// <summary>
    /// Valor total do pedido (calculado)
    /// </summary>
    public decimal TotalAmount => Items.Sum(i => i.Quantity * i.UnitPrice);
    
    /// <summary>
    /// Quantidade total de itens no pedido (calculado)
    /// </summary>
    public int TotalItems => Items.Sum(i => i.Quantity);
}

/// <summary>
/// Representa um item dentro de um pedido
/// </summary>
public class OrderItem
{
    /// <summary>
    /// Código do produto
    /// </summary>
    /// <example>PROD-001</example>
    [Required(ErrorMessage = "O código do produto é obrigatório")]
    [StringLength(20, ErrorMessage = "O código do produto não pode exceder 20 caracteres")]
    public string ProductCode { get; set; } = string.Empty;
    
    /// <summary>
    /// Quantidade do produto
    /// </summary>
    /// <example>2</example>
    [Range(1, int.MaxValue, ErrorMessage = "A quantidade deve ser um inteiro maior que zero")]
    public int Quantity { get; set; }
    
    /// <summary>
    /// Descrição do produto
    /// </summary>
    /// <example>Produto de alta qualidade</example>
    [Required(ErrorMessage = "A descrição do produto é obrigatória")]
    [StringLength(200, ErrorMessage = "A descrição não pode exceder 200 caracteres")]
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Preço unitário do produto
    /// </summary>
    /// <example>29.99</example>
    [Range(0.01, double.MaxValue, ErrorMessage = "O preço unitário deve ser maior que zero")]
    public decimal UnitPrice { get; set; }
}

/// <summary>
/// Representa um usuário do sistema
/// </summary>
public class User
{
    /// <summary>
    /// Identificador único do usuário
    /// </summary>
    public Guid Id { get; set; }
    
    /// <summary>
    /// Nome de usuário para login
    /// </summary>
    /// <example>admin</example>
    [Required(ErrorMessage = "O nome de usuário é obrigatório")]
    [StringLength(50, ErrorMessage = "O nome de usuário não pode exceder 50 caracteres")]
    public string Username { get; set; } = string.Empty;
    
    /// <summary>
    /// Senha do usuário (hash)
    /// </summary>
    [Required(ErrorMessage = "A senha é obrigatória")]
    public string PasswordHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Email do usuário
    /// </summary>
    /// <example>admin@exemplo.com</example>
    [EmailAddress(ErrorMessage = "Email inválido")]
    public string? Email { get; set; }
    
    /// <summary>
    /// Nome completo do usuário
    /// </summary>
    /// <example>Administrador do Sistema</example>
    [StringLength(100, ErrorMessage = "O nome não pode exceder 100 caracteres")]
    public string? FullName { get; set; }
    
    /// <summary>
    /// Papel do usuário no sistema
    /// </summary>
    public UserRole Role { get; set; } = UserRole.User;
    
    /// <summary>
    /// Indica se o usuário está ativo
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Data de criação do usuário
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Data da última atualização do usuário
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
    
    /// <summary>
    /// Data do último login
    /// </summary>
    public DateTime? LastLoginAt { get; set; }
}

/// <summary>
/// Dados de login do usuário
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// Nome de usuário
    /// </summary>
    /// <example>admin</example>
    [Required(ErrorMessage = "O nome de usuário é obrigatório")]
    public string Username { get; set; } = string.Empty;
    
    /// <summary>
    /// Senha do usuário
    /// </summary>
    /// <example>admin123</example>
    [Required(ErrorMessage = "A senha é obrigatória")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Resposta de autenticação com token JWT
/// </summary>
public class AuthResponse
{
    /// <summary>
    /// Token JWT para autenticação
    /// </summary>
    public string Token { get; set; } = string.Empty;
    
    /// <summary>
    /// Data de expiração do token
    /// </summary>
    public DateTime ExpiresAt { get; set; }
    
    /// <summary>
    /// Nome do usuário autenticado
    /// </summary>
    public string Username { get; set; } = string.Empty;
}

/// <summary>
/// Configurações do JWT
/// </summary>
public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationInMinutes { get; set; }
}

/// <summary>
/// Resultado paginado para listas
/// </summary>
public class PagedResult<T>
{
    /// <summary>
    /// Dados da página atual
    /// </summary>
    public List<T> Data { get; set; } = new List<T>();
    
    /// <summary>
    /// Número da página atual
    /// </summary>
    public int Page { get; set; }
    
    /// <summary>
    /// Tamanho da página
    /// </summary>
    public int PageSize { get; set; }
    
    /// <summary>
    /// Total de itens
    /// </summary>
    public int TotalCount { get; set; }
    
    /// <summary>
    /// Total de páginas
    /// </summary>
    public int TotalPages { get; set; }
    
    /// <summary>
    /// Indica se há próxima página
    /// </summary>
    public bool HasNextPage { get; set; }
    
    /// <summary>
    /// Indica se há página anterior
    /// </summary>
    public bool HasPreviousPage { get; set; }
}

/// <summary>
/// Validador customizado para regras de negócio
/// </summary>
public static class OrderValidator
{
    /// <summary>
    /// Valida se a data de entrega é futura em relação à data de solicitação
    /// </summary>
    /// <param name="deliveryDate">Data de entrega</param>
    /// <param name="context">Contexto de validação</param>
    /// <returns>Resultado da validação</returns>
    public static ValidationResult? ValidateDeliveryDate(DateTime? deliveryDate, ValidationContext context)
    {
        if (deliveryDate.HasValue)
        {
            var order = (Order)context.ObjectInstance;
            
            // A data de entrega deve ser futura em relação à data de solicitação
            if (deliveryDate.Value <= order.RequestDate)
            {
                return new ValidationResult("A data de entrega deve ser posterior à data de solicitação.");
            }
            
            // A data de entrega não deve ser muito distante (máximo 1 ano)
            if (deliveryDate.Value > order.RequestDate.AddYears(1))
            {
                return new ValidationResult("A data de entrega não pode ser superior a 1 ano da data de solicitação.");
            }
        }
        
        return ValidationResult.Success;
    }
}
