using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IQStorm.Shared.DTO
{
    // для отображения в списке комнат на MainPage в клиенте: ID (для входа), название, кол-во участников, наличие пароля
    public class MainPageRoomDTO
    {
        public Guid RoomId { get; set; } = Guid.Empty;
        public string RoomName { get; set; } = string.Empty;
        public int MembersCount { get; set; } = 0;
        public bool HasPassword { get; set; } = false;
    }
}
