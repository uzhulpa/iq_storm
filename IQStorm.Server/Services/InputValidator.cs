using System.Text;
using System.Text.RegularExpressions;

namespace IQStorm.Server.Services
{
    public static class InputValidator
    {
        public static bool ValidateUsername(string username, out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                errorMessage = "Никнейм не может быть пустым.";
                return false;
            }

            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9]{4,24}$"))
            {
                errorMessage = "Никнейм должен\nсодержать только латинские буквы и цифры\nбыть длиной от 4 до 24 символов\n не содержать пробелов";
                return false;
            }

            errorMessage = string.Empty;
            return true;
            /*StringBuilder errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(username))
            {
                errorMessage = "Никнейм не может быть пустым.";
                return false;
            }

            foreach (char c in username)
            {
                if (!(char.IsLetterOrDigit(c) && (c <= 0x007F)))
                {
                    errors.AppendLine("Никнейм может содержать только латинские буквы и арабские цифры.");
                    break;
                }
            }

            if (username.Length < 4)
            {
                errors.AppendLine("Никнейм должен быть не короче 4 символов.");
            }
            else if (username.Length > 24)
            {
                errors.AppendLine("Никнейм должен быть не длиннее 24 символов.");
            }

            if (username.Contains(" "))
            {
                errors.AppendLine("Никнейм не должен содержать пробелов.");
            }

            errorMessage = errors.ToString();
            return string.IsNullOrEmpty(errorMessage);*/
        }

        public static bool ValidatePassword(string password, out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                errorMessage = "Пароль не может быть пустым.";
                return false;
            }
            if (!Regex.IsMatch(password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)[A-Za-z\d]{8,32}$"))
            {
                errorMessage = "Пароль должен\n" +
                              "содержать 8-32 символа\n" +
                              "иметь хотя бы одну заглавную и строчную букву\n" +
                              "содержать хотя бы одну цифру\n" +
                              "состоять только из латинских букв и цифр (без пробелов)";
                return false;
            }

            errorMessage = string.Empty;
            return true;
            /*StringBuilder errors = new StringBuilder();

            foreach (char c in password)
            {
                if (!(char.IsLetterOrDigit(c) && (c <= 0x007A)))
                {
                    errors.AppendLine("Пароль содержит недопустимые символы. Разрешены только латинские буквы и арабские цифры.");
                    break;
                }
            }

            if (password.Length < 8)
            {
                errors.AppendLine("Пароль должен содержать не менее 8 символов.");
            }

            if (password.Length > 32)
            {
                errors.AppendLine("Пароль должен содержать не более 32 символов.");
            }

            bool hasUpper = false;
            bool hasLower = false;
            foreach (char c in password)
            {
                if (char.IsUpper(c)) hasUpper = true;
                if (char.IsLower(c)) hasLower = true;
            }

            if (!hasUpper)
            {
                errors.AppendLine("Пароль должен содержать как минимум одну заглавную букву.");
            }

            if (!hasLower)
            {
                errors.AppendLine("Пароль должен содержать как минимум одну строчную букву.");
            }

            bool hasDigit = false;
            foreach (char c in password)
            {
                if (char.IsDigit(c)) hasDigit = true;
            }

            if (!hasDigit)
            {
                errors.AppendLine("Пароль должен содержать как минимум одну цифру.");
            }

            if (password.Contains(" "))
            {
                errors.AppendLine("Пароль не должен содержать пробелов.");
            }

            errorMessage = errors.ToString();
            return string.IsNullOrEmpty(errorMessage);*/
        }

        public static bool ValidateRoomName(string roomName, out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(roomName))
            {
                errorMessage = "Название комнаты не может быть пустым.";
                return false;
            }
            if (!Regex.IsMatch(roomName, @"^(?=\S)(?!.* {2})[a-zA-Z0-9 ]{4,16}(?<!\s)$"))
            {
                errorMessage = "Название комнаты должно\n" +
                               "содержать от 4 до 16 символов\n" +
                               "состоять только из латинских букв, цифр и пробелов\n" +
                               "не начинаться и не заканчиваться пробелом\n" +
                               "не содержать несколько пробелов подряд";
                return false;
            }

            errorMessage = string.Empty;
            return true;
            /*StringBuilder errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(roomName))
            {
                errorMessage = "Название комнаты не может быть пустым.";
                return false;
            }

            foreach (char c in roomName)
            {
                if (!(char.IsLetterOrDigit(c) || c == ' '))
                {
                    errors.AppendLine("Название комнаты может содержать только латинские буквы, арабские цифры и одиночные пробелы между словами.");
                    break;
                }
            }

            if (roomName.Length < 4)
            {
                errors.AppendLine("Название комнаты должно быть не короче 4 символов.");
            }
            else if (roomName.Length > 16)
            {
                errors.AppendLine("Название комнаты должно быть не длиннее 16 символов.");
            }

            if (roomName.StartsWith(' ') || roomName.EndsWith(' '))
            {
                errors.AppendLine("Название комнаты не может начинаться или заканчиваться пробелом.");
            }
            else if (roomName.Contains("  "))
            {
                errors.AppendLine("Название комнаты не может содержать несколько пробелов подряд.");
            }

            errorMessage = errors.ToString();
            return string.IsNullOrEmpty(errorMessage);*/
        }
    }
}
