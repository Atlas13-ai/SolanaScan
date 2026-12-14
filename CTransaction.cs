using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SolanaLab
{
    public class CTransaction
    {
        public string Signature { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public long Fee { get; set; }
        public long Timestamp { get; set; }
        public object? TransactionError { get; set; }
        public List<CSolTransfer>? NativeTransfers { get; set; }
        public List<CTokenTransfer>? TokenTransfers { get; set; }

        /// <summary>Переводы основной монеты других сетей (например, ETH). Заполняет источник.</summary>
        [JsonIgnore]
        public List<CEthTransfer>? EthTransfers { get; set; }

        /// <summary>Готовый текст комиссии. Если пусто — комиссия в лампортах Solana.</summary>
        [JsonIgnore]
        public string FeeText { get; set; } = string.Empty;

        /// <summary>Все переводы транзакции одним списком: монета сети и токены.</summary>
        public List<CTransfer> GetAllTransfers()
        {
            List<CTransfer> all = new List<CTransfer>();
            if (NativeTransfers != null) all.AddRange(NativeTransfers);
            if (EthTransfers != null) all.AddRange(EthTransfers);
            if (TokenTransfers != null) all.AddRange(TokenTransfers);
            return all;
        }

        /// <summary>Текст для панели подробностей.</summary>
        public string GetDetails()
        {
            string time = Timestamp > 0
                ? DateTimeOffset.FromUnixTimeSeconds(Timestamp).LocalDateTime.ToString("dd.MM.yyyy HH:mm:ss")
                : "неизвестно";
            string status = TransactionError == null ? "успешно" : "ошибка";
            string fee = FeeText != "" ? FeeText : $"{Fee / CSolTransfer.LamportsPerSol} SOL";

            List<string> lines = new List<string>
            {
                $"Подпись: {Signature}",
                $"Время: {time}",
                $"Тип: {Type}",
                $"Статус: {status}",
                $"Комиссия: {fee}"
            };
            if (Description != "") lines.Add($"Описание: {Description}");

            lines.Add("Переводы:");
            foreach (CTransfer transfer in GetAllTransfers())
                lines.Add($"  {transfer}");

            return string.Join("\n", lines);
        }
    }
}
