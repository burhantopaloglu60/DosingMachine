using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;

namespace esp32_Client
{
    public class PipeClient : IDisposable
    {
        private readonly NamedPipeClientStream _pipeClient;
        private StreamReader? _reader;
        private StreamWriter? _writer;

        public PipeClient(string pipeName = "esp32_pipe")
        {
            _pipeClient = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        }

        public async Task ConnectAsync(CancellationToken ct = default)
        {
            await _pipeClient.ConnectAsync(ct);
            _writer = new StreamWriter(_pipeClient) { AutoFlush = true };
            _reader = new StreamReader(_pipeClient);
        }

        public async Task SendCommandAsync(string command)
        {
            if (_pipeClient.IsConnected && _writer != null)
            {
                await _writer.WriteLineAsync(command);
            }
        }

        public async Task<string?> ReadResponseAsync(CancellationToken ct = default)
        {
            if (_pipeClient.IsConnected && _reader != null)
            {
                return await _reader.ReadLineAsync(ct);
            }
            return null;
        }

        public void Dispose()
        {
            _writer?.Dispose();
            _reader?.Dispose();
            _pipeClient.Dispose();
        }
    }
}
