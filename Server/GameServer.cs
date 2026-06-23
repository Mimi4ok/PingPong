using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using PingPongOnline.Models;

namespace PingPongOnline.Server
{
    public class GameServer
    {
        private TcpListener listener;
        private bool isRunning;
        public ConcurrentDictionary<string, GameRoom> Rooms = new ConcurrentDictionary<string, GameRoom>();

        public void Start(int port)
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            isRunning = true;

            Rooms.TryAdd("1", new GameRoom("1"));

            Task.Run(async () =>
            {
                while (isRunning)
                {
                    try
                    {
                        TcpClient client = await listener.AcceptTcpClientAsync();
                        _ = Task.Run(() => HandleClientAsync(client));
                    }
                    catch { break; }
                }
            });
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            NetworkStream stream = client.GetStream();
            StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            StreamWriter writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            GameRoom currentRoom = null;
            int playerNumber = 0;

            try
            {
                string line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var basePacket = JsonSerializer.Deserialize<BasePacket>(line);
                    if (basePacket == null) continue;

                    if (basePacket.Type == PacketType.JoinRoom)
                    {
                        var joinPacket = JsonSerializer.Deserialize<JoinRoomPacket>(line);
                        if (Rooms.TryGetValue(joinPacket.RoomId, out var room))
                        {
                            currentRoom = room;
                            playerNumber = room.AddPlayer(writer);
                        }
                    }
                    else if (basePacket.Type == PacketType.MoveInput && currentRoom != null)
                    {
                        var movePacket = JsonSerializer.Deserialize<MoveInputPacket>(line);
                        currentRoom.ProcessInput(playerNumber, movePacket.Direction);
                    }
                }
            }
            catch { }
            finally
            {
                currentRoom?.RemovePlayer(writer);
                client.Close();
            }
        }
    }
}