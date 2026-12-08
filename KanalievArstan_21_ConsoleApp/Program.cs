using System.Net;
using System.Net.Sockets;
using System.Text;

namespace KanalievArstan_21_ConsoleApp
{
    internal class Program
    {
        private static TcpListener _listener;
        private static CancellationTokenSource _cts;
        private static readonly string[] Rooms =
        {
            "1) Ресепшн: тебе выдали пропуск и бейдж",
            "2) Кофе-поинт: бесплатные печеньки, фрукты и кофе",
            "3) Опенспейс: везде сидят разработчики в худи и наушниках",
            "4) Переговорная: тимлид даёт тебе первую задачу в Jira",
            "5) Зона отдыха: пуфики, настолки и PlayStation, но дедлайн сам себя не закроет",
            "6) Твоё рабочее место: выданный MacBook Pro ждёт тебя!"
        };

        /// <summary>
        /// Запускает TCP-сервер и настраивает механизм его остановки
        /// </summary>
        static async Task Main(string[] args)
        {
            _listener = new TcpListener(IPAddress.Any, 8888);

            _listener.Start(); // сервер открывает порт и готов принимать запросы

            _cts = new CancellationTokenSource(); // механизм отмены операций

            Console.WriteLine("Сервер запущен\n" +
                "Нажмите Enter для остановки сервера\n");

            // запуск отдельной фоновой задачи
            _ = Task.Run(() =>
            {
                Console.ReadLine();
                _cts.Cancel();
            });

            try
            {
                // пока не нажали Enter
                while (!_cts.IsCancellationRequested)
                {
                    // ждём нового клиента
                    TcpClient client = await _listener.AcceptTcpClientAsync(_cts.Token);
                    Console.WriteLine($"Подключен: {client.Client.RemoteEndPoint}");

                    // запуск обслуживания подключившегося клиента в отдельной задаче
                    _ = HandleClientAsync(client);
                }
            }

            catch (OperationCanceledException)
            {
                Console.WriteLine("Сервер остановлен.");
            }

            finally
            {
                _listener.Stop();
            }
        }

        /// <summary>
        /// обслуживает одного клиента в изолированном сеансе  
        /// </summary>
        private static async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (NetworkStream stream = client.GetStream()) // двусторонний поток байтов для общения
            {
                byte[] buffer = new byte[1024];

                int currentRoom = 0;

                try
                {
                    string startMsg = $"Добро пожаловать в офис Яндекса!\n{Rooms[currentRoom]}";

                    byte[] startData = Encoding.UTF8.GetBytes(startMsg);

                    await stream.WriteAsync(startData, 0, startData.Length); // отправка клиенту

                    while (true)
                    {
                        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);

                        if (bytesRead == 0) // если клиент закрыл окно или разорвал соединение
                        {
                            Console.WriteLine($"{client.Client.RemoteEndPoint}: отключился.");
                            break;
                        }

                        string command = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim().ToLower();
                        Console.WriteLine($"[{client.Client.RemoteEndPoint}] Команда: {command}");

                        string answer;
                        bool shouldDisconnect = false;

                        switch (command)
                        {
                            case "вперед":
                                if (currentRoom < Rooms.Length - 1)
                                {
                                    currentRoom++;
                                    answer = Rooms[currentRoom];
                                }
                                else answer = "Ты уже на рабочем месте!";
                                break;


                            case "назад":
                                if (currentRoom > 0)
                                {
                                    currentRoom--;
                                    answer = Rooms[currentRoom];
                                }
                                else answer = "Cзади турникет!";
                                break;


                            case "осмотреться":
                                answer = $"Осматриваешься вокруг. {Rooms[currentRoom]}";
                                break;


                            case "выход":
                                answer = "Рабочий день окончен";
                                shouldDisconnect = true;
                                break;


                            default:
                                answer = "Неизвестная команда";
                                break;
                        }

                        byte[] response = Encoding.UTF8.GetBytes(answer);
                        await stream.WriteAsync(response, 0, response.Length);

                        if (shouldDisconnect) // если клиент нажал выход
                        {
                            Console.WriteLine($"{client.Client.RemoteEndPoint}: вышел");
                            break;
                        }
                    }
                }

                catch (IOException ex) // если у клиента вырубили свет или упал интернет
                {
                    Console.WriteLine($"Ошибка связи с {client.Client.RemoteEndPoint}: {ex.Message}");
                }
            }
        }
    }
}