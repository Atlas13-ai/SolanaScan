namespace SolanaLab.Tests
{
    /// <summary>
    /// Поддельный источник для тестов: отдаёт заранее заданные транзакции без сети и ключа.
    /// Подставить его можно только потому, что CTransferList работает через ITransactionSource.
    /// </summary>
    public class CFakeSource : ITransactionSource
    {
        private List<CTransaction> transactions;

        public int RequestCount { get; private set; }

        public CFakeSource(List<CTransaction> transactions)
        {
            this.transactions = transactions;
        }

        public string Name => "Fake";

        public string NormalizeAddress(string address) => address.Trim();

        public Task<List<CTransaction>> GetTransactions(string address, int limit)
        {
            RequestCount++;
            return Task.FromResult(transactions.Take(limit).ToList());
        }

        public Task<CTransaction?> GetTransactionDetail(string signature)
        {
            return Task.FromResult(transactions.FirstOrDefault(t => t.Signature == signature));
        }
    }
}
