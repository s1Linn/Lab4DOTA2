using System;
using System.Collections.Generic;
using System.ComponentModel.Design;

namespace Lab2DOTA2
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== ЛАБОРАТОРНА РОБОТА 4 (DOTA2) ===");

            var context = new AppDbContext();
            IPlayerRepository playerRepository = new PlayerRepository(context);
            IGameRepository gameRepository = new GameRepository(context);

            IAccountService accountService = new AccountService(playerRepository);
            IGameService gameService = new GameService(playerRepository, gameRepository);

            List<IMenuCommand> commands = new List<IMenuCommand>
            {
                new ViewAllPlayersCommand(accountService),
                new AddPlayerCommand(accountService),
                new ViewPlayerStatsCommand(accountService, gameService),
                new PlayGameCommand(accountService, gameService),
                new ViewPlayerGamesCommand(accountService, gameService),
                new ViewAllGamesCommand(accountService, gameService),
                new ExitCommand()
            };

            while (true)
            {
                Console.WriteLine();
                for (int i = 0; i < commands.Count; i++)
                {
                    Console.WriteLine($"{i + 1}. {commands[i].GetInfo()}");
                }

                Console.Write("Enter your choice: ");
                string input = Console.ReadLine();

                if (int.TryParse(input, out int choice) && choice > 0 && choice <= commands.Count)
                {
                    try
                    {
                        commands[choice - 1].Action();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Помилка: {ex.Message}");
                    }
                }
                else
                {
                    Console.WriteLine("Невірний вибір. Спробуйте ще раз.");
                }
            }
        }
    }
}
