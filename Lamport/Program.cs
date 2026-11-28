using System.Net;
using System.Net.Sockets;
using System.Text;

// ============================================================
// EJERCICIO A - ALGORITMO DE LAMPORT
// Cuatro procesos (P1, P2, P3, P4) que deben actuar EN ESE ORDEN.
// Cada proceso tiene su propio contador: el "reloj lógico".
// Se comunican enviando mensajes por TCP (en la misma PC).
// ============================================================

class ProcesoLamport
{
    private readonly int _id;
    private readonly int[] _puertos;
    private readonly TcpListener _listener;

    // El reloj lógico: un número que solo sirve para ordenar eventos.
    public int Reloj { get; private set; } = 0;

    public ProcesoLamport(int id, int[] puertos)
    {
        _id = id;
        _puertos = puertos;
        _listener = new TcpListener(IPAddress.Loopback, puertos[id - 1]);
    }

    public void Iniciar()
    {
        _listener.Start();
        Console.WriteLine($"[P{_id}] listo en el puerto {_puertos[_id - 1]} (reloj = {Reloj})");
    }

    public void Detener() => _listener.Stop();

    public async Task EjecutarParteAsync()
    {
        // Regla de Lamport: antes de cada evento, el reloj avanza.
        Reloj++;
        await Task.Delay(80);   // simula que el proceso tarda un poco en trabajar
        Console.WriteLine($"[P{_id}] ejecuta su parte  ->  reloj = {Reloj}");
    }

    public async Task EnviarAsync(int idDestino)
    {
        using var cliente = new TcpClient();
        await cliente.ConnectAsync(IPAddress.Loopback, _puertos[idDestino - 1]);
        using NetworkStream stream = cliente.GetStream();
        using var escritor = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
        await escritor.WriteLineAsync(Reloj.ToString());
        Console.WriteLine($"[P{_id}] envía el número {Reloj} a P{idDestino}");
    }

    public async Task RecibirAsync()
    {
        using TcpClient cliente = await _listener.AcceptTcpClientAsync();
        using NetworkStream stream = cliente.GetStream();
        using var lector = new StreamReader(stream, Encoding.UTF8);
        int t = int.Parse(await lector.ReadLineAsync() ?? "0");
        Console.WriteLine($"[P{_id}] recibe el número {t}");

        // Regla de Lamport al recibir: ponerse al menos en t y sumar 1.
        Reloj = Math.Max(Reloj, t) + 1;
        Console.WriteLine($"[P{_id}] ajusta su reloj a {Reloj}");
    }
}

class Program
{
    static async Task Main()
    {
        int[] puertos = { 5001, 5002, 5003, 5004 };
        var procesos = new ProcesoLamport[4];
        for (int i = 0; i < 4; i++) procesos[i] = new ProcesoLamport(i + 1, puertos);

        Console.WriteLine("=== LAMPORT: orden P1 -> P2 -> P3 -> P4 ===\n");

        foreach (var p in procesos) p.Iniciar();
        await Task.Delay(200);  // tiempo para que todos queden escuchando

        // P1 comienza la cadena.
        await procesos[0].EjecutarParteAsync();
        await procesos[0].EnviarAsync(2);

        // P2, P3 y P4 esperan su turno, actúan y pasan el número.
        for (int i = 1; i <= 3; i++)
        {
            await procesos[i].RecibirAsync();
            await procesos[i].EjecutarParteAsync();
            if (i < 3) await procesos[i].EnviarAsync(i + 2);
        }

        Console.WriteLine("\n>>> LISTO: las acciones se hicieron en orden P1, P2, P3 y P4.");
        Console.WriteLine("(Si dos números fueran iguales, se ordena por número de proceso: P1 antes que P2, etc.)");
        foreach (var p in procesos) p.Detener();
    }
}
