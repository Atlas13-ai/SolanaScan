using System.Collections.Generic;
using System.Threading.Tasks;

namespace SolanaLab
{
    /// <summary>
    /// Общий контракт для источника данных о транзакциях.
    /// Окно и список переводов не знают, из какой сети и каким способом приходят данные.
    /// </summary>
    public interface ITransactionSource
    {
        /// <summary>Название источника для отображения в окне.</summary>
        string Name { get; }

        /// <summary>Приводит адрес к виду, принятому в этой сети (например, регистр букв).</summary>
        string NormalizeAddress(string address);

        /// <summary>Последние транзакции кошелька.</summary>
        Task<List<CTransaction>> GetTransactions(string address, int limit);

        /// <summary>Подробности одной транзакции по её подписи (хешу).</summary>
        Task<CTransaction?> GetTransactionDetail(string signature);
    }
}
