using Xunit;

namespace SolanaLab.Tests
{
    public class CTransferTests
    {
        // Таблица направлений из разбора: для адреса A исходящий только A → B.
        [Theory]
        [InlineData("A", "B", true)]
        [InlineData("B", "A", false)]
        [InlineData("A", "A", false)]
        [InlineData("B", "C", false)]
        [InlineData("A", "", false)]
        public void IsOutgoing_ChecksSenderAndReceiver(string from, string to, bool expected)
        {
            CTransfer transfer = new CSolTransfer { FromUserAccount = from, ToUserAccount = to };

            Assert.Equal(expected, transfer.IsOutgoing("A"));
        }

        [Theory]
        [InlineData(1, "0.000000001")]
        [InlineData(450_000_000, "0.45")]
        [InlineData(3_000_000_000, "3")]
        public void SolTransfer_ConvertsLamportsToSol(long lamports, string expectedSol)
        {
            CSolTransfer transfer = new CSolTransfer { Amount = lamports };

            Assert.Equal(decimal.Parse(expectedSol, System.Globalization.CultureInfo.InvariantCulture), transfer.Sol);
        }

        // Полиморфизм: через ссылку базового типа вызывается Description нужного наследника.
        [Fact]
        public void Description_DependsOnTransferType()
        {
            CTransfer sol = new CSolTransfer { Amount = 1_000_000_000 };
            CTransfer usdc = new CTokenTransfer
            {
                TokenAmount = 5,
                Mint = "EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v"
            };

            Assert.EndsWith("SOL", sol.Description);
            Assert.Equal("5 USDC", usdc.Description);
        }

        [Fact]
        public void TokenTransfer_ShortensUnknownMint()
        {
            CTokenTransfer transfer = new CTokenTransfer { Mint = "AbCd1234567890WxYz" };

            Assert.Equal("AbCd…WxYz", transfer.Symbol);
        }

        [Fact]
        public void TokenTransfer_NullMintBecomesEmpty()
        {
            CTokenTransfer transfer = new CTokenTransfer { Mint = null! };

            Assert.Equal("", transfer.Mint);
        }
    }
}
