namespace IQStorm.Shared.Models
{
    public class RoomMember
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public bool IsReady { get; set; } = false;
        public int Score { get; set; } = 0;
    }
}
