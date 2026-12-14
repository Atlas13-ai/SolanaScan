using Xunit;

namespace SolanaLab.Tests
{
    public class CTransferListTests
    {
        // Тестовый ответ из разбора кода (страница 16) + перевод токена.
        private const string ExampleJson = """
        [
          {
            "signature": "sig1",
            "transactionError": null,
            "nativeTransfers": [
              {"fromUserAccount":"A","toUserAccount":"B","amount":450000000},
              {"fromUserAccount":"C","toUserAccount":"A","amount":2000000000}
            ]
          },
          {
            "signature": "sig2",
            "transactionError": {"code": 1},
            "nativeTransfers": [
              {"fromUserAccount":"A","toUserAccount":"D","amount":3000000000}
            ]
          },
          {
            "signature": "sig3",
            "transactionError": null,
            "nativeTransfers": [
              {"fromUserAccount":"A","toUserAccount":"A","amount":1000000000},
              {"fromUserAccount":"A","toUserAccount":"E","amount":1}
            ],
            "tokenTransfers": [
              {"fromUserAccount":"A","toUserAccount":"F","tokenAmount":14.5,
               "mint":"EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v"}
            ]
          }
        ]
        """;

        [Fact]
        public void LoadFromJson_KeepsOnlyOutgoingFromSuccessfulTransactions()
        {
            CTransferList list = new CTransferList(new CFakeSource(new List<CTransaction>()));

            list.LoadFromJson(ExampleJson, "A");

            List<CTransfer> all = list.GetAll();
            Assert.Equal(3, all.Count);
            Assert.Equal("B", all[0].ToUserAccount);
            Assert.Equal("E", all[1].ToUserAccount);
            Assert.IsType<CTokenTransfer>(all[2]);
            Assert.Equal("F", all[2].ToUserAccount);
        }

        [Fact]
        public void LoadFromJson_RemembersSignatureOfTransaction()
        {
            CTransferList list = new CTransferList(new CFakeSource(new List<CTransaction>()));

            list.LoadFromJson(ExampleJson, "A");

            Assert.Equal(new[] { "sig1", "sig3", "sig3" }, list.GetAll().Select(t => t.Signature));
        }

        [Fact]
        public void LoadFromJson_ClearsPreviousResult()
        {
            CTransferList list = new CTransferList(new CFakeSource(new List<CTransaction>()));

            list.LoadFromJson(ExampleJson, "A");
            list.LoadFromJson(ExampleJson, "B");

            Assert.Empty(list.GetAll());
        }

        [Fact]
        public void Load_RaisesOnTransfersLoadedOnce()
        {
            CTransferList list = new CTransferList(new CFakeSource(new List<CTransaction>()));
            int calls = 0;
            List<CTransfer>? received = null;
            list.OnTransfersLoaded += transfers =>
            {
                calls++;
                received = transfers;
            };

            list.LoadFromJson(ExampleJson, "C");

            Assert.Equal(1, calls);
            Assert.NotNull(received);
            Assert.Single(received);
        }

        [Fact]
        public async Task LoadAsync_UsesSourceFromInterface()
        {
            List<CTransaction> transactions = CHeliusSource.ParseTransactions(ExampleJson);
            CFakeSource source = new CFakeSource(transactions);
            CTransferList list = new CTransferList(source);

            await list.LoadAsync("A", 1);

            Assert.Equal(1, source.RequestCount);
            Assert.Single(list.GetAll());
        }

        [Fact]
        public async Task GetDetail_FindsTransactionBySignature()
        {
            CFakeSource source = new CFakeSource(CHeliusSource.ParseTransactions(ExampleJson));
            CTransferList list = new CTransferList(source);
            await list.LoadAsync("A", 3);

            CTransaction? detail = await list.GetDetail(list.GetAll()[1]);

            Assert.NotNull(detail);
            Assert.Equal("sig3", detail.Signature);
            Assert.Equal(3, detail.GetAllTransfers().Count);
        }

        [Fact]
        public void Source_CannotBeSetToNull()
        {
            CFakeSource source = new CFakeSource(new List<CTransaction>());
            CTransferList list = new CTransferList(source);

            list.Source = null!;

            Assert.Same(source, list.Source);
        }

        [Fact]
        public void Sources_NormalizeAddressByNetworkRules()
        {
            ITransactionSource solana = new CHeliusSource();
            ITransactionSource ethereum = new CEthereumSource();

            // В Solana регистр важен, в Ethereum — нет.
            Assert.Equal("AbC", solana.NormalizeAddress(" AbC "));
            Assert.Equal("0xabc", ethereum.NormalizeAddress(" 0xAbC "));
        }
    }
}
