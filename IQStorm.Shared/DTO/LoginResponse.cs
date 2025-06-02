namespace IQStorm.Shared.DTO
{
    public class LoginResponse
    {
        public Guid? UserId { get; set; }
        public bool Success { get; set; } = false;
        public string? ErrorMessage { get; set; } = null;
    }
}
