namespace IQStorm.Shared.Models
{
    public class User
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string UserName { get; set; } = "USER_NAME";
        public string PasswordHash { get; set; } = "PASSWORD_HASH";
        public string PasswordSalt { get; set; } = "PASSWORD_SALT";

        public User Clone()
        {
            return new User
            {
                UserId = this.UserId,
                UserName = this.UserName,
                PasswordHash = this.PasswordHash,
                PasswordSalt = this.PasswordSalt
            };
        }
    }
}
