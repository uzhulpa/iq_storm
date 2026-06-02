using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.WPFClient.Services;
using System;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class TextInputQuestionViewModel : ObservableObject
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
        private string _userAnswer;

        [ObservableProperty]
        private string _statusMessage;

        [ObservableProperty]
        private string _answerResultMessage;

        [ObservableProperty]
        private bool _isAnswerSended;

        public Action<MultipleChoiseQuestionDTO>? OnMultipleChoiseQuestionReceived { get; set; }
        public Action<TextInputQuestionDTO>? OnTextInputQuestionReceived { get; set; }
        public Action? OnQuizFinished { get; set; }

        public TextInputQuestionViewModel(TextInputQuestionDTO questionDTO)
        {
            QuestionText = questionDTO.QuestionText;
            ImageBase64 = questionDTO.ImageBase64;

            _initialSeconds = questionDTO.TimeLeft;
            SecondsLeft = questionDTO.TimeLeft;
            TimeDisplay = $"{SecondsLeft / 60}:{SecondsLeft % 60:D2}";
            AnswerResultMessage = string.Empty;

            UserAnswer = string.Empty;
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
            }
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
                        break;

                    case MessageType.TextAnswer:
                        HandleTextAnswer(serverMessage);
                        break;

                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
            }
        }

        public void UpdateQuestion(TextInputQuestionDTO questionDTO)
        {
            QuestionText = questionDTO.QuestionText;
            ImageBase64 = questionDTO.ImageBase64;
            _initialSeconds = questionDTO.TimeLeft;
            SecondsLeft = questionDTO.TimeLeft;
            IsAnswerSended = false;
            StatusMessage = string.Empty;
            AnswerResultMessage = string.Empty;

            UserAnswer = string.Empty;

            _timer.Start();
        }

        private void HandleMultipleChoiseQuestion(ServerMessage message)
        {
            var questionDTO = JsonSerializer.Deserialize<MultipleChoiseQuestionDTO>(message.PayloadJson);

            if (questionDTO == null)
            {
                return;
            }

            OnMultipleChoiseQuestionReceived?.Invoke(questionDTO);
        }

        private void HandleTextInputQuestion(ServerMessage message)
        {
            var questionDTO = JsonSerializer.Deserialize<TextInputQuestionDTO>(message.PayloadJson);

            if (questionDTO != null)
            {
                _timer.Stop();
                UpdateQuestion(questionDTO);
            }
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

        private void HandleTextAnswer(ServerMessage message)
        {
            var sendTextAnswerResponse = JsonSerializer.Deserialize<SendTextAnswerResponse>(message.PayloadJson);

            if (sendTextAnswerResponse.Success)
            {
                if (sendTextAnswerResponse.IsCorrect)
                {
                    AnswerResultMessage = "Ваш ответ верный!";
                    return;
                }

                AnswerResultMessage = $"Ваш ответ неверный. Правильный ответ: \"{sendTextAnswerResponse.CorrectAnswer}\"";
            }
        }

        public void Dispose()
        {
            _timer.Tick -= Timer_Tick;
            _timer.Stop();
        }

        [RelayCommand]
        private async Task Answer()
        {
            if (IsAnswerSended) return;

            IsAnswerSended = true;

            var sendTextAnswerRequest = new SendTextAnswerRequest
            {
                UserId = _client.CurrentUserId.Value,
                RoomId = _client.CurrentRoomId.Value,
                UserAnswer = this.UserAnswer.Trim()
            };

            _client.SendMessage(MessageType.TextAnswer, sendTextAnswerRequest);

            StatusMessage = $"Отправлен ответ \"{this.UserAnswer.Trim()}\"";
        }
    }
}
