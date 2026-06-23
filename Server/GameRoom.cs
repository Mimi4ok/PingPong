using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using PingPongOnline.Models;

namespace PingPongOnline.Server
{
    public class GameRoom
    {
        public string RoomId { get; set; }
        private StreamWriter player1Sign;
        private StreamWriter player2Sign;

        private float ballX = 400, ballY = 300;
        private float ballSpeedX = 6f, ballSpeedY = 4f;
        private float p1Y = 250, p2Y = 250;
        private int score1 = 0, score2 = 0;
        private string gameState = "Waiting";

        private const float FieldWidth = 800;
        private const float FieldHeight = 600;
        private const float PaddleHeight = 100;
        private const float PaddleSpeed = 12f;

        private readonly object lockObj = new object();
        private Thread gameThread;

        public GameRoom(string roomId) => RoomId = roomId;

        public int AddPlayer(StreamWriter writer)
        {
            lock (lockObj)
            {
                if (player1Sign == null)
                {
                    player1Sign = writer;
                    SendStateDirect(player1Sign, 1);
                    return 1;
                }
                else if (player2Sign == null)
                {
                    player2Sign = writer;
                    gameState = "Playing";
                    SendStateDirect(player2Sign, 2);

                    if (gameThread == null || !gameThread.IsAlive)
                    {
                        gameThread = new Thread(GameLoop);
                        gameThread.Start();
                    }
                    return 2;
                }
                return 0;
            }
        }

        public void RemovePlayer(StreamWriter writer)
        {
            lock (lockObj)
            {
                if (player1Sign == writer) player1Sign = null;
                if (player2Sign == writer) player2Sign = null;
                gameState = "Waiting";
                score1 = 0; score2 = 0;
                ResetBall();
            }
        }

        public void ProcessInput(int playerNumber, string direction)
        {
            lock (lockObj)
            {
                float change = direction == "Up" ? -PaddleSpeed : (direction == "Down" ? PaddleSpeed : 0);
                if (playerNumber == 1) p1Y = Math.Max(0, Math.Min(p1Y + change, FieldHeight - PaddleHeight));
                if (playerNumber == 2) p2Y = Math.Max(0, Math.Min(p2Y + change, FieldHeight - PaddleHeight));
            }
        }

        private void GameLoop()
        {
            while (gameState == "Playing")
            {
                lock (lockObj)
                {
                    UpdatePhysics();
                    BroadcastState();
                }
                Thread.Sleep(16);
            }
        }

        private void UpdatePhysics()
        {
            ballX += ballSpeedX;
            ballY += ballSpeedY;

            if (ballY <= 0 || ballY >= FieldHeight - 15) ballSpeedY = -ballSpeedY;

            if (ballX <= 35 && ballX >= 20 && ballY + 15 >= p1Y && ballY <= p1Y + PaddleHeight)
            {
                ballSpeedX = Math.Abs(ballSpeedX) * 1.05f;
                ballX = 36;
            }
            if (ballX >= FieldWidth - 50 && ballX <= FieldWidth - 35 && ballY + 15 >= p2Y && ballY <= p2Y + PaddleHeight)
            {
                ballSpeedX = -Math.Abs(ballSpeedX) * 1.05f;
                ballX = FieldWidth - 51;
            }

            if (ballX < 0) { score2++; ResetBall(); }
            else if (ballX > FieldWidth) { score1++; ResetBall(); }

            if (score1 >= 5 || score2 >= 5) gameState = "Finished";
        }

        private void ResetBall()
        {
            ballX = FieldWidth / 2;
            ballY = FieldHeight / 2;
            ballSpeedX = ballSpeedX > 0 ? -6f : 6f;
            ballSpeedY = 4f;
        }

        private void BroadcastState()
        {
            SendPacket(player1Sign, CreateStatePacket(1));
            SendPacket(player2Sign, CreateStatePacket(2));
        }

        private void SendStateDirect(StreamWriter writer, int pNum) => SendPacket(writer, CreateStatePacket(pNum));

        private RoomStatePacket CreateStatePacket(int pNum) =>
            new RoomStatePacket { BallX = ballX, BallY = ballY, Player1Y = p1Y, Player2Y = p2Y, Score1 = score1, Score2 = score2, GameState = gameState, PlayerNumber = pNum };

        private void SendPacket(StreamWriter writer, object packet)
        {
            if (writer == null) return;
            try { writer.WriteLine(JsonSerializer.Serialize(packet)); } catch { }
        }
    }
}