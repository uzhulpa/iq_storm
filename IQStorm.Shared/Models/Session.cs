namespace IQStorm.Shared.Models
{
    public class Session
    {
        public Guid SessionId { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; } = Guid.Empty;
    }
}
