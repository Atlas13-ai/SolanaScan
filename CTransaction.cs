using System.Collections.Generic;

namespace SolanaLab
{
    public class CTransaction
    {
        public object? TransactionError { get; set; }
        public List<CSolTransfer>? NativeTransfers { get; set; }
    }
}
