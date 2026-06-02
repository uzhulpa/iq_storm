namespace IQStorm.Shared.DTO
{
    public class SendChoiseAnswerResponse
    {
        public bool Success { get; set; } = false;
        public bool IsCorrect { get; set; } = false;
        public string? CorrectAnswer { get; set; } = null;
        public string? ErrorMessage { get; set; } = null;
    }
}
