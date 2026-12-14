using System.Collections.Generic;
using System.Text.Json;

namespace SolanaLab
{
    public class CTransferList
    {
        private List<CTransfer> transfers = new List<CTransfer>();

        public void LoadFromJson(string json, string address)
        {
            List<CTransaction> transactions =
                JsonSerializer.Deserialize<List<CTransaction>>(json, JsonSerializerOptions.Web)
                ?? new List<CTransaction>();

            transfers.Clear();
            foreach (CTransaction transaction in transactions)
            {
                if (transaction.TransactionError != null || transaction.NativeTransfers == null) continue;

                foreach (CSolTransfer transfer in transaction.NativeTransfers)
                {
                    if (transfer.IsOutgoing(address))
                        transfers.Add(transfer);
                }
            }
        }

        public List<CTransfer> GetAll() => transfers;
    }
}
