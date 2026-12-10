using System.IO.Pipes;

namespace esp32_comm
{
    public class PipeServer : IDisposable
    {
        private readonly NamedPipeServerStream _pipeServer;
        private StreamReader? _reader;
        private StreamWriter? _writer;
        private CancellationTokenSource? _cts;

        public PipeServer(string pipeName = "esp32_pipe")
        {
            // PipeDirection.InOut allows both reading and writing
            // PipeOptions.Asynchronous is critical for non-blocking Linux/Windows handling
            _pipeServer = new NamedPipeServerStream(
                pipeName,
                PipeDirection.InOut,
                maxNumberOfServerInstances: 1,
                transmissionMode: PipeTransmissionMode.Byte,
                options: PipeOptions.Asynchronous
            );
        }

        public async Task StartListeningAsync(Action<string> onMessageReceived, CancellationToken ct = default)
        {
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            
            Console.WriteLine("[Server] Waiting for client connection...");
            await _pipeServer.WaitForConnectionAsync(_cts.Token);
            Console.WriteLine("[Server] Client connected!");

            // Initialize streams once connected
            _reader = new StreamReader(_pipeServer);
            _writer = new StreamWriter(_pipeServer) { AutoFlush = true };

            // Start a background loop to continuously read incoming data from the client
            _ = Task.Run(() => ReadLoopAsync(onMessageReceived, _cts.Token));
        }

        private async Task ReadLoopAsync(Action<string> onMessageReceived, CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested && _pipeServer.IsConnected)
                {
                    string? line = await _reader!.ReadLineAsync(ct);
                    if (line == null) break; // Client disconnected

                    onMessageReceived(line);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is ObjectDisposedException)
            {
                // Normal shutdown
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Server Error] {ex.Message}");
            }
            finally
            {
                Console.WriteLine("[Server] Client disconnected.");
            }
        }

        public async Task SendMessageAsync(string message)
        {
            if (_pipeServer.IsConnected && _writer != null)
            {
                await _writer.WriteLineAsync(message);
            }
        }

         public void Dispose()
        {
            _cts?.Cancel();
            _reader?.Dispose();
            _writer?.Dispose();
            _pipeServer.Dispose();
        }
    }
}