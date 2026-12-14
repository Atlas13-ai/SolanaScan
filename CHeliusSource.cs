using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace SolanaLab
{
    /// <summary>
    /// Источник для сети Solana через сервис Helius.
    /// Helius отдаёт JSON сразу в форме CTransaction, поэтому разбор простой.
    /// </summary>
    public class CHeliusSource : ITransactionSource
    {
        private static readonly HttpClient client = new HttpClient();
        private const string ApiKey = "dd273644-6537-4395-9817-2b5814727e03";
        private const string BaseUrl = "https://mainnet.helius-rpc.com";

        public string Name => "Solana";

        // В Solana регистр букв в адресе важен, поэтому только убираем пробелы.
        public string NormalizeAddress(string address) => address.Trim();

        public async Task<List<CTransaction>> GetTransactions(string address, int limit)
        {
            string url = $"{BaseUrl}/v0/addresses/{Uri.EscapeDataString(address)}/transactions";
            string json = await client.GetStringAsync($"{url}?api-key={ApiKey}&limit={limit}");
            return ParseTransactions(json);
        }

        public async Task<CTransaction?> GetTransactionDetail(string signature)
        {
            var body = new { transactions = new[] { signature } };
            HttpResponseMessage response =
                await client.PostAsJsonAsync($"{BaseUrl}/v0/transactions?api-key={ApiKey}", body);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            List<CTransaction> transactions = ParseTransactions(json);
            return transactions.Count > 0 ? transactions[0] : null;
        }

        public static List<CTransaction> ParseTransactions(string json)
        {
            return JsonSerializer.Deserialize<List<CTransaction>>(json, JsonSerializerOptions.Web)
                   ?? new List<CTransaction>();
        }
    }
}
