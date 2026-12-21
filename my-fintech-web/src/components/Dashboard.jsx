import { useState, useEffect, useCallback } from 'react';
import { getBalance, getStatement, transfer, analyzePixRisk } from '../services/api';

// IDs correspondentes ao Seed gerado no Backend
const USERS = [
  { id: '11111111-1111-1111-1111-111111111111', name: 'Conta do Felipe (Principal)' },
  { id: '22222222-2222-2222-2222-222222222222', name: 'João (Destinatário)' }
];

const RISK_STYLES = {
  low: {
    box: 'border-emerald-500/40 bg-emerald-950/50 text-emerald-200',
    badge: 'bg-emerald-500/20 text-emerald-300',
    title: 'Risco baixo',
    subtitle: 'Transferência compatível com o histórico.'
  },
  medium: {
    box: 'border-amber-500/40 bg-amber-950/50 text-amber-200',
    badge: 'bg-amber-500/20 text-amber-300',
    title: 'Atenção',
    subtitle: 'Revise o destino e o valor antes de confirmar.'
  },
  high: {
    box: 'border-red-500/40 bg-red-950/50 text-red-200',
    badge: 'bg-red-500/20 text-red-300',
    title: 'Risco elevado detectado',
    subtitle: 'Recomendamos não prosseguir.'
  },
  unavailable: {
    box: 'border-slate-500/40 bg-slate-700/40 text-slate-200',
    badge: 'bg-slate-600/50 text-slate-300',
    title: 'Análise automática indisponível',
    subtitle: 'Você pode revisar manualmente e decidir.'
  }
};

export default function Dashboard() {
  const [currentUser, setCurrentUser] = useState(USERS[0]);
  const [balance, setBalance] = useState(0);
  const [statement, setStatement] = useState([]);

  // Form state
  const [destAccountId, setDestAccountId] = useState(USERS[1].id);
  const [amount, setAmount] = useState('');
  const [loading, setLoading] = useState(false);
  const [analyzingRisk, setAnalyzingRisk] = useState(false);
  const [riskResult, setRiskResult] = useState(null);
  const [message, setMessage] = useState({ text: '', type: '' });

  const loadData = useCallback(async (userId) => {
    try {
      const balData = await getBalance(userId);
      setBalance(balData.balance);
      const stmtData = await getStatement(userId);
      setStatement(stmtData);
    } catch (err) {
      console.error(err);
      setMessage({ text: 'Não foi possível carregar os dados da conta. Verifique se a API está rodando.', type: 'error' });
    }
  }, []);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const balData = await getBalance(currentUser.id);
        const stmtData = await getStatement(currentUser.id);
        if (!cancelled) {
          setBalance(balData.balance);
          setStatement(stmtData);
        }
      } catch (err) {
        console.error(err);
        if (!cancelled) {
          setMessage({ text: 'Não foi possível carregar os dados da conta. Verifique se a API está rodando.', type: 'error' });
        }
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [currentUser.id]);

  const handleUserChange = (e) => {
    const selectedUser = USERS.find(u => u.id === e.target.value);
    if (!selectedUser) return;
    setCurrentUser(selectedUser);
    const nextDest = USERS.find(u => u.id !== selectedUser.id);
    if (nextDest) {
      setDestAccountId(nextDest.id);
    }
    setRiskResult(null);
    setMessage({ text: '', type: '' });
  };

  const handleAnalyzeRisk = async () => {
    if (!destAccountId || !amount || Number(amount) <= 0) {
      setMessage({ text: 'Informe um destino e um valor maior que zero para analisar o risco.', type: 'error' });
      return;
    }

    setAnalyzingRisk(true);
    setRiskResult(null);
    setMessage({ text: '', type: '' });

    try {
      const result = await analyzePixRisk({
        sourceAccountId: currentUser.id,
        destinationAccountId: destAccountId,
        amount
      });
      setRiskResult(result);
    } catch (err) {
      setMessage({ text: err.message, type: 'error' });
    } finally {
      setAnalyzingRisk(false);
    }
  };

  const handleTransfer = async (e) => {
    e.preventDefault();
    setLoading(true);
    setMessage({ text: '', type: '' });

    try {
      await transfer(currentUser.id, destAccountId, amount);
      setMessage({ text: 'Transferência Pix realizada com sucesso!', type: 'success' });
      setAmount('');
      setRiskResult(null);
      loadData(currentUser.id); // refresh data
    } catch (err) {
      setMessage({ text: err.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  const riskStyle = riskResult ? (RISK_STYLES[riskResult.riskLevel] || RISK_STYLES.medium) : null;

  return (
    <div className="min-h-screen bg-slate-900 text-slate-100 font-sans p-4 md:p-8">
      <div className="max-w-5xl mx-auto space-y-8">

        {/* Header / User Selector */}
        <header className="flex flex-col md:flex-row justify-between items-center bg-slate-800/50 backdrop-blur-md border border-slate-700 p-6 rounded-2xl shadow-xl">
          <div>
            <h1 className="text-3xl font-extrabold bg-gradient-to-r from-emerald-400 to-cyan-400 bg-clip-text text-transparent">MyFintech</h1>
            <p className="text-slate-400 mt-1">Investimentos e pagamentos com Pix</p>
          </div>
          <div className="mt-4 md:mt-0 flex items-center space-x-4">
            <span className="text-sm font-medium text-slate-400">Atuando como:</span>
            <select
              className="bg-slate-700 border border-slate-600 text-white text-sm rounded-lg focus:ring-emerald-500 focus:border-emerald-500 block p-2.5 outline-none transition-all"
              value={currentUser.id}
              onChange={handleUserChange}
            >
              {USERS.map(u => (
                <option key={u.id} value={u.id}>{u.name}</option>
              ))}
            </select>
          </div>
        </header>

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">

          {/* Left Column: Balance & Transfer */}
          <div className="lg:col-span-1 space-y-8">

            {/* Balance Card */}
            <div className="bg-gradient-to-br from-emerald-500 to-emerald-700 p-6 rounded-2xl shadow-lg relative overflow-hidden group">
              <div className="absolute top-0 right-0 -mr-8 -mt-8 w-32 h-32 rounded-full bg-white opacity-10 transition-transform group-hover:scale-150 duration-500"></div>
              <h2 className="text-emerald-100 text-sm font-medium uppercase tracking-wider mb-2">Saldo Atual</h2>
              <p className="text-4xl font-bold text-white tracking-tight">
                {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(balance)}
              </p>
            </div>

            {/* Transfer Card */}
            <div className="bg-slate-800/80 backdrop-blur-md border border-slate-700 p-6 rounded-2xl shadow-xl">
              <h3 className="text-xl font-bold text-white mb-6 flex items-center">
                <svg className="w-5 h-5 mr-2 text-emerald-400" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M13 10V3L4 14h7v7l9-11h-7z"></path></svg>
                Fazer um Pix
              </h3>

              <form onSubmit={handleTransfer} className="space-y-4">
                <div>
                  <label className="block text-sm font-medium text-slate-300 mb-1">Conta Destino</label>
                  <select
                    required
                    className="w-full bg-slate-700 border border-slate-600 text-white rounded-lg focus:ring-emerald-500 focus:border-emerald-500 p-2.5 outline-none transition-all"
                    value={destAccountId}
                    onChange={(e) => {
                      setDestAccountId(e.target.value);
                      setRiskResult(null);
                    }}
                  >
                    <option value="" disabled>Selecione um destino...</option>
                    {USERS.filter(u => u.id !== currentUser.id).map(u => (
                      <option key={u.id} value={u.id}>{u.name}</option>
                    ))}
                    <option value="invalid-guid-0000">Conta Inexistente (Teste Erro)</option>
                  </select>
                </div>

                <div>
                  <label className="block text-sm font-medium text-slate-300 mb-1">Valor (R$)</label>
                  <div className="relative">
                    <div className="absolute inset-y-0 left-0 flex items-center pl-3 pointer-events-none">
                      <span className="text-slate-400 sm:text-sm">R$</span>
                    </div>
                    <input
                      type="number"
                      step="0.01"
                      min="0.01"
                      required
                      placeholder="0,00"
                      className="w-full bg-slate-700 border border-slate-600 text-white rounded-lg focus:ring-emerald-500 focus:border-emerald-500 block p-2.5 pl-10 outline-none transition-all"
                      value={amount}
                      onChange={(e) => {
                        setAmount(e.target.value);
                        setRiskResult(null);
                      }}
                    />
                  </div>
                </div>

                {riskResult && riskStyle && (
                  <div className={`p-3 rounded-lg border text-sm space-y-1 ${riskStyle.box}`}>
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-semibold">{riskStyle.title}</span>
                      {!riskResult.usedFallback && (
                        <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${riskStyle.badge}`}>
                          Score {riskResult.riskScore}/100
                        </span>
                      )}
                    </div>
                    <p className="text-xs opacity-90">{riskResult.reason}</p>
                    <p className="text-xs opacity-75">{riskStyle.subtitle}</p>
                  </div>
                )}

                {message.text && (
                  <div className={`p-3 rounded-lg text-sm ${message.type === 'error' ? 'bg-red-900/50 text-red-200 border border-red-800' : 'bg-emerald-900/50 text-emerald-200 border border-emerald-800'}`}>
                    {message.text}
                  </div>
                )}

                <button
                  type="button"
                  onClick={handleAnalyzeRisk}
                  disabled={analyzingRisk || loading}
                  className="w-full text-cyan-200 bg-slate-700 hover:bg-slate-600 border border-cyan-500/40 focus:ring-4 focus:ring-cyan-900 font-medium rounded-lg text-sm px-5 py-2.5 text-center transition-all disabled:opacity-50 flex justify-center items-center cursor-pointer"
                >
                  {analyzingRisk ? 'Analisando risco...' : 'Analisar risco com IA'}
                </button>

                <button
                  type="submit"
                  disabled={loading}
                  className="w-full text-white bg-gradient-to-r from-emerald-500 to-teal-600 hover:from-emerald-400 hover:to-teal-500 focus:ring-4 focus:ring-emerald-900 font-medium rounded-lg text-sm px-5 py-3 text-center transition-all disabled:opacity-50 flex justify-center items-center cursor-pointer"
                >
                  {loading ? (
                    <svg className="animate-spin -ml-1 mr-3 h-5 w-5 text-white" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                      <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
                      <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                    </svg>
                  ) : 'Transferir Dinheiro'}
                </button>
              </form>
            </div>
          </div>

          {/* Right Column: Extract */}
          <div className="lg:col-span-2">
            <div className="bg-slate-800/80 backdrop-blur-md border border-slate-700 p-6 rounded-2xl shadow-xl h-full">
              <h3 className="text-xl font-bold text-white mb-6 flex items-center">
                <svg className="w-5 h-5 mr-2 text-cyan-400" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"></path></svg>
                Extrato Recente
              </h3>

              <div className="overflow-x-auto">
                {statement.length === 0 ? (
                  <div className="text-center py-10 text-slate-400">
                    Nenhuma transação encontrada.
                  </div>
                ) : (
                  <table className="w-full text-sm text-left text-slate-300">
                    <thead className="text-xs text-slate-400 uppercase bg-slate-700/50 rounded-lg">
                      <tr>
                        <th className="px-4 py-3 rounded-l-lg">Data</th>
                        <th className="px-4 py-3">Tipo</th>
                        <th className="px-4 py-3">Detalhes</th>
                        <th className="px-4 py-3 text-right rounded-r-lg">Valor</th>
                      </tr>
                    </thead>
                    <tbody>
                      {statement.map((tx) => {
                        const isCredit = tx.type === 'Credit';
                        const otherParty = isCredit
                          ? USERS.find(u => u.id === tx.sourceAccountId)?.name || tx.sourceAccountId
                          : USERS.find(u => u.id === tx.destinationAccountId)?.name || tx.destinationAccountId;

                        return (
                          <tr key={tx.id} className="border-b border-slate-700/50 hover:bg-slate-700/30 transition-colors">
                            <td className="px-4 py-4 whitespace-nowrap">
                              {new Date(tx.transactionDate).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' })}
                            </td>
                            <td className="px-4 py-4">
                              <span className={`px-2.5 py-1 rounded-full text-xs font-medium ${isCredit ? 'bg-emerald-900/50 text-emerald-400' : 'bg-red-900/50 text-red-400'}`}>
                                {isCredit ? 'Recebido' : 'Enviado'}
                              </span>
                            </td>
                            <td className="px-4 py-4 truncate max-w-[150px]" title={otherParty}>
                              {isCredit ? `De: ${otherParty}` : `Para: ${otherParty}`}
                            </td>
                            <td className={`px-4 py-4 text-right font-bold ${isCredit ? 'text-emerald-400' : 'text-slate-300'}`}>
                              {isCredit ? '+' : '-'} {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(tx.amount)}
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                )}
              </div>
            </div>
          </div>

        </div>
      </div>
    </div>
  );
}
