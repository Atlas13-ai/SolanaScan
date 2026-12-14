using Avalonia.Controls;
using Avalonia.Input;
using System.Net.Http;
using System.Text.Json;

namespace SolanaLab
{
    public partial class MainWindow : Window
    {
        private CTransferList transferList = new CTransferList();
        private static readonly HttpClient client = new HttpClient();
        private const string ApiKey = "dd273644-6537-4395-9817-2b5814727e03";

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void WalletBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || WalletBox.IsReadOnly) return;

            string address = WalletBox.Text ?? "";
            TransferBox.Text = "";
            if (address == "") return;

            WalletBox.IsReadOnly = true;
            try
            {
                string url = $"https://mainnet.helius-rpc.com/v0/addresses/{Uri.EscapeDataString(address)}/transactions";
                string json = await client.GetStringAsync($"{url}?api-key={ApiKey}&limit=3");

                transferList.LoadFromJson(json, address);
                TransferBox.Text = string.Join("\n", transferList.GetAll());
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
            {
                TransferBox.Text = "";
            }
            finally
            {
                WalletBox.IsReadOnly = false;
            }
        }
    }
}
