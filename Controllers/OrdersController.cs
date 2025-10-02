using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/[controller]")]
[Authorize] // Requer autenticação para todos os endpoints
public class OrdersController : ControllerBase
{
    private readonly OrderRepository _repo;
    private readonly IMemoryCache _cache;
    private readonly MemoryCacheEntryOptions _cacheOptions = new MemoryCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) // Aumentado de 30s para 10min
    };

    public OrdersController(OrderRepository repo, IMemoryCache cache)
    {
        _repo = repo;
        _cache = cache;
    }

    /// <summary>
    /// Obtém todos os pedidos com paginação
    /// </summary>
    /// <param name="page">Número da página (padrão: 1)</param>
    /// <param name="pageSize">Tamanho da página (padrão: 50, máximo: 100)</param>
    /// <returns>Lista paginada de pedidos</returns>
    /// <response code="200">Retorna a lista de pedidos com sucesso</response>
    /// <response code="401">Token de autenticação inválido ou ausente</response>
    /// <response code="500">Erro interno do servidor</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<Order>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> GetAll(int page = 1, int pageSize = 50)
    {
        // Validar parâmetros de paginação
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 50;
        if (pageSize > 100) pageSize = 100; // Limite máximo
        
        var cacheKey = $"orders_all_page_{page}_size_{pageSize}";
        
        if (!_cache.TryGetValue(cacheKey, out PagedResult<Order>? result))
        {
            var all = await _repo.GetAllAsync();
            
            var totalCount = all.Count;
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            var skip = (page - 1) * pageSize;
            
            var pagedOrders = all.Skip(skip).Take(pageSize).ToList();
            
            result = new PagedResult<Order>
            {
                Data = pagedOrders,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            };
            
            _cache.Set(cacheKey, result, _cacheOptions);
        }
        
        return Ok(result);
    }

    /// <summary>
    /// Obtém um pedido específico pelo ID
    /// </summary>
    /// <param name="id">ID único do pedido</param>
    /// <returns>Dados do pedido solicitado</returns>
    /// <response code="200">Retorna o pedido com sucesso</response>
    /// <response code="401">Token de autenticação inválido ou ausente</response>
    /// <response code="404">Pedido não encontrado</response>
    /// <response code="500">Erro interno do servidor</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Order), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var order = await _repo.GetByIdAsync(id);
        if (order == null) return NotFound();
        return Ok(order);
    }

    /// <summary>
    /// Cria um novo pedido
    /// </summary>
    /// <param name="order">Dados do pedido a ser criado</param>
    /// <returns>Dados do pedido criado</returns>
    /// <response code="201">Pedido criado com sucesso</response>
    /// <response code="400">Dados inválidos fornecidos</response>
    /// <response code="401">Token de autenticação inválido ou ausente</response>
    /// <response code="500">Erro interno do servidor</response>
    [HttpPost]
    [ProducesResponseType(typeof(Order), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> Create([FromBody] Order order)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        order.Id = Guid.NewGuid(); // ✅ Gera ID único antes de salvar
        
        // Obter ID do usuário autenticado
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            order.UserId = userId;
        }
        else
        {
            return BadRequest("Usuário não identificado");
        }
        
        await _repo.CreateAsync(order);
        
        // Limpar todos os caches de paginação
        var cacheKeys = new List<string>();
        for (int i = 1; i <= 10; i++) // Limpar primeiras 10 páginas
        {
            for (int size = 10; size <= 100; size += 10)
            {
                cacheKeys.Add($"orders_all_page_{i}_size_{size}");
            }
        }
        
        foreach (var key in cacheKeys)
        {
            _cache.Remove(key);
        }

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>
    /// Exclui (soft delete) um pedido pelo número
    /// </summary>
    /// <param name="orderNumber">Número do pedido</param>
    /// <returns>Nenhum conteúdo se excluído, 404 se não encontrado</returns>
    /// <response code="204">Pedido excluído com sucesso</response>
    /// <response code="401">Token inválido ou ausente</response>
    /// <response code="404">Pedido não encontrado</response>
    [HttpDelete("{orderNumber}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteByOrderNumber(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return BadRequest("Número do pedido é obrigatório");
        }

        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var deleted = await _repo.DeleteByOrderNumberAsync(orderNumber, userId);
        if (!deleted)
        {
            return NotFound();
        }

        // Limpar caches de paginação pois a lista mudou
        var cacheKeys = new List<string>();
        for (int i = 1; i <= 10; i++)
        {
            for (int size = 10; size <= 100; size += 10)
            {
                cacheKeys.Add($"orders_all_page_{i}_size_{size}");
            }
        }
        foreach (var key in cacheKeys)
        {
            _cache.Remove(key);
        }

        return NoContent();
    }

    /// <summary>
    /// Exclui (soft delete) um pedido pelo ID
    /// </summary>
    /// <param name="id">ID do pedido</param>
    /// <returns>Nenhum conteúdo se excluído, 404 se não encontrado</returns>
    [HttpDelete("id/{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteById(Guid id)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var deleted = await _repo.DeleteByIdAsync(id, userId);
        if (!deleted)
        {
            return NotFound();
        }

        // Limpar caches de paginação pois a lista mudou
        var cacheKeys = new List<string>();
        for (int i = 1; i <= 10; i++)
        {
            for (int size = 10; size <= 100; size += 10)
            {
                cacheKeys.Add($"orders_all_page_{i}_size_{size}");
            }
        }
        foreach (var key in cacheKeys)
        {
            _cache.Remove(key);
        }

        return NoContent();
    }
}
