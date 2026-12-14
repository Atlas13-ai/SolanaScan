using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace SolanaLab
{
    /// <summary>
    /// Источник для сети Ethereum через открытый сервис Blockscout (ключ не нужен).
    /// Blockscout отвечает в своём формате, поэтому источник сам переводит ответ
    /// в общие классы CTransaction и CTransfer. Окно об этом ничего не знает.
    /// </summary>
    public class CEthereumSource : ITransactionSource
    {
        private static readonly HttpClient client = new HttpClient();
        private const string BaseUrl = "https://eth.blockscout.com/api/v2";
        private const int EthDecimals = 18;

        private static readonly JsonSerializerOptions options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true
        };

        public string Name => "Ethereum";

        // В Ethereum адрес не зависит от регистра букв, поэтому приводим всё к нижнему.
        public string NormalizeAddress(string address) => address.Trim().ToLowerInvariant();

        public async Task<List<CTransaction>> GetTransactions(string address, int limit)
        {
            string escaped = Uri.EscapeDataString(address);
            string txJson = await client.GetStringAsync($"{BaseUrl}/addresses/{escaped}/transactions");
            string tokenJson = await client.GetStringAsync($"{BaseUrl}/addresses/{escaped}/token-transfers?type=ERC-20");
            return ParseTransactions(txJson, tokenJson, limit);
        }

        public async Task<CTransaction?> GetTransactionDetail(string signature)
        {
            string escaped = Uri.EscapeDataString(signature);
            string txJson = await client.GetStringAsync($"{BaseUrl}/transactions/{escaped}");
            string tokenJson = await client.GetStringAsync($"{BaseUrl}/transactions/{escaped}/token-transfers");

            CBlockscoutTx? tx = JsonSerializer.Deserialize<CBlockscoutTx>(txJson, options);
            if (tx == null) return null;

            CTransaction transaction = ConvertTransaction(tx);
            AttachTokens(new List<CTransaction> { transaction }, tokenJson);
            return transaction;
        }

        /// <summary>Разбирает список транзакций и прикрепляет к ним переводы токенов по хешу.</summary>
        public static List<CTransaction> ParseTransactions(string txJson, string tokenJson, int limit)
        {
            CBlockscoutPage<CBlockscoutTx>? page =
                JsonSerializer.Deserialize<CBlockscoutPage<CBlockscoutTx>>(txJson, options);

            List<CTransaction> transactions = new List<CTransaction>();
            if (page?.Items != null)
            {
                foreach (CBlockscoutTx tx in page.Items)
                {
                    if (transactions.Count >= limit) break;
                    transactions.Add(ConvertTransaction(tx));
                }
            }

            AttachTokens(transactions, tokenJson);
            return transactions;
        }

        private static CTransaction ConvertTransaction(CBlockscoutTx tx)
        {
            CTransaction transaction = new CTransaction
            {
                Signature = tx.Hash,
                Type = tx.Method ?? string.Join(", ", tx.TransactionTypes ?? new List<string>()),
                TransactionError = tx.Status == "error" ? (tx.Result ?? "error") : null,
                EthTransfers = new List<CEthTransfer>()
            };

            if (DateTimeOffset.TryParse(tx.Timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset time))
                transaction.Timestamp = time.ToUnixTimeSeconds();

            if (tx.Fee != null && TryParseUnits(tx.Fee.Value, EthDecimals, out decimal fee))
                transaction.FeeText = $"{fee} ETH";

            // Перевод ETH есть только если транзакция действительно несёт монеты.
            if (decimal.TryParse(tx.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal wei) && wei > 0)
            {
                transaction.EthTransfers.Add(new CEthTransfer
                {
                    FromUserAccount = Lower(tx.From?.Hash),
                    ToUserAccount = Lower(tx.To?.Hash),
                    Amount = wei
                });
            }

            return transaction;
        }

        private static void AttachTokens(List<CTransaction> transactions, string tokenJson)
        {
            CBlockscoutPage<CBlockscoutTokenTransfer>? page =
                JsonSerializer.Deserialize<CBlockscoutPage<CBlockscoutTokenTransfer>>(tokenJson, options);
            if (page?.Items == null) return;

            foreach (CBlockscoutTokenTransfer item in page.Items)
            {
                CTransaction? owner = transactions.Find(t => t.Signature == item.TransactionHash);
                if (owner == null || item.Total == null || item.Token == null) continue;

                int decimals = int.TryParse(item.Total.Decimals, out int d) ? d : 0;
                // Спам-токены бывают с суммами, которые не помещаются в decimal, — пропускаем их.
                if (!TryParseUnits(item.Total.Value, decimals, out decimal amount)) continue;

                owner.TokenTransfers ??= new List<CTokenTransfer>();
                owner.TokenTransfers.Add(new CTokenTransfer
                {
                    FromUserAccount = Lower(item.From?.Hash),
                    ToUserAccount = Lower(item.To?.Hash),
                    TokenAmount = amount,
                    Mint = Lower(item.Token.AddressHash),
                    Symbol = item.Token.Symbol ?? ""
                });
            }
        }

        /// <summary>Переводит целое число мелких единиц (wei и т.п.) в обычные, сдвигая запятую.</summary>
        public static bool TryParseUnits(string? value, int decimals, out decimal result)
        {
            result = 0;
            if (string.IsNullOrEmpty(value) || decimals < 0) return false;

            string digits = value.PadLeft(decimals + 1, '0');
            string text = decimals == 0
                ? digits
                : digits[..^decimals] + "." + digits[^decimals..];

            try
            {
                if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out result))
                    return false;

                // Убираем хвостовые нули: 12.500000 → 12.5
                result /= 1.000000000000000000000000000000000m;
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static string Lower(string? address) => (address ?? "").ToLowerInvariant();
    }

    // Классы ниже повторяют формат ответа Blockscout — только нужные поля.

    public class CBlockscoutPage<T>
    {
        public List<T>? Items { get; set; }
    }

    public class CBlockscoutAddress
    {
        public string? Hash { get; set; }
    }

    public class CBlockscoutFee
    {
        public string? Value { get; set; }
    }

    public class CBlockscoutTx
    {
        public string Hash { get; set; } = string.Empty;
        public string? Value { get; set; }
        public string? Status { get; set; }
        public string? Result { get; set; }
        public string? Method { get; set; }
        public string? Timestamp { get; set; }
        public List<string>? TransactionTypes { get; set; }
        public CBlockscoutAddress? From { get; set; }
        public CBlockscoutAddress? To { get; set; }
        public CBlockscoutFee? Fee { get; set; }
    }

    public class CBlockscoutTotal
    {
        public string? Value { get; set; }
        public string? Decimals { get; set; }
    }

    public class CBlockscoutToken
    {
        public string? Symbol { get; set; }
        public string? AddressHash { get; set; }
    }

    public class CBlockscoutTokenTransfer
    {
        public string TransactionHash { get; set; } = string.Empty;
        public CBlockscoutAddress? From { get; set; }
        public CBlockscoutAddress? To { get; set; }
        public CBlockscoutTotal? Total { get; set; }
        public CBlockscoutToken? Token { get; set; }
    }
}
