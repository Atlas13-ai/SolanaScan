namespace SolanaLab
{
    public abstract class CTransfer
    {
        public string FromUserAccount { get; set; } = string.Empty;
        public string ToUserAccount { get; set; } = string.Empty;

        public abstract string Description { get; }

        public bool IsOutgoing(string address)
        {
            if (string.IsNullOrEmpty(ToUserAccount)) return false;
            return FromUserAccount == address && ToUserAccount != address;
        }

        public override string ToString()
        {
            return $"{FromUserAccount} → {ToUserAccount}  {Description}";
        }
    }

    public class CSolTransfer : CTransfer
    {
        public decimal Amount { get; set; }

        public override string Description => $"{Amount / 1_000_000_000m} SOL";
    }
}
