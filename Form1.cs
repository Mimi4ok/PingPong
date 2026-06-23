using System;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using PingPongOnline.Models;
using PingPongOnline.Server;

namespace PingPongOnline
{
    public partial class Form1 : Form
    {
        private static GameServer internalServer;

        private TcpClient client;
        private StreamReader reader;
        private StreamWriter writer;
        private RoomStatePacket lastState;

        private System.Windows.Forms.Timer inputTimer;
        private string currentDirection = "None";
        private int myPlayerNumber = 0;

        public Form1()
        {
            // Цей метод обов'язковий для роботи дизайнера, він ініціалізує компоненти
            InitializeComponent();

            // Налаштування вікна гри
            this.Text = "Ping-Pong Online";
            this.ClientSize = new Size(800, 600);
            this.DoubleBuffered = true;
            this.BackColor = Color.Black;
            this.StartPosition = FormStartPosition.CenterScreen;

            // Підписка на події малювання та клавіатури
            this.Paint += GameForm_Paint;
            this.KeyDown += GameForm_KeyDown;
            this.KeyUp += GameForm_KeyUp;

            // Ігровий таймер введення
            inputTimer = new System.Windows.Forms.Timer { Interval = 16 };
            inputTimer.Tick += InputTimer_Tick;

            InitializeGameConnection();
        }

        private async void InitializeGameConnection()
        {
            const int Port = 8888;
            try
            {
                client = new TcpClient();
                await client.ConnectAsync("127.0.0.1", Port);
            }
            catch
            {
                // Якщо сервера немає, запускаємо локальний у фоні
                internalServer = new GameServer();
                internalServer.Start(Port);

                client = new TcpClient();
                await client.ConnectAsync("127.0.0.1", Port);
            }

            var stream = client.GetStream();
            reader = new StreamReader(stream, Encoding.UTF8);
            writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            // Заходимо в кімнату за замовчуванням
            await writer.WriteLineAsync(JsonSerializer.Serialize(new JoinRoomPacket { RoomId = "1" }));

            inputTimer.Start();
            _ = Task.Run(() => ListenServerAsync());
        }

        private async Task ListenServerAsync()
        {
            try
            {
                string line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var basePacket = JsonSerializer.Deserialize<BasePacket>(line);
                    if (basePacket != null && basePacket.Type == PacketType.RoomState)
                    {
                        lastState = JsonSerializer.Deserialize<RoomStatePacket>(line);
                        if (myPlayerNumber == 0) myPlayerNumber = lastState.PlayerNumber;

                        this.BeginInvoke(new Action(() => this.Invalidate()));
                    }
                }
            }
            catch { }
        }

        private void GameForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.W || e.KeyCode == Keys.Up) currentDirection = "Up";
            if (e.KeyCode == Keys.S || e.KeyCode == Keys.Down) currentDirection = "Down";
        }

        private void GameForm_KeyUp(object sender, KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.W || e.KeyCode == Keys.Up) && currentDirection == "Up") currentDirection = "None";
            if ((e.KeyCode == Keys.S || e.KeyCode == Keys.Down) && currentDirection == "Down") currentDirection = "None";
        }

        private void InputTimer_Tick(object sender, EventArgs e)
        {
            if (writer == null || currentDirection == "None") return;
            try { writer.WriteLine(JsonSerializer.Serialize(new MoveInputPacket { Direction = currentDirection })); } catch { }
        }

        private void GameForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            if (lastState == null)
            {
                g.DrawString("Пошук сервера та підключення...", new Font("Arial", 16), Brushes.White, new PointF(230, 280));
                return;
            }

            // Ракетки та м'яч
            g.FillRectangle(Brushes.White, 20, lastState.Player1Y, 15, 100);
            g.FillRectangle(Brushes.White, ClientSize.Width - 35, lastState.Player2Y, 15, 100);
            g.FillEllipse(Brushes.Crimson, lastState.BallX, lastState.BallY, 15, 15);

            // Рахунок
            g.DrawString($"{lastState.Score1}   :   {lastState.Score2}", new Font("Segoe UI", 26, FontStyle.Bold), Brushes.White, new PointF(ClientSize.Width / 2 - 70, 20));

            // Екрани статусів
            if (lastState.GameState == "Waiting")
                g.DrawString("Очікування другого гравця (відкрий ще одне вікно)...", new Font("Arial", 14), Brushes.Yellow, new PointF(180, 80));
            else if (lastState.GameState == "Finished")
                g.DrawString("ГРА ЗАКІНЧЕНА!", new Font("Arial", 24, FontStyle.Bold), Brushes.GreenYellow, new PointF(270, 250));

            g.DrawString($"Ви: Гравець {myPlayerNumber}", new Font("Arial", 10), Brushes.Gray, new PointF(10, ClientSize.Height - 25));
        }
    }
}