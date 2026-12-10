using System;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;

namespace esp32_comm
{
    class Program
    {
        // Change: No longer using a static string to prevent data corruption/overwriting.
        public static readonly PipeServer pipeServer = new PipeServer();
        private static Esp32SerialClient? _client;

        static async Task Main(string[] args)
        {
            string portName = "/dev/ttyUSB0";
            _client = new Esp32SerialClient(portName);
            using var cts = new CancellationTokenSource();

            try
            {
                await _client.ConnectAsync();
                Console.WriteLine("Connected to ESP32.");

                // Bind the incoming serial data event
                _client._port.DataReceived += DataReceivedHandler;

                // Start the pipe server background task. 
                // When a pipe client sends a command, we relay it straight to the ESP32.
                _ = Task.Run(async () =>
                {
                    await pipeServer.StartListeningAsync(async (message) =>
                    {
                        Console.WriteLine($"\n[Pipe -> ESP32]: {message}");
                        await _client.SendCommandAsync(message);
                    }, cts.Token);
                });

                Console.WriteLine("System Ready! Press ENTER (or type 'exit') to close.");
                Console.WriteLine("------------------------------------------------");

                while (true)
                {
                    string command = Console.ReadLine()!;
                    if (string.Equals(command, "exit", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(command))
                    {
                        break;
                    }

                    // Direct console input fallback to control the ESP32 manually
                    await _client.SendCommandAsync(command);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                // Graceful cleanup
                cts.Cancel();
                _client._port.DataReceived -= DataReceivedHandler;
                _client._port.Close();
                pipeServer.Dispose();
                _client.Dispose();
                Console.WriteLine("Disconnected and shut down cleanly.");
            }
        }

        private static void DataReceivedHandler(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                SerialPort sp = (SerialPort)sender;
                string rawIncomingData = sp.ReadExisting();

                // Print exactly what came in to the local console
                Console.Write(rawIncomingData);

                // Clean up the data: strip out trailing \r or \n carriage returns
                string cleanedData = rawIncomingData.Trim('\r', '\n');

                // Only send down the pipe if there is actual content left
                if (!string.IsNullOrEmpty(cleanedData))
                {
                    Task.Run(async () => await pipeServer.SendMessageAsync(cleanedData));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[Serial Event Error]: {ex.Message}");
            }
        }

    }
}
