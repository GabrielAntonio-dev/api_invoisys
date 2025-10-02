## Mini Projeto API

API em .NET 8 para gerenciamento de pedidos com autenticação JWT, cache, paginação e frontend simples em Bootstrap.

### Sumário
- Requisitos e execução
- Autenticação
- Funcionalidades principais
- Endpoints
- Frontend (wwwroot)
- Regras e validações de dados
- Segurança e observabilidade

### Requisitos e execução
- .NET SDK 8.0+

Como executar:
1. Restaurar e buildar
   - `dotnet build`
2. Rodar a API
   - `dotnet run`
3. Acessar o frontend
   - `http://localhost:64010`
4. Swagger
   - `http://localhost:64010/swagger`

### Autenticação
- JWT Bearer
- Login com usuários de teste embutidos:
  - admin / admin123
  - user / user123
- Após login, o token é usado no header `Authorization: Bearer {token}`.

### Funcionalidades principais
- CRUD parcial de pedidos (Create, Read com paginação, Get by Id)
- Exclusão lógica (soft delete) por Número do Pedido ou por ID
- Paginação com cache em memória (IMemoryCache)
- Geração automática do Número do Pedido (inteiro sequencial)
- Validações de modelo (DataAnnotations)
- Frontend estático em `wwwroot` com fluxo de login, cadastro e listagem
- Compressão (Gzip/Brotli), CORS, Rate Limiting e Health Checks
- Tratamento global de erros com ProblemDetails

### Endpoints
Base: `/api`

Autenticação
- `POST /api/auth/login` → retorna `{ token, expiresAt, username }`
- `GET /api/auth/validate` (autenticado) → valida token e retorna claims
- `GET /api/auth/test-users` → usuários de teste

Pedidos (autenticado)
- `GET /api/orders?page=1&pageSize=50` → lista paginada (`PagedResult<Order>`) com cache
- `GET /api/orders/{id}` → pedido por ID (GUID)
- `POST /api/orders` → cria pedido
  - Número do pedido é gerado automaticamente se não for enviado
  - O usuário autenticado é atribuído em `UserId`
- `DELETE /api/orders/{orderNumber}` → soft delete por número do pedido
- `DELETE /api/orders/id/{id}` → soft delete por ID (GUID)

Health
- `GET /health` → health check básico

Arquivos estáticos
- `GET /` → carrega `index.html`

### Frontend (wwwroot)
Arquivos: `index.html`, `style.css`, `script.js`.

Fluxos:
- Login: salva token em `localStorage` e mostra a área principal.
- Criar pedido: formulário com itens; ao salvar, exibe cartão do pedido criado.
- Listar pedidos: renderiza cartões com cabeçalho, tabela de itens, total de itens e valor total.
- Excluir pedido: botão “Excluir Pedido” abre campo; digite Número do Pedido (ou ID GUID) e confirme.

Detalhes de UI:
- `Número do Pedido` no formulário é desabilitado (mostra “Gerado automaticamente”).
- Quantidade dos itens é inteiro (mínimo 1).
- Valores monetários formatados em BRL.

### Regras e validações de dados
Modelos principais: `Models.cs`

Order
- `OrderNumber`: apenas dígitos (`^[0-9]+$`), até 50 caracteres.
- `RequestDate`: obrigatório.
- `ExpectedDeliveryDate`: deve ser posterior a `RequestDate` e no máximo +1 ano (validação customizada `OrderValidator`).
- `Items`: lista de `OrderItem`.
- `TotalAmount` e `TotalItems`: calculados.
- Soft delete: `IsDeleted`, `DeletedAt`, `DeletedBy`.

OrderItem
- `ProductCode`: obrigatório, até 20 chars.
- `Quantity`: inteiro ≥ 1.
- `Description`: obrigatório, até 200 chars.
- `UnitPrice`: decimal ≥ 0.01.

Geração de número do pedido
- Gera inteiro sequencial com base no maior número existente persistido.

### Segurança e observabilidade
- JWT Bearer configurado com validação de emissor, audiência e assinatura.
- CORS habilitado (política padrão permissiva; ajuste em produção).
- Rate Limiting global (100 req/min por IP).
- Response compression (Gzip/Brotli) e cache de estáticos (1h).
- ProblemDetails em `UseExceptionHandler` para respostas de erro consistentes (4xx/5xx).
- Swagger habilitado somente em Development.

### Estrutura do armazenamento
- Pedidos são persistidos em arquivo `data/orders.txt` (JSON).
- Escritas são atômicas via arquivo temporário e `File.Move`.
- Concorrência: `SemaphoreSlim` com 1 escrita de cada vez e até 10 leituras simultâneas.
- Cache em memória por ID para acelerar `GetById` e cache de listagem no controller.

