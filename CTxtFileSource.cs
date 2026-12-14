using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace SolanaLab
{
    /// <summary>
    /// Источник из текстового файла: работает без сети и ключа.
    /// Формат строки: валюта;отправитель;получатель;сумма (SOL — в лампортах).
    /// Не наследуется от CHeliusSource — у него нет ничего общего с HTTP, общий только контракт.
    /// </summary>
    public class CTxtFileSource : ITransactionSource
    {
        private const string UsdtMint = "Es9vMFrzaCERmJfrF4H2FYD4KCoNkY11McCe8BenwNYB";

        private readonly string path;

        public CTxtFileSource(string path)
        {
            this.path = path;
        }

        public string Name => $"Файл {Path.GetFileName(path)}";

        public string NormalizeAddress(string address) => address.Trim();

        // Файл небольшой, поэтому limit не применяется — показываем все строки.
        public Task<List<CTransaction>> GetTransactions(string address, int limit)
        {
            return Task.FromResult(ReadFile());
        }

        public Task<CTransaction?> GetTransactionDetail(string signature)
        {
            foreach (CTransaction transaction in ReadFile())
            {
                if (transaction.Signature == signature)
                    return Task.FromResult<CTransaction?>(transaction);
            }
            return Task.FromResult<CTransaction?>(null);
        }

        private List<CTransaction> ReadFile()
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Файл с переводами не найден.", path);

            return ParseLines(File.ReadAllLines(path));
        }

        /// <summary>Каждая непустая строка файла превращается в отдельную транзакцию.</summary>
        public static List<CTransaction> ParseLines(string[] lines)
        {
            List<CTransaction> transactions = new List<CTransaction>();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line == "") continue;

                string[] parts = line.Split(';');
                if (parts.Length != 4 ||
                    !decimal.TryParse(parts[3], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                {
                    throw new FormatException($"Строка {i + 1}: ожидается «валюта;отправитель;получатель;сумма».");
                }

                CTransaction transaction = new CTransaction
                {
                    Signature = $"txt-{i + 1}",
                    Type = "TRANSFER"
                };

                switch (parts[0].ToUpperInvariant())
                {
                    case "SOL":
                        transaction.NativeTransfers = new List<CSolTransfer>
                        {
                            new CSolTransfer { FromUserAccount = parts[1], ToUserAccount = parts[2], Amount = amount }
                        };
                        break;
                    case "USDT":
                        transaction.TokenTransfers = new List<CTokenTransfer>
                        {
                            new CTokenTransfer { FromUserAccount = parts[1], ToUserAccount = parts[2], TokenAmount = amount, Mint = UsdtMint }
                        };
                        break;
                    default:
                        throw new FormatException($"Строка {i + 1}: неизвестная валюта «{parts[0]}».");
                }

                transactions.Add(transaction);
            }
            return transactions;
        }
    }
}
