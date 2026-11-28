using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab2DOTA2
{
    public interface IMenuCommand
    {
        string GetInfo();
        void Action();
    }

    internal static class CommandInputHelper
    {
        public static PlayerEntity FindPlayerByIdOrName(IAccountService accountService, string prompt)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(input))
                throw new ArgumentException("Введіть ID або ім'я гравця!");

            var players = accountService.ReadAccounts();

            int id;
            if (int.TryParse(input, out id))
            {
                var byId = players.FirstOrDefault(p => p.Id == id);
                if (byId != null)
                    return byId;
            }

            var byName = players.FirstOrDefault(p =>
                string.Equals(p.UserName, input, StringComparison.OrdinalIgnoreCase));

            if (byName != null)
                return byName;

            throw new KeyNotFoundException(string.Format("Гравця '{0}' не знайдено.", input));
        }

        public static void PrintGamesList(List<GameEntity> games, List<PlayerEntity> players)
        {
            if (games.Count == 0)
            {
                Console.WriteLine("Ігор немає.");
                return;
            }

            foreach (var g in games)
            {
                var player = players.Find(p => p.Id == g.PlayerId);
                var opponent = g.OpponentId.HasValue ? players.Find(p => p.Id == g.OpponentId.Value) : null;
                string playerName = player != null ? player.UserName : string.Format("Id={0}", g.PlayerId);
                string opponentName = opponent != null ? opponent.UserName : (g.OpponentId.HasValue ? string.Format("Id={0}", g.OpponentId.Value) : "-");
                string resultText = g.IsWin ? "Перемога" : "Поразка";
                string sign = g.RatingDelta > 0 ? "+" : "";

                Console.WriteLine(
                    "GameId: {0} | Гравець: {1} | Суперник: {2} | Тип: {3} | {4} | Зміна MMR: {5}{6} | Час: {7:HH:mm:ss}",
                    g.Id, playerName, opponentName, g.GameType, resultText, sign, g.RatingDelta, g.PlayedAt);
            }
        }
    }

    // 1. Відображення гравців з бази даних
    public class ViewAllPlayersCommand : IMenuCommand
    {
        private readonly IAccountService _accountService;

        public ViewAllPlayersCommand(IAccountService accountService)
        {
            if (accountService == null)
                throw new ArgumentNullException(nameof(accountService));
            _accountService = accountService;
        }

        public string GetInfo()
        {
            return "View all players";
        }

        public void Action()
        {
            var players = _accountService.ReadAccounts();
            Console.WriteLine("--- Список гравців ---");
            if (players.Count == 0)
            {
                Console.WriteLine("Гравців немає.");
                return;
            }

            foreach (var p in players)
            {
                Console.WriteLine(
                    "Id: {0} | Гравець: {1} | Тип: {2} | MMR: {3} | Стрік: {4}",
                    p.Id, p.UserName, p.AccountType, p.CurrentRating, p.ConsecutiveWins);
            }
        }
    }

    // 2. Додавання нового гравця (з вказанням типу аккаунту)
    public class AddPlayerCommand : IMenuCommand
    {
        private readonly IAccountService _accountService;

        public AddPlayerCommand(IAccountService accountService)
        {
            if (accountService == null)
                throw new ArgumentNullException(nameof(accountService));
            _accountService = accountService;
        }

        public string GetInfo()
        {
            return "Add new player";
        }

        public void Action()
        {
            Console.Write("Введіть ім'я гравця: ");
            string userName = (Console.ReadLine() ?? string.Empty).Trim();

            Console.WriteLine("Оберіть тип аккаунту:");
            Console.WriteLine("1 - {0} (втрата 40 MMR за поразку)", nameof(StandardAccount));
            Console.WriteLine("2 - {0} (втрата 20 MMR за поразку)", nameof(HalfLossAccount));
            Console.WriteLine("3 - {0} (+25 MMR за стрік від 2 перемог)", nameof(StreakBonusAccount));
            Console.Write("Ваш вибір: ");
            string typeChoice = (Console.ReadLine() ?? string.Empty).Trim();

            string accountType;
            switch (typeChoice)
            {
                case "1":
                    accountType = nameof(StandardAccount);
                    break;
                case "2":
                    accountType = nameof(HalfLossAccount);
                    break;
                case "3":
                    accountType = nameof(StreakBonusAccount);
                    break;
                default:
                    throw new ArgumentException("Невірний тип аккаунту!");
            }

            Console.Write("Введіть початковий рейтинг (за замовчуванням 1000): ");
            string ratingInput = (Console.ReadLine() ?? string.Empty).Trim();
            int initialRating = 1000;
            if (!string.IsNullOrEmpty(ratingInput))
            {
                if (!int.TryParse(ratingInput, out initialRating))
                    throw new ArgumentException("Рейтинг має бути цілим числом!");
            }

            var created = _accountService.CreateAccount(userName, accountType, initialRating);
            Console.WriteLine(
                "Створено гравця: Id={0}, Ім'я={1}, Тип={2}, MMR={3}",
                created.Id, created.UserName, created.AccountType, created.CurrentRating);
        }
    }

    // 3. Виведення статистики конкретного гравця
    public class ViewPlayerStatsCommand : IMenuCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public ViewPlayerStatsCommand(IAccountService accountService, IGameService gameService)
        {
            if (accountService == null)
                throw new ArgumentNullException(nameof(accountService));
            if (gameService == null)
                throw new ArgumentNullException(nameof(gameService));

            _accountService = accountService;
            _gameService = gameService;
        }

        public string GetInfo()
        {
            return "View player stats";
        }

        public void Action()
        {
            var player = CommandInputHelper.FindPlayerByIdOrName(_accountService, "Введіть ID або ім'я гравця: ");
            var playerGames = _gameService.ReadPlayerGamesByPlayerId(player.Id);
            int wins = playerGames.Count(g => g.IsWin);
            int losses = playerGames.Count(g => !g.IsWin);

            Console.WriteLine("=== Статистика гравця ===");
            Console.WriteLine("Id: {0}", player.Id);
            Console.WriteLine("Гравець: {0}", player.UserName);
            Console.WriteLine("Тип аккаунту: {0}", player.AccountType);
            Console.WriteLine("Поточний MMR: {0}", player.CurrentRating);
            Console.WriteLine("Серія перемог (стрік): {0}", player.ConsecutiveWins);
            Console.WriteLine("Зіграно ігор: {0} (Перемог: {1}, Поразок: {2})", playerGames.Count, wins, losses);
        }
    }

    // 4. Зіграти в гру (передача гравців, типу гри, рейтингу)
    public class PlayGameCommand : IMenuCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public PlayGameCommand(IAccountService accountService, IGameService gameService)
        {
            if (accountService == null)
                throw new ArgumentNullException(nameof(accountService));
            if (gameService == null)
                throw new ArgumentNullException(nameof(gameService));

            _accountService = accountService;
            _gameService = gameService;
        }

        public string GetInfo()
        {
            return "Play game";
        }

        public void Action()
        {
            var winner = CommandInputHelper.FindPlayerByIdOrName(_accountService, "Введіть ID або ім'я переможця: ");
            var loser = CommandInputHelper.FindPlayerByIdOrName(_accountService, "Введіть ID або ім'я програвшого: ");

            if (winner.Id == loser.Id)
                throw new ArgumentException("Переможець і програвший мають бути різними гравцями!");

            Console.WriteLine("Оберіть тип гри:");
            Console.WriteLine("1 - StandardGame (звичайна рейтингова гра)");
            Console.WriteLine("2 - TrainingGame (тренувальна гра, 0 MMR)");
            Console.WriteLine("3 - SinglePlayerRatingGame (особлива гра на рейтинг)");
            Console.Write("Ваш вибір: ");
            string gameChoice = (Console.ReadLine() ?? string.Empty).Trim();

            BaseGame game;
            if (gameChoice == "2")
            {
                game = GameFactory.CreateTrainingGame();
            }
            else if (gameChoice == "1" || gameChoice == "3")
            {
                Console.Write("Введіть рейтинг гри (наприклад, 25): ");
                int rating;
                if (!int.TryParse(Console.ReadLine(), out rating) || rating < 0)
                    throw new ArgumentException("Рейтинг гри має бути невід'ємним цілим числом!");

                game = gameChoice == "1"
                    ? GameFactory.CreateStandardGame(rating)
                    : GameFactory.CreateSinglePlayerGame(rating);
            }
            else
            {
                throw new ArgumentException("Невірний тип гри!");
            }

            _gameService.CreateGame(winner.Id, loser.Id, game);
            Console.WriteLine("Гру успішно проведено та збережено в базі даних!");
        }
    }

    // 5. Вивід списку ігор конкретного гравця
    public class ViewPlayerGamesCommand : IMenuCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public ViewPlayerGamesCommand(IAccountService accountService, IGameService gameService)
        {
            if (accountService == null)
                throw new ArgumentNullException(nameof(accountService));
            if (gameService == null)
                throw new ArgumentNullException(nameof(gameService));

            _accountService = accountService;
            _gameService = gameService;
        }

        public string GetInfo()
        {
            return "View player games";
        }

        public void Action()
        {
            var player = CommandInputHelper.FindPlayerByIdOrName(_accountService, "Введіть ID або ім'я гравця: ");
            var games = _gameService.ReadPlayerGamesByPlayerId(player.Id);
            var players = _accountService.ReadAccounts();

            Console.WriteLine("=== Історія ігор гравця: {0} (Id={1}) ===", player.UserName, player.Id);
            CommandInputHelper.PrintGamesList(games, players);
        }
    }

    // 6. Вивід всіх ігор
    public class ViewAllGamesCommand : IMenuCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public ViewAllGamesCommand(IAccountService accountService, IGameService gameService)
        {
            if (accountService == null)
                throw new ArgumentNullException(nameof(accountService));
            if (gameService == null)
                throw new ArgumentNullException(nameof(gameService));

            _accountService = accountService;
            _gameService = gameService;
        }

        public string GetInfo()
        {
            return "View all games";
        }

        public void Action()
        {
            var games = _gameService.ReadGames();
            var players = _accountService.ReadAccounts();

            Console.WriteLine("=== Усі ігри в базі даних ===");
            CommandInputHelper.PrintGamesList(games, players);
        }
    }

    // Вихід з програми
    public class ExitCommand : IMenuCommand
    {
        public string GetInfo()
        {
            return "Exit Program";
        }

        public void Action()
        {
            Environment.Exit(0);
        }
    }
}