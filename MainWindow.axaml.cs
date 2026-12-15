using Avalonia.Controls;
using Avalonia.Input;
using System.Collections.Generic;
using System.Net.Http;
using System.IO;
using System.Text.Json;

namespace SolanaLab
{
    public partial class MainWindow : Window
    {
        // Берём транзакций с запасом, а 3 последних исходящих перевода отбирает CTransferList.
        private const int TransactionLimit = 50;

        // Все источники хранятся как интерфейс: окну не важно, какая сеть выбрана.
        private List<ITransactionSource> sources = new List<ITransactionSource>
        {
            new CHeliusSource(),
            new CEthereumSource(),
            new CTxtFileSource(System.IO.Path.Combine(AppContext.BaseDirectory, "transfers.txt"))
        };

        private CTransferList transferList = new CTransferList();

        public MainWindow()
        {
            InitializeComponent();

            transferList.OnTransfersLoaded += TransferList_OnTransfersLoaded;

            foreach (ITransactionSource source in sources)
                SourceComboBox.Items.Add(source.Name);
            SourceComboBox.SelectedIndex = 0;
        }

        private void SourceComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (SourceComboBox.SelectedIndex < 0) return;
            transferList.Source = sources[SourceComboBox.SelectedIndex];
        }

        // Список сам сообщает, что переводы отобраны, — окно только перерисовывает их.
        private void TransferList_OnTransfersLoaded(List<CTransfer> transfers)
        {
            TransfersListBox.ItemsSource = null;
            TransfersListBox.ItemsSource = transfers;
            StatusText.Text = transfers.Count == 0
                ? "Исходящих переводов не найдено"
                : $"Найдено переводов: {transfers.Count}";
        }

        private async void WalletBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || WalletBox.IsReadOnly) return;

            string address = (WalletBox.Text ?? "").Trim();
            TransfersListBox.ItemsSource = null;
            DetailsBox.Text = "";
            StatusText.Text = "";
            if (address == "") return;

            WalletBox.IsReadOnly = true;
            SourceComboBox.IsEnabled = false;
            StatusText.Text = $"Загрузка из {transferList.Source.Name}...";
            try
            {
                await transferList.LoadAsync(address, TransactionLimit);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException or FormatException)
            {
                StatusText.Text = $"Ошибка загрузки: {ex.Message}";
            }
            finally
            {
                WalletBox.IsReadOnly = false;
                SourceComboBox.IsEnabled = true;
            }
        }

        private async void TransfersListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (TransfersListBox.SelectedItem is not CTransfer transfer)
            {
                DetailsBox.Text = "";
                return;
            }

            DetailsBox.Text = "Загрузка подробностей...";
            try
            {
                CTransaction? transaction = await transferList.GetDetail(transfer);
                if (TransfersListBox.SelectedItem != transfer) return;
                DetailsBox.Text = transaction?.GetDetails() ?? "Транзакция не найдена";
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException or FormatException)
            {
                DetailsBox.Text = $"Ошибка загрузки: {ex.Message}";
            }
        }
    }
}
