using System.Text.Json.Serialization;

namespace PingPongOnline.Models
{
    public enum PacketType { JoinRoom, MoveInput, RoomState }

    public class BasePacket
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PacketType Type { get; set; }
    }

    public class JoinRoomPacket : BasePacket
    {
        public string RoomId { get; set; }
        public JoinRoomPacket() => Type = PacketType.JoinRoom;
    }

    public class MoveInputPacket : BasePacket
    {
        public string Direction { get; set; } // "Up", "Down", "None"
        public MoveInputPacket() => Type = PacketType.MoveInput;
    }

    public class RoomStatePacket : BasePacket
    {
        public float BallX { get; set; }
        public float BallY { get; set; }
        public float Player1Y { get; set; }
        public float Player2Y { get; set; }
        public int Score1 { get; set; }
        public int Score2 { get; set; }
        public string GameState { get; set; } // "Waiting", "Playing", "Finished"
        public int PlayerNumber { get; set; }
        public RoomStatePacket() => Type = PacketType.RoomState;
    }
}