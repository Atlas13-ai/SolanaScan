using System.Collections.Generic;
using System.Threading.Tasks;

namespace SolanaLab
{
    public class CTransferList
    {
        /// <summary>Сколько последних исходящих переводов показывать.</summary>
        public const int MaxTransfers = 3;

        private List<CTransfer> transfers = new List<CTransfer>();

        // Работаем через интерфейс — список не знает, из какой сети приходят данные.
        private ITransactionSource _source;

        /// <summary>Срабатывает после каждого отбора переводов.</summary>
        public event Action<List<CTransfer>>? OnTransfersLoaded;

        public CTransferList(ITransactionSource? source = null)
        {
            _source = source ?? new CHeliusSource();
        }

        public ITransactionSource Source
        {
            get { return _source; }
            set { if (value != null) _source = value; }
        }

        public async Task LoadAsync(string address, int limit)
        {
            // Каждая сеть сама знает, как правильно записывать адрес.
            address = _source.NormalizeAddress(address);
            List<CTransaction> transactions = await _source.GetTransactions(address, limit);
            Load(transactions, address);
        }

        public void LoadFromJson(string json, string address)
        {
            Load(CHeliusSource.ParseTransactions(json), address);
        }

        public void Load(List<CTransaction> transactions, string address)
        {
            transfers.Clear();
            foreach (CTransaction transaction in transactions)
            {
                if (transfers.Count >= MaxTransfers) break;
                if (transaction.TransactionError != null) continue;

                foreach (CTransfer transfer in transaction.GetAllTransfers())
                {
                    if (!transfer.IsOutgoing(address)) continue;

                    transfer.Signature = transaction.Signature;
                    transfers.Add(transfer);

                    if (transfers.Count >= MaxTransfers) break;
                }
            }

            OnTransfersLoaded?.Invoke(transfers);
        }

        public Task<CTransaction?> GetDetail(CTransfer transfer)
        {
            return _source.GetTransactionDetail(transfer.Signature);
        }

        public List<CTransfer> GetAll() => transfers;
    }
}
