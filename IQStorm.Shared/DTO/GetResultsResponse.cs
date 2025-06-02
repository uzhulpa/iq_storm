namespace IQStorm.Shared.DTO
{
    public class GetResultsResponse
    {
        public bool Success { get; set; } = false;
        public string RoomName { get; set; } = "ROOM_NAME";
        public List<ResultsPageMemberDTO> RoomMembers { get; set; } = new();
        public string? ErrorMessage { get; set; } = null;
    }
}
