using IQStorm.Shared.Enums;

namespace IQStorm.Shared.Messages
{
    public abstract class MessageBase
    {
        
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public MessageType MessageType { get; set; }
        public string PayloadJson { get; set; } = string.Empty;
    }
}
