using System.Text.Json;
using System.Collections.Concurrent;

public class OrderRepository
{
    private readonly string _path = Path.Combine(Directory.GetCurrentDirectory(), "data", "orders.txt");
    private readonly SemaphoreSlim _readLock = new SemaphoreSlim(10, 10); // Permitir até 10 leituras simultâneas
    private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1); // Apenas 1 escrita por vez
    private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false // Otimização: JSON compacto
    };
    
    // Cache individual por ID para GetById O(1)
    private readonly ConcurrentDictionary<Guid, Order> _orderCache = new();
    private readonly SemaphoreSlim _cacheLock = new SemaphoreSlim(1, 1);

    public OrderRepository()
    {
        var dir = Path.GetDirectoryName(_path);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        if (!File.Exists(_path)) File.WriteAllText(_path, "[]");
        Console.WriteLine("Orders file path: " + _path);
        
        // Carregar cache inicial
        _ = Task.Run(async () => await LoadCacheAsync());
    }
    
    private async Task LoadCacheAsync()
    {
        await _cacheLock.WaitAsync();
        try
        {
            await _readLock.WaitAsync();
            try
            {
                var text = await File.ReadAllTextAsync(_path);
                var orders = JsonSerializer.Deserialize<List<Order>>(text, _jsonOptions) ?? new List<Order>();
                
                _orderCache.Clear();
                foreach (var order in orders)
                {
                    _orderCache.TryAdd(order.Id, order);
                }
            }
            finally
            {
                _readLock.Release();
            }
        }
        finally
        {
            _cacheLock.Release();
        }
    }

    public async Task<List<Order>> GetAllAsync()
    {
        await _readLock.WaitAsync();
        try
        {
            var text = await File.ReadAllTextAsync(_path);
            var list = JsonSerializer.Deserialize<List<Order>>(text, _jsonOptions) ?? new List<Order>();
            return list.Where(o => !o.IsDeleted).ToList();
        }
        finally
        {
            _readLock.Release();
        }
    }

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        // Tentar buscar no cache primeiro (O(1))
        if (_orderCache.TryGetValue(id, out var cachedOrder))
        {
            return cachedOrder.IsDeleted ? null : cachedOrder;
        }
        
        // Se não estiver no cache, recarregar e tentar novamente
        await LoadCacheAsync();
        _orderCache.TryGetValue(id, out cachedOrder);
        return cachedOrder == null || cachedOrder.IsDeleted ? null : cachedOrder;
    }

    public async Task CreateAsync(Order order)
    {
        await _writeLock.WaitAsync();
        try
        {
            // Ler diretamente do disco dentro da mesma região crítica
            var existingText = await File.ReadAllTextAsync(_path);
            var all = JsonSerializer.Deserialize<List<Order>>(existingText, _jsonOptions) ?? new List<Order>();

            // Gerar número do pedido automaticamente se não informado
            if (string.IsNullOrWhiteSpace(order.OrderNumber))
            {
                order.OrderNumber = GenerateNextOrderNumber(all);
            }

            all.Add(order);

            var text = JsonSerializer.Serialize(all, _jsonOptions);
            var tmp = _path + ".tmp";
            await File.WriteAllTextAsync(tmp, text);
            File.Move(tmp, _path, true);
            
            // Atualizar cache
            _orderCache.TryAdd(order.Id, order);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private static string GenerateNextOrderNumber(List<Order> all)
    {
        // Apenas inteiros sequenciais (ex.: 1, 2, 3 ...)
        long maxNumber = 0;
        foreach (var existing in all)
        {
            var num = existing.OrderNumber ?? string.Empty;
            if (long.TryParse(num, out var parsed) && parsed > maxNumber)
            {
                maxNumber = parsed;
            }
        }

        var next = maxNumber + 1;
        return next.ToString();
    }

    public async Task<bool> DeleteByOrderNumberAsync(string orderNumber, Guid deletedBy)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return false;

        await _writeLock.WaitAsync();
        try
        {
            var existingText = await File.ReadAllTextAsync(_path);
            var all = JsonSerializer.Deserialize<List<Order>>(existingText, _jsonOptions) ?? new List<Order>();

            var order = all.FirstOrDefault(o => !o.IsDeleted && string.Equals(o.OrderNumber, orderNumber, StringComparison.OrdinalIgnoreCase));
            if (order == null)
            {
                return false;
            }

            order.IsDeleted = true;
            order.DeletedAt = DateTime.UtcNow;
            order.DeletedBy = deletedBy;

            var text = JsonSerializer.Serialize(all, _jsonOptions);
            var tmp = _path + ".tmp";
            await File.WriteAllTextAsync(tmp, text);
            File.Move(tmp, _path, true);

            // Atualizar cache: remover o pedido deletado
            _orderCache.TryRemove(order.Id, out _);

            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid deletedBy)
    {
        await _writeLock.WaitAsync();
        try
        {
            var existingText = await File.ReadAllTextAsync(_path);
            var all = JsonSerializer.Deserialize<List<Order>>(existingText, _jsonOptions) ?? new List<Order>();

            var order = all.FirstOrDefault(o => !o.IsDeleted && o.Id == id);
            if (order == null)
            {
                return false;
            }

            order.IsDeleted = true;
            order.DeletedAt = DateTime.UtcNow;
            order.DeletedBy = deletedBy;

            var text = JsonSerializer.Serialize(all, _jsonOptions);
            var tmp = _path + ".tmp";
            await File.WriteAllTextAsync(tmp, text);
            File.Move(tmp, _path, true);

            _orderCache.TryRemove(order.Id, out _);
            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }
}
