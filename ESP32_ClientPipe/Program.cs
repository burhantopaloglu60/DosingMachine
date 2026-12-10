
namespace esp32_Client
{
    class Program
    {
        static async Task Main(string[] args)
        {
            using var cts = new CancellationTokenSource();
            var pipeClient = new PipeClient();

            Console.WriteLine("Connecting to ESP32 Pipe Server...");
            await pipeClient.ConnectAsync(cts.Token);
            Console.WriteLine("Connected!");

            //Start a dedicated background task to continuously listen and print incoming data
            _ = Task.Run(async () =>
            {
                try
                {
                    while (!cts.Token.IsCancellationRequested)
                    {
                        string? response = await pipeClient.ReadResponseAsync(cts.Token);
                        if (response == null) break; // Server disconnected

                        // Print telemetry smoothly without interrupting the input line layout
                        Console.WriteLine($"\n{response}");
                        Console.Write("Enter a command: ");
                    }
                }
                catch (Exception) { /* Handle closing */ }
            });

            // The main thread now ONLY handles sending input commands
            while (true)
            {
                Console.Write("Enter a command: ");
                string command = Console.ReadLine()!;

                if (string.Equals(command, "exit", StringComparison.OrdinalIgnoreCase))
                    break;

                if (string.IsNullOrWhiteSpace(command))
                    continue;

                string cleanedCommand = command.Trim('\r', '\n');
                await pipeClient.SendCommandAsync(cleanedCommand);
            }

            cts.Cancel();
            pipeClient.Dispose();
        }

    }
}