using System.Net;
using System.Net.Sockets;
using System.Text;


CancellationTokenSource cts = new();
byte[] frame = { 0x10, 0x02, 0x00, 0xFF, 0xE5, 0x64 };
using var sock = new UdpClient();

Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

for (int i = 0; i < 6; i++)
{
    if (cts.IsCancellationRequested)
        break;
    
    Console.WriteLine($"Попытка запроса {i}");
    sock.EnableBroadcast = true;

    await sock.SendAsync(frame, new IPEndPoint(IPAddress.Broadcast, 11000));

    using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
    attemptCts.CancelAfter(TimeSpan.FromMilliseconds(5000));

    try
    {
        UdpReceiveResult res = await sock.ReceiveAsync(attemptCts.Token);
        if (res.Buffer.Length >= 5)
        {
            Console.WriteLine($"Получен ответ от {res.RemoteEndPoint}");
            string text = Encoding.UTF8.GetString(res.Buffer[3..(res.Buffer.Length - 2)]);
            Console.WriteLine($"Текст: {text}");
            break;
        }
    }
    catch (OperationCanceledException) when (!cts.IsCancellationRequested)
    {
        Console.WriteLine("Ответа нет (тайм-аут)");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Прервано пользователем");
        break;
    }
    catch (SocketException ex)
    {
        Console.WriteLine("Ошибка запроса");
        break;
    }
}
Console.WriteLine("Нажмите любую клавишу для завершения...");
Console.ReadKey(intercept: true);