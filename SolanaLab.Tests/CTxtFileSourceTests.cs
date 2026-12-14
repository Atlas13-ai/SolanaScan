using Xunit;

namespace SolanaLab.Tests
{
    public class CTxtFileSourceTests
    {
        // Те же строки, что и в transfers.txt.
        private static readonly string[] Lines =
        {
            "SOL;id1;id2;450000000",
            "USDT;id1;id3;12.5",
            "SOL;id2;id1;1000000000",
            "USDT;id4;id1;50",
            "SOL;id1;id5;1",
            "USDT;id1;id6;3.75",
            "SOL;id3;id4;250000000",
            "SOL;id1;id1;700000000",
            "USDT;id2;id7;100",
            "SOL;id1;id8;3000000000",
            ""
        };

        [Fact]
        public void ParseLines_CreatesTransferOfRightType()
        {
            List<CTransaction> transactions = CTxtFileSource.ParseLines(Lines);

            Assert.Equal(10, transactions.Count);
            Assert.IsType<CSolTransfer>(transactions[0].GetAllTransfers()[0]);
            CTokenTransfer usdt = Assert.IsType<CTokenTransfer>(transactions[1].GetAllTransfers()[0]);
            Assert.Equal(12.5m, usdt.TokenAmount);
            Assert.Equal("USDT", usdt.Symbol);
        }

        [Fact]
        public void TransferList_FromFile_KeepsOnlyOutgoing()
        {
            CTransferList list = new CTransferList();

            list.Load(CTxtFileSource.ParseLines(Lines), "id1");

            Assert.Equal(new[] { "id2", "id3", "id5", "id6", "id8" },
                list.GetAll().Select(t => t.ToUserAccount));
        }

        [Fact]
        public void ParseLines_BadLineThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => CTxtFileSource.ParseLines(new[] { "SOL;id1;id2" }));
            Assert.Throws<FormatException>(() => CTxtFileSource.ParseLines(new[] { "BTC;id1;id2;1" }));
        }

        [Fact]
        public async Task FileSource_WorksThroughInterface()
        {
            string path = Path.GetTempFileName();
            File.WriteAllLines(path, Lines);
            try
            {
                ITransactionSource source = new CTxtFileSource(path);
                CTransferList list = new CTransferList(source);

                await list.LoadAsync("id1", 3);
                CTransaction? detail = await list.GetDetail(list.GetAll()[0]);

                Assert.Equal(5, list.GetAll().Count);
                Assert.NotNull(detail);
                Assert.Equal("txt-1", detail.Signature);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public async Task FileSource_MissingFileThrows()
        {
            ITransactionSource source = new CTxtFileSource("нет_такого_файла.txt");

            await Assert.ThrowsAsync<FileNotFoundException>(() => source.GetTransactions("id1", 3));
        }
    }
}
