using System.Dynamic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Intrinsics.Arm;
using System.Text;


CancellationTokenSource cts = new();


Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

static async Task Server(CancellationToken token, string ServerMessage)
    {
        using var udpClient = new UdpClient(11000);
        try
        {
            while (!token.IsCancellationRequested)
            {
                Console.WriteLine($"Ожидание запроса");
                UdpReceiveResult result = await udpClient.ReceiveAsync(token);
                Console.WriteLine($"Получен запрос от {result.RemoteEndPoint}");
                if (result.Buffer.Length < 6)
                {
                    Console.WriteLine("Слишком короткий пакет");
                    continue;
                }
                if (result.Buffer[0] != 0x10) 
                {
                    Console.WriteLine($"Чужой пакет. Ждем слкдующий");
                    continue; 
                }
                if (result.Buffer[1] != 0x02)
                {
                    Console.WriteLine($"Команда не поддерживается. Отказ операции");
                    continue;
                }
                ushort receivedCrc = (ushort)(
                    (result.Buffer[result.Buffer.Length - 1] << 8) |
                    result.Buffer[result.Buffer.Length - 2]);
                if (receivedCrc != 
                    CRC(new List<byte>(result.Buffer[0..(result.Buffer.Length - 2)])))
                {
                    Console.WriteLine($"Ошибка четности");
                    continue;
                }
                if (((ushort)(result.Buffer[2] << 8) | result.Buffer[3]) != 0x00FF)
                {
                    Console.WriteLine($"Регистр не найден");
                    continue;
                }
                await Sender(ServerMessage, udpClient, result.RemoteEndPoint);
                Console.WriteLine($"Отправлено сообщени {ServerMessage}");

            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Приём остановлен по таймауту или запросу.");
        }
    }
static ushort CRC(List<byte> data)
    {
        ushort crc = 0xFFFF;

        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
            {
                crc = (crc & 1) == 1
                    ? (ushort)((crc >> 1) ^ 0xA001)
                    : (ushort)(crc >> 1);
            }
        }
        return crc;
    }

static async Task Sender(string msg, UdpClient UClient, IPEndPoint endPoint)
{
        var newFrame = new List<byte>(Encoding.UTF8.GetBytes(msg));
        newFrame.Insert(0, (byte)newFrame.Count);
        newFrame.Insert(0, 0x02);
        newFrame.Insert(0, 0x10);
        var crc = CRC(newFrame);
        newFrame.Add((byte)(crc & 0xFF));
        newFrame.Add((byte)((crc >> 8) & 0xFF));
        await UClient.SendAsync(newFrame.ToArray(), newFrame.Count, endPoint);
}

string Message = AppContext.BaseDirectory;
await Server(cts.Token, Message);
Console.WriteLine("Нажмите любую клавишу для завершения...");
Console.ReadKey(intercept: true);