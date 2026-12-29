using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RaceTech.Tests
{
    public sealed class LocalSmtpServer : IDisposable
    {
        private readonly TcpListener _listener;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly List<string> _messages = new List<string>();
        private readonly Task _loop;

        public LocalSmtpServer()
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _loop = Task.Run(AcceptLoopAsync);
        }

        public int Port { get; }

        public IReadOnlyList<string> Messages
        {
            get
            {
                lock (_messages)
                {
                    return _messages.ToArray();
                }
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            _listener.Stop();
            try { _loop.Wait(1000); } catch (AggregateException) { }
            _cts.Dispose();
        }

        private async Task AcceptLoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    return;
                }

                _ = Task.Run(() => HandleClientAsync(client));
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true))
            using (var writer = new StreamWriter(stream, Encoding.ASCII, 1024, true) { NewLine = "\r\n", AutoFlush = true })
            {
                await writer.WriteLineAsync("220 localhost RaceTech test SMTP").ConfigureAwait(false);
                var data = new StringBuilder();
                var inData = false;
                while (!_cts.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (line == null)
                    {
                        return;
                    }

                    if (inData)
                    {
                        if (line == ".")
                        {
                            lock (_messages)
                            {
                                _messages.Add(data.ToString());
                            }

                            inData = false;
                            await writer.WriteLineAsync("250 OK").ConfigureAwait(false);
                            continue;
                        }

                        data.AppendLine(line);
                        continue;
                    }

                    if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase)
                        || line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("250-localhost").ConfigureAwait(false);
                        await writer.WriteLineAsync("250 OK").ConfigureAwait(false);
                    }
                    else if (line.StartsWith("MAIL", StringComparison.OrdinalIgnoreCase)
                        || line.StartsWith("RCPT", StringComparison.OrdinalIgnoreCase)
                        || line.StartsWith("RSET", StringComparison.OrdinalIgnoreCase)
                        || line.StartsWith("NOOP", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("250 OK").ConfigureAwait(false);
                    }
                    else if (line.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
                    {
                        data.Clear();
                        inData = true;
                        await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>").ConfigureAwait(false);
                    }
                    else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("221 Bye").ConfigureAwait(false);
                        return;
                    }
                    else
                    {
                        await writer.WriteLineAsync("250 OK").ConfigureAwait(false);
                    }
                }
            }
        }
    }
}
