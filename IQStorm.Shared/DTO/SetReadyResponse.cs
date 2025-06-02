namespace IQStorm.Shared.DTO
{
    public class SetReadyResponse
    {
        public bool Success { get; set; } = false;
        public string? ErrorMessage { get; set; } = string.Empty;
    }
}
