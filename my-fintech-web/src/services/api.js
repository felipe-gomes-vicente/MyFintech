export const API_URL = import.meta.env.VITE_API_URL;

export async function getBalance(accountId) {
    const response = await fetch(`${API_URL}/Accounts/${accountId}/balance`);
    if (!response.ok) throw new Error('Falha ao buscar saldo');
    return response.json();
}

export async function getStatement(accountId) {
    const response = await fetch(`${API_URL}/Accounts/${accountId}/statement`);
    if (!response.ok) throw new Error('Falha ao buscar extrato');
    return response.json();
}

export async function transfer(sourceId, destinationId, amount) {
    const response = await fetch(`${API_URL}/Transactions/transfer`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            sourceAccountId: sourceId,
            destinationAccountId: destinationId,
            amount: parseFloat(amount)
        })
    });

    const text = await response.text();
    let data;
    try {
        data = text ? JSON.parse(text) : {};
    } catch {
        data = {};
    }

    if (!response.ok) {
        throw new Error(data.error || data.title || 'Erro na transferência');
    }
    return data;
}

export async function analyzePixRisk({ sourceAccountId, destinationAccountId, amount }) {
    const response = await fetch(`${API_URL}/ai/analyze-pix`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            sourceAccountId,
            destinationAccountId,
            amount: Number(amount)
        })
    });

    const text = await response.text();
    let data;
    try {
        data = text ? JSON.parse(text) : {};
    } catch {
        data = {};
    }

    if (!response.ok) {
        throw new Error(data.error || data.title || 'Erro ao analisar risco do Pix.');
    }
    return data;
}
