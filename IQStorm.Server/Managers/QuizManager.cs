using IQStorm.Server.Services;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Models;

namespace IQStorm.Server.Managers
{
    public class QuizManager
    {
        private static readonly List<QuizGame> _quizGames = new();
        private static readonly object _locker = new();

        public static Guid? CreateQuizGame(int numberOfQuestions)
        {
            var quizGame = new QuizGame
            {
                QuizGameId = Guid.NewGuid(),
                Questions = GetQuestions(numberOfQuestions),
                CurrentQuestionIndex = -1,
            };

            lock (_locker)
            {
                _quizGames.Add(quizGame);
            }

            return quizGame.QuizGameId;
        }

        public static int GetNumberOfQuestions()
        {
            var questions = DataStorageService.LoadQuestions();

            return questions.Count;
        }

        public static List<Question> GetQuestions(int quantity)
        {
            var questions = DataStorageService.LoadQuestions();

            if (questions == null || questions.Count == 0)
            {
                Logger.Log("Список вопросов пуст или не загружен", LogType.Warning);
                return new List<Question>();
            }

            if (quantity > questions.Count)
            {
                Logger.Log($"Запрошено {quantity} вопросов, но доступно только {questions.Count}", LogType.Info);
                quantity = questions.Count;
            }

            // Перемешивание вопросов с использованием алгоритма Фишера-Йетса
            var rng = new Random();
            var shuffledQuestions = questions.ToList();

            for (int i = shuffledQuestions.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = shuffledQuestions[i];
                shuffledQuestions[i] = shuffledQuestions[j];
                shuffledQuestions[j] = temp;
            }

            return shuffledQuestions.Take(quantity).ToList();
        }

        public static QuizGame? GetQuizGameByQuizGameId(Guid quizGameId)
        {
            foreach (var quizGame in _quizGames)
            {
                if (quizGame.QuizGameId == quizGameId)
                {
                    return quizGame;
                }
            }

            return null;
        }

        public static Question? GetNextQuestion(Guid quizGameId, out string error)
        {
            error = string.Empty;
            var quizGame = GetQuizGameByQuizGameId(quizGameId);

            if (quizGame == null)
            {
                error = "Не найден квиз";
                return null;
            }

            if (quizGame.IsFinished)
            {
                error = "Квиз завершен";
                return null;
            }

            quizGame.CurrentQuestionIndex++;
            return quizGame.Questions[quizGame.CurrentQuestionIndex];
        }

        public static Question? PeekNextQuestion(Guid quizGameId, out string error)
        {
            error = string.Empty;
            var quizGame = GetQuizGameByQuizGameId(quizGameId);

            if (quizGame == null)
            {
                error = "Не найден квиз";
                return null;
            }

            if (quizGame.IsFinished)
            {
                error = "Квиз завершен";
                return null;
            }

            // Не увеличиваем индекс, только смотрим следующий вопрос
            return quizGame.Questions[quizGame.CurrentQuestionIndex + 1];
        }

        public static bool MoveToNextQuestion(Guid quizGameId)
        {
            var quizGame = GetQuizGameByQuizGameId(quizGameId);
            if (quizGame == null) return false;

            quizGame.CurrentQuestionIndex++;
            return true;
        }

        public static bool ProcessChoiseAnswer(Guid quizGameId, Guid userId, int answerIndex, out bool isCorrect, out string correctAnswer, out string error)
        {
            isCorrect = false;
            correctAnswer = string.Empty;
            error = string.Empty;

            var quizGame = GetQuizGameByQuizGameId(quizGameId);
            if (quizGame == null)
            {
                error = "Квиз не найден";
                return false;
            }

            if (quizGame.CurrentQuestionIndex < 0 || quizGame.CurrentQuestionIndex >= quizGame.Questions.Count)
            {
                error = "Нет активного вопроса";
                return false;
            }

            var currentQuestion = quizGame.Questions[quizGame.CurrentQuestionIndex];
            if (currentQuestion.Type != QuestionType.MultipleChoice)
            {
                error = "Текущий вопрос не поддерживает выбор ответа";
                return false;
            }

            var mcQuestion = currentQuestion as MultipleChoiseQuestion;
            if (answerIndex < 0 || answerIndex >= mcQuestion.AnswerOptions.Count)
            {
                error = "Некорректный индекс ответа";
                return false;
            }

            // Проверяем правильность ответа
            isCorrect = answerIndex == mcQuestion.CorrectAnswerIndex;
            correctAnswer = mcQuestion.AnswerOptions[mcQuestion.CorrectAnswerIndex];

            // Сохраняем ответ пользователя
            if (!quizGame.Answers.ContainsKey(userId))
            {
                quizGame.Answers[userId] = new List<PlayerAnswer>();
            }

            quizGame.Answers[userId].Add(new PlayerAnswer
            {
                QuestionId = currentQuestion.QuestionId,
                Answer = answerIndex,
                IsCorrect = isCorrect
            });

            return true;
        }

        public static bool ProcessTextAnswer(Guid quizGameId, Guid userId, string userAnswer, out bool isCorrect, out string correctAnswer, out string error)
        {
            isCorrect = false;
            correctAnswer = string.Empty;
            error = string.Empty;

            var quizGame = GetQuizGameByQuizGameId(quizGameId);
            if (quizGame == null)
            {
                error = "Квиз не найден";
                return false;
            }

            if (quizGame.CurrentQuestionIndex < 0 || quizGame.CurrentQuestionIndex >= quizGame.Questions.Count)
            {
                error = "Нет активного вопроса";
                return false;
            }

            var currentQuestion = quizGame.Questions[quizGame.CurrentQuestionIndex];
            if (currentQuestion.Type != QuestionType.TextInput)
            {
                error = "Текущий вопрос не поддерживает ввод ответа";
                return false;
            }

            var mcQuestion = currentQuestion as TextInputQuestion;
            if (string.IsNullOrEmpty(userAnswer))
            {
                error = "Ответ пуст";
                return false;
            }

            // Проверяем правильность ответа
            isCorrect = userAnswer.ToLower().Trim() == mcQuestion.CorrectAnswer.ToLower();
            correctAnswer = mcQuestion.CorrectAnswer;

            // Сохраняем ответ пользователя
            if (!quizGame.Answers.ContainsKey(userId))
            {
                quizGame.Answers[userId] = new List<PlayerAnswer>();
            }

            quizGame.Answers[userId].Add(new PlayerAnswer
            {
                QuestionId = currentQuestion.QuestionId,
                Answer = userAnswer,
                IsCorrect = isCorrect
            });

            return true;
        }

        public static int CalculateUserScore(Guid quizGameId, Guid userId)
        {
            var quizGame = GetQuizGameByQuizGameId(quizGameId);
            if (quizGame == null || !quizGame.Answers.ContainsKey(userId))
                return 0;

            return quizGame.Answers[userId].Count(a => a.IsCorrect);
        }
    }
}
