using System.Collections.ObjectModel;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Input;

namespace networ1._1;

public partial class ChatWindow : Window
{
    private TcpClient? _client;
    private NetworkStream? _stream;
    private Thread? _readThread;
    private readonly ObservableCollection<string> _messages = new();

    public ChatWindow()
    {
        InitializeComponent();
        MessagesList.ItemsSource = _messages;
    }

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (_client != null)
        {
            _client.Close();
            _client = null;
            _stream = null;
            ConnectBtn.Content = "Подключиться";
            SendBtn.IsEnabled = false;
            AddressBox.IsEnabled = true;
            return;
        }

        string[] parts = AddressBox.Text.Trim().Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[1], out _))
        {
            MessageBox.Show("Введите адрес в формате 127.0.0.1:8080", "Ошибка");
            return;
        }

        try
        {
            _client = new TcpClient();
            _client.Connect(parts[0].Trim(), int.Parse(parts[1]));
            _stream = _client.GetStream();

            _readThread = new Thread(ReadLoop)
            {
                IsBackground = true
            };
            _readThread.Start();

            ConnectBtn.Content = "Отключиться";
            SendBtn.IsEnabled = true;
            AddressBox.IsEnabled = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка подключения");
        }
    }

    private void ReadLoop()
    {
        try
        {
            while (_stream != null)
            {
                string? msg = MessageHelper.ReceiveMessage(_stream);
                if (msg == null) break;
                Dispatcher.Invoke(() => _messages.Add(msg));
            }
        }
        catch { }
    }

    private void Send_Click(object sender, RoutedEventArgs e)
    {
        SendMessage();
    }

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            SendMessage();
    }

    private void SendMessage()
    {
        string text = InputBox.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(text) || _stream == null) return;

        try
        {
            MessageHelper.SendMessage(_stream, text);
            InputBox.Clear();
        }
        catch
        {
            MessageBox.Show("Ошибка отправки");
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _client?.Close();
        base.OnClosed(e);
    }
}
