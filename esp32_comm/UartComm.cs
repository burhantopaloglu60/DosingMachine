using System.IO.Ports;
using System.IO.Pipes;

namespace esp32_comm;


public sealed class Esp32SerialClient : IDisposable
{
    public readonly SerialPort _port;

    public Esp32SerialClient(string portName = "/dev/ttyUSB0", int baudRate = 115200)
    {
        _port = new SerialPort(portName, baudRate)
        {
            NewLine = "\n",
            ReadTimeout = 2000,
            WriteTimeout = 1000,
            // Keep DTR and RTS equal so the ESP32 auto-reset circuit does not hold EN low.
            // Use (false, false) for CP2102/CH340 boards; use (true, true) for native USB ESP32-S3/C3.
            DtrEnable = false,
            RtsEnable = false
        };
    }

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        _port.Open();

        // Opening /dev/ttyUSB0 on Linux briefly pulses DTR/RTS and resets the ESP32.
        // Wait for the ROM bootloader to finish, then discard boot log text.
        await Task.Delay(2000, ct);
        _port.DiscardInBuffer();
        _port.DiscardOutBuffer();
    }

    public Task SendCommandAsync(string command, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            _port.DiscardInBuffer();
            _port.WriteLine(command);

            // return _port.ReadLine().TrimEnd('\r'); // Line 77
            
        }, ct);
    }

    public void Dispose()
    {
        if (_port.IsOpen)
            _port.Close();
        _port.Dispose();
    }
}