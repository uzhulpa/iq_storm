using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.WPFClient.Services;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class MultipleChoiseQuestionViewModel : ObservableObject
    {
        private readonly TcpClientService _client;
        private DispatcherTimer _timer;
        private int _initialSeconds;

        [ObservableProperty]
        private string _questionText;

        [ObservableProperty]
        private string? _imageBase64;

        [ObservableProperty]
        private int _secondsLeft;

        [ObservableProperty]
        private string _timeDisplay;

        [ObservableProperty]
        private List<AnswerOption> _answerOptions = new();

        [ObservableProperty]
        private string _statusMessage;

        [ObservableProperty]
        private string _answerResultMessage;

        [ObservableProperty]
        private bool _isAnswerSelected;

        public Action<MultipleChoiseQuestionDTO>? OnMultipleChoiseQuestionReceived { get; set; }
        public Action<TextInputQuestionDTO>? OnTextInputQuestionReceived { get; set; }
        public Action? OnQuizFinished { get; set; }

        public MultipleChoiseQuestionViewModel(MultipleChoiseQuestionDTO questionDTO)
        {
            QuestionText = questionDTO.QuestionText;
            ImageBase64 = questionDTO.ImageBase64;
            _initialSeconds = questionDTO.TimeLeft;
            SecondsLeft = questionDTO.TimeLeft;
            TimeDisplay = $"{SecondsLeft / 60}:{SecondsLeft % 60:D2}";
            AnswerResultMessage = string.Empty;

            // Инициализируем варианты ответов
            AnswerOptions = questionDTO.AnswerOptions
                .Select((text, index) => new AnswerOption
                {
                    Text = text,
                    Index = index
                })
                .ToList();

            StatusMessage = string.Empty;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (SecondsLeft > 0)
            {
                SecondsLeft--;
                UpdateTimeDisplay();
            }
            else
            {
                _timer.Stop();
                // Можно добавить автоматическую отправку "время вышло"
            }
        }

        public void ClearQuestion()
        {
            QuestionText = string.Empty;
            ImageBase64 = null;
            StatusMessage = string.Empty;
            AnswerResultMessage = string.Empty;
            AnswerOptions.Clear();
            _timer.Stop();
        }

        private void UpdateTimeDisplay()
        {
            TimeDisplay = $"{SecondsLeft / 60}:{SecondsLeft % 60:D2}";
        }

        private void HandleServerMessage(string message)
        {
            try
            {
                var serverMessage = JsonSerializer.Deserialize<ServerMessage>(message);
                if (serverMessage == null)
                {
                    return;
                }

                switch (serverMessage.MessageType)
                {
                    case MessageType.TimeUpdate:
                        var secondsLeft = JsonSerializer.Deserialize<int>(serverMessage.PayloadJson);
                        SecondsLeft = secondsLeft;
                        UpdateTimeDisplay();
                        break;

                    case MessageType.MultipleChoiceQuestion:
                        HandleMultipleChoiseQuestion(serverMessage);
                        break;

                    case MessageType.TextInputQuestion:
                        HandleTextInputQuestion(serverMessage);
                        break;

                    case MessageType.QuizFinished:
                        HandleQuizFinished(serverMessage);
                        break;

                    case MessageType.ChoiseAnswer:
                        HandleChoiseAnswer(serverMessage);
                        break;

                    case MessageType.TextAnswer:
                        break;

                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
            }
        }

        public void UpdateQuestion(MultipleChoiseQuestionDTO questionDTO)
        {
            QuestionText = questionDTO.QuestionText;
            ImageBase64 = questionDTO.ImageBase64;
            _initialSeconds = questionDTO.TimeLeft;
            SecondsLeft = questionDTO.TimeLeft;
            IsAnswerSelected = false;
            StatusMessage = string.Empty;

            AnswerOptions = questionDTO.AnswerOptions
                .Select((text, index) => new AnswerOption
                {
                    Text = text,
                    Index = index
                })
                .ToList();

            _timer.Start();
        }

        private void HandleMultipleChoiseQuestion(ServerMessage message)
        {
            var questionDTO = JsonSerializer.Deserialize<MultipleChoiseQuestionDTO>(message.PayloadJson);
            if (questionDTO != null)
            {
                _timer.Stop();
                UpdateQuestion(questionDTO);
            }
        }

        private void HandleTextInputQuestion(ServerMessage message)
        {
            var questionDTO = JsonSerializer.Deserialize<TextInputQuestionDTO>(message.PayloadJson);

            if (questionDTO == null)
            {
                return;
            }

            OnTextInputQuestionReceived?.Invoke(questionDTO);
        }

        private void HandleQuizFinished(ServerMessage message)
        {
            var quizFinishDTO = JsonSerializer.Deserialize<QuizFinishDTO>(message.PayloadJson);

            if (quizFinishDTO == null || !quizFinishDTO.Success)
            {
                return;
            }

            OnQuizFinished?.Invoke();
        }

        private void HandleChoiseAnswer(ServerMessage message)
        {
            var sendChoiseAnswerResponse = JsonSerializer.Deserialize<SendChoiseAnswerResponse>(message.PayloadJson);

            if (sendChoiseAnswerResponse.Success)
            {
                if (sendChoiseAnswerResponse.IsCorrect)
                {
                    AnswerResultMessage = "Ваш ответ верный!";

                    return;
                }

                AnswerResultMessage = $"Ваш ответ неверный. Правильный ответ: \"{sendChoiseAnswerResponse.CorrectAnswer}\"";
            }
        }

        public void Dispose()
        {
            _timer.Tick -= Timer_Tick;
            _timer.Stop();
        }

        [RelayCommand]
        private async Task Select(int index)
        {
            if (IsAnswerSelected) return;

            IsAnswerSelected = true;

            var sendChoiseAnswerRequest = new SendChoiseAnswerRequest
            {
                UserId = _client.CurrentUserId.Value,
                RoomId = _client.CurrentRoomId.Value,
                AnswerIndex = index
            };

            await _client.SendMessage(MessageType.ChoiseAnswer, sendChoiseAnswerRequest);

            StatusMessage = $"Выбран ответ {index + 1}";
        }
    }

    public class AnswerOption : ObservableObject
    {
        public string Text { get; set; } = string.Empty;
        public int Index { get; set; }
    }
}
