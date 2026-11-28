using System.Net;
using System.Net.Sockets;
using System.Text;

// ============================================================
// EJERCICIO C - MÉTODO DE CRISTIAN
// Un servidor tiene la hora correcta. Un cliente con el reloj
// atrasado le pregunta y corrige su reloj con lo que tarda
// el mensaje en ir y volver.
// ============================================================

class ServidorHora
{
    private readonly TcpListener _listener;
    private readonly int[] _esperas;  // simula una red más o menos lenta
    private int _intento;

    public ServidorHora(int puerto, int[] esperas)
    {
        _listener = new TcpListener(IPAddress.Loopback, puerto);
        _esperas = esperas;
    }

    public void Iniciar()
    {
        _listener.Start();
        Console.WriteLine("[SERVIDOR] listo en el puerto 7000 (mi reloj es el correcto)");
    }

    public void Detener() => _listener.Stop();

    public async Task AtenderAsync(int cantidad)
    {
        for (int n = 0; n < cantidad; n++)
        {
            using TcpClient cliente = await _listener.AcceptTcpClientAsync();
            using NetworkStream stream = cliente.GetStream();
            using var lector = new StreamReader(stream, Encoding.UTF8);
            using var escritor = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            await lector.ReadLineAsync();  // el cliente pregunta "HORA?"

            int espera = _esperas[_intento % _esperas.Length];
            _intento++;
            Console.WriteLine($"[SERVIDOR] me preguntan la hora (tardo {espera} ms en contestar)");

            await Task.Delay(espera);
            DateTime ahora = DateTime.UtcNow;
            Console.WriteLine($"[SERVIDOR] contesto: {ahora:HH:mm:ss.fffffff}");
            await escritor.WriteLineAsync(ahora.Ticks.ToString());
        }
    }
}

class ClienteHora
{
    private TimeSpan _desfase;

    public ClienteHora(TimeSpan desfase) => _desfase = desfase;

    public DateTime Reloj => DateTime.UtcNow + _desfase;

    public async Task<(long t1, long t2, long t3, DateTime estimado)> PreguntarAsync()
    {
        long t1 = Reloj.Ticks;                       // anoto antes de enviar
        using var cliente = new TcpClient();
        await cliente.ConnectAsync(IPAddress.Loopback, 7000);
        using NetworkStream stream = cliente.GetStream();
        using var escritor = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
        using var lector = new StreamReader(stream, Encoding.UTF8);
        await escritor.WriteLineAsync("HORA?");
        long t2 = long.Parse(await lector.ReadLineAsync() ?? "0");   // hora del servidor
        long t3 = Reloj.Ticks;                       // anoto al recibir

        long retardo = t3 - t1;
        // Sumo la hora del servidor y la mitad del viaje (ida y vuelta tardan igual).
        DateTime estimado = new DateTime(t2 + retardo / 2);
        return (t1, t2, t3, estimado);
    }

    public void Corregir(DateTime nuevaHora) => _desfase = nuevaHora - DateTime.UtcNow;
}

class Program
{
    static async Task Main()
    {
        Console.WriteLine("=== CRISTIAN: el cliente le pregunta la hora al servidor ===\n");

        var servidor = new ServidorHora(7000, new[] { 30, 90, 15 });
        // El cliente está 12 segundos atrasado.
        var cliente = new ClienteHora(TimeSpan.FromSeconds(-12));

        servidor.Iniciar();
        Task atencion = servidor.AtenderAsync(3);
        await Task.Delay(200);

        Console.WriteLine($"[CLIENTE] mi reloj antes de corregir: {cliente.Reloj:HH:mm:ss.fffffff}");

        var mediciones = new List<(DateTime estimado, long retardo)>();
        for (int i = 1; i <= 3; i++)
        {
            Console.WriteLine($"\n--- Pregunta {i} ---");
            var (t1, t2, t3, estimado) = await cliente.PreguntarAsync();
            long retardo = t3 - t1;
            mediciones.Add((estimado, retardo));
            Console.WriteLine($"[CLIENTE] t1={new DateTime(t1):HH:mm:ss.fffffff}");
            Console.WriteLine($"[CLIENTE] t2={new DateTime(t2):HH:mm:ss.fffffff}  (hora que dio el servidor)");
            Console.WriteLine($"[CLIENTE] t3={new DateTime(t3):HH:mm:ss.fffffff}");
            Console.WriteLine($"[CLIENTE] el viaje ida y vuelta tardó {retardo / 10000.0:0.00} ms");
            Console.WriteLine($"[CLIENTE] estimo que ahora es {estimado:HH:mm:ss.fffffff}");
        }

        await atencion;

        var mejor = mediciones.OrderBy(m => m.retardo).First();
        Console.WriteLine($"\n>>> Elijo la medición con menor retardo ({mejor.retardo / 10000.0:0.00} ms).");
        cliente.Corregir(mejor.estimado);
        Console.WriteLine($"[CLIENTE] mi reloj después de corregir: {cliente.Reloj:HH:mm:ss.fffffff}");
        Console.WriteLine($"[SERVIDOR] hora real:                  {DateTime.UtcNow:HH:mm:ss.fffffff}");

        servidor.Detener();
    }
}
