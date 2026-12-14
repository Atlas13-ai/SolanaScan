using System.Text.Json.Serialization;

namespace SolanaLab
{
    /// <summary>
    /// Абстрактный перевод: общие для всех видов данные — отправитель и получатель.
    /// Создать его напрямую нельзя — только через наследников.
    /// </summary>
    public abstract class CTransfer
    {
        public string FromUserAccount { get; set; } = string.Empty;
        public string ToUserAccount { get; set; } = string.Empty;

        /// <summary>Подпись транзакции, в которой находится перевод. Заполняется при отборе.</summary>
        [JsonIgnore]
        public string Signature { get; set; } = string.Empty;

        /// <summary>Сумма с обозначением валюты.</summary>
        [JsonIgnore]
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

    /// <summary>Перевод SOL — сумма приходит в лампортах.</summary>
    public class CSolTransfer : CTransfer
    {
        public const decimal LamportsPerSol = 1_000_000_000m;

        public decimal Amount { get; set; }

        [JsonIgnore]
        public decimal Sol => Amount / LamportsPerSol;

        [JsonIgnore]
        public override string Description => $"{Sol} SOL";
    }

    /// <summary>Перевод ETH — сумма приходит в wei, в одном ETH их 10^18.</summary>
    public class CEthTransfer : CTransfer
    {
        public const decimal WeiPerEth = 1_000_000_000_000_000_000m;

        public decimal Amount { get; set; }

        [JsonIgnore]
        public decimal Eth => Amount / WeiPerEth;

        [JsonIgnore]
        public override string Description => $"{Eth} ETH";
    }

    /// <summary>Перевод токена (например, USDC) — сумма уже в целых единицах токена.</summary>
    public class CTokenTransfer : CTransfer
    {
        public decimal TokenAmount { get; set; }

        string mint = string.Empty;
        /// <summary>Адрес токена в сети.</summary>
        public string Mint
        {
            get { return mint; }
            set { mint = value ?? string.Empty; }
        }

        string symbol = string.Empty;
        /// <summary>
        /// Короткое имя токена. Если сеть сама прислала имя (Ethereum), берём его,
        /// иначе известные адреса подписываются, остальные сокращаются.
        /// </summary>
        [JsonIgnore]
        public string Symbol
        {
            set { symbol = value?.Trim() ?? string.Empty; }
            get
            {
                if (symbol != "") return symbol;
                if (mint == "EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v") return "USDC";
                if (mint == "Es9vMFrzaCERmJfrF4H2FYD4KCoNkY11McCe8BenwNYB") return "USDT";
                if (mint == "So11111111111111111111111111111111111111112") return "wSOL";
                if (mint.Length <= 8) return mint;
                return $"{mint[..4]}…{mint[^4..]}";
            }
        }

        [JsonIgnore]
        public override string Description => $"{TokenAmount} {Symbol}";
    }
}
