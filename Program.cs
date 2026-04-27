using System.Net;
using System.Net.Sockets;
using System.Text;

namespace UDP_Server;

internal class Program
{
    static readonly int _PORT = 5001;

    static UdpClient _server = new UdpClient(_PORT); 

    static string[] _commands = { "JOIN", "GUESS", "LIST" ,"EXIT" };
    static readonly int MIN_VALUE = 1;
    static readonly int MAX_VALUE = 101;
    static Random _random = new Random();
    static Dictionary<string, ClientState> _clients = new Dictionary<string, ClientState>();

    static void Main(string[] args)
    {
        Console.WriteLine($"Server has been started on PORT {_PORT}!");
        while (true)
        {
            IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, 0);
            byte[] data = _server.Receive(ref endPoint);
            string command = Encoding.UTF8.GetString(data).Trim(); 
            string key = endPoint.ToString();
            Console.WriteLine($"[{key}] {command}");

            MessageHandler(key, endPoint, command);
        }
    }

    static void MessageHandler(string key, IPEndPoint endPoint, string command)
    {
        if (command.StartsWith(_commands[0]))//приєднання клієнта JOIN: Alex
        {
            string name = command.Substring(_commands[0].Length + 1);
            if (_clients.ContainsKey(key))
            {
                //byte[] respons1 = Encoding.UTF8.GetBytes("You are already registered");
                //_server.Send(respons1, respons1.Length, endPoint);
                Send(endPoint, "INFO: Ви вже зареєстровані!");
                return;
            }
            ClientState client = new ClientState()
            {
                EndPoint = endPoint,
                Name = name,
                SecretNumber = _random.Next(MIN_VALUE, MAX_VALUE),
                Attempts = 0

            };
            _clients[key] = client;
            Send(endPoint, $"WELCOME:{name}|Я загадав число від 1 до 100. Вгадуй!");
            return;
        }
        if (!_clients.ContainsKey(key))
        {
            Send(endPoint, "ERROR:Спочатку відправ ім'я");
            return;
        }
        var client2 = _clients[key];
        if (command.StartsWith("GUESS:"))
        {
            if (!int.TryParse(command.Substring(6), out int guess))
            {
                Send(endPoint, "ERROR:Введи число!");
                return;
            }

            client2.Attempts++;

            if (client2.Attempts == 10)
            {
                Send(endPoint, $"LOSE:Ви програли! Максимальна кількість спроб вичерпана: {client2.Attempts} спроб! Число було: {client2.SecretNumber}");
                client2.SecretNumber = new Random().Next(1, 101);
                client2.Attempts = 0;
                Console.WriteLine($"  >> {client2.Name} програв! Спроби вичерпано: {client2.Attempts}! Нове число: {client2.SecretNumber}");

            }
            else if (guess < client2.SecretNumber)
                Send(endPoint, $"HINT:БІЛЬШЕ| {client2.Attempts}");
            else if (guess > client2.SecretNumber)
                Send(endPoint, $"HINT:МЕНШЕ| {client2.Attempts}");
            else
            {
                Send(endPoint, $"WIN:Вгадав за {client2.Attempts} спроб!");
                // Нова гра для цього клієнта
                client2.SecretNumber = new Random().Next(1, 101);
                client2.Attempts = 0;
                Console.WriteLine($"  >> {client2.Name} вгадав! Нове число: {client2.SecretNumber}");
            }
            return;

        }
        if (command.StartsWith("LIST"))
        {
            string list = string.Join(",", _clients.Values.Select(c => c.Name));
            Send(endPoint, $"LIST:{list}");
            return;

        }
        if (command.StartsWith("EXIT"))
        {
            Console.WriteLine($"  >> {client2.Name} відключився.");
            _clients.Remove(key);
            Send(endPoint, "BYE:До побачення!\n");
            return;

        }
        Send(endPoint, "ERROR:Невідома команда");
        }

        static void Send(IPEndPoint ep, string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            _server.Send(data, data.Length, ep);
        }
    }

