const API_BASE = '/api/orders';
const AUTH_API = '/api/auth';

// Gerenciamento de autenticação
class AuthManager {
    constructor() {
        this.token = localStorage.getItem('jwt_token');
        this.user = JSON.parse(localStorage.getItem('user_info') || 'null');
    }

    isAuthenticated() {
        if (!this.token) return false;
        
        try {
            // Verificar se o token não expirou
            const payload = JSON.parse(atob(this.token.split('.')[1]));
            const now = Math.floor(Date.now() / 1000);
            return payload.exp > now;
        } catch {
            return false;
        }
    }

    setAuth(token, user) {
        this.token = token;
        this.user = user;
        localStorage.setItem('jwt_token', token);
        localStorage.setItem('user_info', JSON.stringify(user));
    }

    clearAuth() {
        this.token = null;
        this.user = null;
        localStorage.removeItem('jwt_token');
        localStorage.removeItem('user_info');
    }

    getAuthHeaders() {
        return {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${this.token}`
        };
    }
}

const authManager = new AuthManager();

function rowForItem(item = {}) {
	return `
	<tr>
		<td><input class="form-control productCode" value="${item.productCode || ''}"/></td>
		<td><input type="number" step="1" min="1" class="form-control quantity" value="${item.quantity || 1}"/></td>
		<td><input class="form-control description" value="${item.description || ''}"/></td>
		<td><input type="number" step="0.01" class="form-control unitPrice" value="${item.unitPrice || 0}"/></td>
		<td><button type="button" class="btn btn-sm btn-danger remove">X</button></td>
	</tr>
	`;
}

function showLogin() {
    $('#loginSection').show();
    $('#mainSection').hide();
}

function showMain() {
    $('#loginSection').hide();
    $('#mainSection').show();
    $('#userInfo').text(`Olá, ${authManager.user?.username || 'Usuário'}!`);
}

$(function () {
    // Verificar autenticação ao carregar a página
    if (authManager.isAuthenticated()) {
        showMain();
    } else {
        showLogin();
    }

    // Login
    $('#loginForm').on('submit', async function (e) {
        e.preventDefault();
        
        const username = $('#username').val();
        const password = $('#password').val();
        
        try {
            const resp = await fetch(`${AUTH_API}/login`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ username, password })
            });
            
            const data = await resp.json();
            
            if (!resp.ok) {
                throw new Error(data.message || 'Erro no login');
            }
            
            // Salvar token e informações do usuário
            authManager.setAuth(data.token, { username: data.username });
            showMain();
            
        } catch (err) {
            $('#resultArea').html(`<div class="alert alert-danger">${err.message}</div>`);
        }
    });

    // Logout
    $('#logoutBtn').on('click', function () {
        authManager.clearAuth();
        showLogin();
        $('#resultArea').empty();
    });

	// Adicionar nova linha de item
	$('#addItemBtn').click(() => $('#itemsTable tbody').append(rowForItem()));

	// Remover linha de item
	$('#itemsTable').on('click', '.remove', function () {
		$(this).closest('tr').remove();
	});

	// Envio do formulário
	$('#orderForm').on('submit', async function (e) {
		e.preventDefault();

		const submitBtn = $(this).find('button[type="submit"]');
		submitBtn.prop('disabled', true);

		const items = [];
		$('#itemsTable tbody tr').each(function () {
			const row = $(this);
			const productCode = row.find('input.productCode').val()?.trim() || '';
			const quantity = parseInt(row.find('input.quantity').val() || '0', 10);
			const description = row.find('input.description').val()?.trim() || '';
			const unitPrice = parseFloat(row.find('input.unitPrice').val() || '0');
			
			// Validar item completo
			if (productCode && description && Number.isInteger(quantity) && quantity > 0 && unitPrice > 0) {
				items.push({ 
					productCode, 
					quantity: Math.max(1, quantity), // Garantir mínimo inteiro
					description, 
					unitPrice: Math.max(0.01, unitPrice) // Garantir mínimo
				});
			}
		});

		// Validar dados obrigatórios
		const orderNumber = $('#orderNumber').val()?.toString().trim();
		const requestDate = $('#requestDate').val();
		// Número do pedido é gerado no servidor
		
		if (!requestDate) {
			$('#resultArea').html('<div class="alert alert-danger">Data da solicitação é obrigatória</div>');
			return;
		}

		// Validar se há pelo menos um item
		if (items.length === 0) {
			$('#resultArea').html('<div class="alert alert-danger">Adicione pelo menos um item ao pedido</div>');
			return;
		}

		const order = {
			orderNumber: orderNumber,
			requestDate: new Date(requestDate).toISOString(),
			expectedDeliveryDate: $('#expectedDate').val() ? new Date($('#expectedDate').val()).toISOString() : null,
			notes: $('#notes').val()?.toString() || null,
			items: items
		};

		try {
			const resp = await fetch(API_BASE, {
				method: 'POST',
				headers: authManager.getAuthHeaders(),
				body: JSON.stringify(order)
			});
			const data = await resp.json().catch(() => ({}));
			if (!resp.ok) {
				if (resp.status === 401) {
					authManager.clearAuth();
					showLogin();
					throw new Error('Sessão expirada. Faça login novamente.');
				}
				
				// Tratar erros de validação 400
				if (resp.status === 400) {
					let errorMessage = 'Dados inválidos:';
					if (data.errors) {
						// Erros de validação do ModelState
						Object.keys(data.errors).forEach(key => {
							errorMessage += `\n• ${key}: ${data.errors[key].join(', ')}`;
						});
					} else if (data.message) {
						errorMessage = data.message;
					}
					throw new Error(errorMessage);
				}
				
				throw new Error(data?.title || data?.message || 'Erro ao salvar');
			}

			$('#resultArea').html(renderOrderCard(data));
		} catch (err) {
			$('#resultArea').html(`<div class="alert alert-danger">${err.message}</div>`);
		} finally {
			submitBtn.prop('disabled', false);
		}
	});

	// Carregar todos os pedidos com paginação
	$('#loadAllBtn').on('click', async function () {
		const btn = $(this);
		btn.prop('disabled', true);
		try {
			// Parâmetros de paginação
			const page = 1;
			const pageSize = 50;
			
			const resp = await fetch(`${API_BASE}?page=${page}&pageSize=${pageSize}`, {
				headers: authManager.getAuthHeaders()
			});

    // UI de exclusão
    $('#toggleDeletePanel').on('click', function(){
        const panel = $('#deletePanel');
        panel.toggle();
        if (panel.is(':visible')) {
            $('#deleteOrderNumber').focus();
        }
    });

    $('#confirmDeleteBtn').on('click', async function(){
        const input = $('#deleteOrderNumber').val()?.toString().trim();
        if (!input) {
            $('#resultArea').html('<div class="alert alert-warning">Informe o número do pedido para excluir.</div>');
            return;
        }
        const btn = $(this);
        btn.prop('disabled', true);
        try {
            const isGuid = /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[1-5][0-9a-fA-F]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$/.test(input);
            const url = isGuid ? `${API_BASE}/id/${encodeURIComponent(input)}` : `${API_BASE}/${encodeURIComponent(input)}`;
            const resp = await fetch(url, { method: 'DELETE', headers: authManager.getAuthHeaders() });
            if (resp.status === 204) {
                $('#resultArea').html('<div class="alert alert-success">Pedido excluído com sucesso.</div>');
                $('#deleteOrderNumber').val('');
                $('#deletePanel').hide();
            } else if (resp.status === 404) {
                $('#resultArea').html('<div class="alert alert-warning">Pedido não encontrado.</div>');
            } else if (resp.status === 401) {
                authManager.clearAuth();
                showLogin();
                $('#resultArea').html('<div class="alert alert-danger">Sessão expirada. Faça login novamente.</div>');
            } else {
                const data = await resp.json().catch(() => ({}));
                throw new Error(data?.title || data?.message || 'Falha ao excluir pedido');
            }
        } catch (err) {
            $('#resultArea').html(`<div class="alert alert-danger">${err.message}</div>`);
        } finally {
            btn.prop('disabled', false);
        }
    });
			const data = await resp.json().catch(() => ({}));
			if (!resp.ok) {
				if (resp.status === 401) {
					authManager.clearAuth();
					showLogin();
					throw new Error('Sessão expirada. Faça login novamente.');
				}
				throw new Error('Falha ao carregar pedidos');
			}
			
			// Verificar se é resultado paginado
			if (data.data && Array.isArray(data.data)) {
				$('#resultArea').html(renderOrdersList(data));
			} else {
				// Fallback para formato antigo
				$('#resultArea').html(renderOrdersList({ data: Array.isArray(data) ? data : [] , totalCount: (data.length || 0), page: 1, totalPages: 1 }));
			}
		} catch (err) {
			$('#resultArea').html(`<div class="alert alert-danger">${err.message}</div>`);
		} finally {
			btn.prop('disabled', false);
		}
	});
});

// Renderizadores
function renderOrderCard(order) {
    const itemsRows = (order.items || []).map(i => `
        <tr>
            <td>${escapeHtml(i.productCode)}</td>
            <td class="text-end">${i.quantity}</td>
            <td>${escapeHtml(i.description)}</td>
            <td class="text-end">${formatMoney(i.unitPrice)}</td>
        </tr>
    `).join('');

    return `
        <div class="card shadow-sm">
            <div class="card-header d-flex justify-content-between align-items-center">
                <div>
                    <strong>Pedido #${escapeHtml(order.orderNumber || '')}</strong>
                    <span class="ms-2 text-muted">${formatDate(order.requestDate)}</span>
                </div>
                <span class="badge bg-secondary">${escapeHtml(order.status || 'Pending')}</span>
            </div>
            <div class="card-body">
                ${order.notes ? `<p class="mb-3">${escapeHtml(order.notes)}</p>` : ''}
                <div class="table-responsive">
                    <table class="table table-sm align-middle">
                        <thead>
                            <tr>
                                <th>Código</th>
                                <th class="text-end">Qtd</th>
                                <th>Descrição</th>
                                <th class="text-end">Unitário</th>
                            </tr>
                        </thead>
                        <tbody>${itemsRows}</tbody>
                    </table>
                </div>
                <div class="d-flex justify-content-end gap-3">
                    <div><strong>Itens:</strong> ${order.totalItems ?? (order.items?.reduce((a,b)=>a+(b.quantity||0),0) || 0)}</div>
                    <div><strong>Total:</strong> ${formatMoney(order.totalAmount ?? sumTotal(order.items))}</div>
                </div>
            </div>
        </div>`;
}

function renderOrdersList(paged) {
    const cards = (paged.data || []).map(o => `<div class="mb-3">${renderOrderCard(o)}</div>`).join('');
    return `
        <div class="d-flex justify-content-between align-items-center mb-2">
            <div class="alert alert-info flex-grow-1 mb-0">
                Total de pedidos: ${paged.totalCount || 0} | Página ${paged.page || 1} de ${paged.totalPages || 1}
            </div>
        </div>
        ${cards || '<div class="text-muted">Nenhum pedido encontrado.</div>'}
    `;
}

// Utilitários
function formatMoney(value) {
    const num = Number(value || 0);
    return num.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}

function formatDate(iso) {
    if (!iso) return '';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '';
    return d.toLocaleDateString('pt-BR');
}

function sumTotal(items) {
    return (items || []).reduce((acc, i) => acc + (Number(i.unitPrice || 0) * Number(i.quantity || 0)), 0);
}

function escapeHtml(str) {
    return String(str || '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;')
        .replaceAll("'", '&#39;');
}
