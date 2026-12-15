using System.Net.Sockets;

namespace Client;

public class Form1 : Form
{
    private const int Port = 8888;

    private readonly TextBox ipBox = new() { Text = "127.0.0.1", Width = 160 };
    private readonly Button connectButton = new() { Text = "Connect", AutoSize = true };
    private readonly TextBox chatBox = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical
    };
    private readonly TextBox messageBox = new() { Dock = DockStyle.Fill };
    private readonly Button sendButton = new() { Text = "Send", AutoSize = true, Enabled = false };

    private TcpClient? client;
    private StreamWriter? writer;
    private bool closing;

    public Form1()
    {
        Text = "Coffee Shop Chatbot";
        ClientSize = new Size(480, 520);
        Font = new Font("Segoe UI", 10);
        StartPosition = FormStartPosition.WindowsDefaultLocation;

        var topPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        topPanel.Controls.Add(new Label { Text = "Server IP:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) });
        topPanel.Controls.Add(ipBox);
        topPanel.Controls.Add(connectButton);

        var bottomPanel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottomPanel.Controls.Add(messageBox, 0, 0);
        bottomPanel.Controls.Add(sendButton, 1, 0);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(topPanel, 0, 0);
        layout.Controls.Add(chatBox, 0, 1);
        layout.Controls.Add(bottomPanel, 0, 2);
        Controls.Add(layout);

        AcceptButton = sendButton;   // Enter key sends the message
        connectButton.Click += ConnectButton_Click;
        sendButton.Click += SendButton_Click;
    }

    private async void ConnectButton_Click(object? sender, EventArgs e)
    {
        connectButton.Enabled = false;
        ipBox.Enabled = false;

        try
        {
            client = new TcpClient();
            await client.ConnectAsync(ipBox.Text.Trim(), Port);

            using NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream);
            writer = new StreamWriter(stream) { AutoFlush = true };
            sendButton.Enabled = true;
            messageBox.Focus();

            // Awaiting keeps the form responsive while waiting for replies
            while (await reader.ReadLineAsync() is string reply && !closing)
                AppendLine(reply);

            AppendLine("Server disconnected.");
        }
        catch (Exception ex) when (ex is SocketException or IOException or ObjectDisposedException)
        {
            AppendLine("Connection problem: " + ex.Message);
        }
        finally
        {
            writer = null;
            client?.Dispose();
            if (!closing)
            {
                sendButton.Enabled = false;
                connectButton.Enabled = true;
                ipBox.Enabled = true;
            }
        }
    }

    private void SendButton_Click(object? sender, EventArgs e)
    {
        string message = messageBox.Text;
        if (writer is null || string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            AppendLine("You >> " + message);
            writer.WriteLine(message);
            messageBox.Clear();
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            AppendLine("Could not send the message. " + ex.Message);
        }
    }

    private void AppendLine(string line)
    {
        if (!closing)
            chatBox.AppendText(line + Environment.NewLine);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        closing = true;
        client?.Dispose();
        base.OnFormClosed(e);
    }
}
