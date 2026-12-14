using Xunit;

namespace SolanaLab.Tests
{
    public class CEthereumSourceTests
    {
        // Упрощённый ответ Blockscout: три транзакции кошелька 0xAAA.
        private const string TxJson = """
        {
          "items": [
            {
              "hash": "0xh1", "status": "ok", "method": null,
              "transaction_types": ["coin_transfer"],
              "timestamp": "2026-12-14T13:47:47.000000Z",
              "value": "450000000000000000",
              "fee": {"value": "21000000000000"},
              "from": {"hash": "0xAAA"}, "to": {"hash": "0xBBB"}
            },
            {
              "hash": "0xh2", "status": "ok", "method": "transfer",
              "timestamp": "2026-12-14T13:40:00.000000Z",
              "value": "0",
              "from": {"hash": "0xAAA"}, "to": {"hash": "0xdAC17F958D2ee523a2206206994597C13D831ec7"}
            },
            {
              "hash": "0xh3", "status": "error", "result": "out of gas",
              "value": "1000000000000000000",
              "from": {"hash": "0xAAA"}, "to": {"hash": "0xCCC"}
            }
          ]
        }
        """;

        // Перевод USDT (6 знаков после запятой) и спам-токен с огромной суммой.
        private const string TokenJson = """
        {
          "items": [
            {
              "transaction_hash": "0xh2",
              "from": {"hash": "0xAAA"}, "to": {"hash": "0xDDD"},
              "total": {"value": "12500000", "decimals": "6"},
              "token": {"symbol": "USDT", "address_hash": "0xdAC17F958D2ee523a2206206994597C13D831ec7"}
            },
            {
              "transaction_hash": "0xh2",
              "from": {"hash": "0xAAA"}, "to": {"hash": "0xEEE"},
              "total": {"value": "99999999999999999999999999999999999999999", "decimals": "0"},
              "token": {"symbol": "SPAM", "address_hash": "0x123"}
            },
            {
              "transaction_hash": "0xother",
              "from": {"hash": "0xAAA"}, "to": {"hash": "0xFFF"},
              "total": {"value": "1", "decimals": "0"},
              "token": {"symbol": "X", "address_hash": "0x456"}
            }
          ]
        }
        """;

        [Fact]
        public void EthTransfer_ConvertsWeiToEth()
        {
            CEthTransfer transfer = new CEthTransfer { Amount = 450_000_000_000_000_000m };

            Assert.Equal(0.45m, transfer.Eth);
        }

        [Theory]
        [InlineData("12500000", 6, "12.5")]
        [InlineData("1", 18, "0.000000000000000001")]
        [InlineData("42", 0, "42")]
        public void TryParseUnits_ShiftsDecimalPoint(string value, int decimals, string expected)
        {
            Assert.True(CEthereumSource.TryParseUnits(value, decimals, out decimal result));
            Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result);
        }

        [Fact]
        public void TryParseUnits_TooBigValueFails()
        {
            Assert.False(CEthereumSource.TryParseUnits(new string('9', 40), 0, out _));
        }

        [Fact]
        public void ParseTransactions_ConvertsToCommonClasses()
        {
            List<CTransaction> transactions = CEthereumSource.ParseTransactions(TxJson, TokenJson, 10);

            Assert.Equal(3, transactions.Count);

            CEthTransfer eth = Assert.IsType<CEthTransfer>(Assert.Single(transactions[0].GetAllTransfers()));
            Assert.Equal("0xaaa", eth.FromUserAccount);
            Assert.Equal(0.45m, eth.Eth);
            Assert.Equal("0.000021 ETH", transactions[0].FeeText.Replace(',', '.'));

            // Вторая транзакция без ETH, но с USDT; спам и чужой хеш отброшены.
            CTokenTransfer usdt = Assert.IsType<CTokenTransfer>(Assert.Single(transactions[1].GetAllTransfers()));
            Assert.Equal("USDT", usdt.Symbol);
            Assert.Equal(12.5m, usdt.TokenAmount);

            Assert.NotNull(transactions[2].TransactionError);
        }

        [Fact]
        public void ParseTransactions_RespectsLimit()
        {
            List<CTransaction> transactions = CEthereumSource.ParseTransactions(TxJson, TokenJson, 1);

            Assert.Single(transactions);
        }

        [Fact]
        public void TransferList_WithEthereumData_KeepsOutgoingOfAllTypes()
        {
            CTransferList list = new CTransferList();

            list.Load(CEthereumSource.ParseTransactions(TxJson, TokenJson, 10), "0xaaa");

            List<CTransfer> all = list.GetAll();
            Assert.Equal(2, all.Count);
            Assert.IsType<CEthTransfer>(all[0]);
            Assert.IsType<CTokenTransfer>(all[1]);
            Assert.Equal("0xh2", all[1].Signature);
        }
    }
}
