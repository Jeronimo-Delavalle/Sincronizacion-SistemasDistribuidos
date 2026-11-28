using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

// ============================================================
// EJERCICIO B - ALGORITMO DE BERKELEY (3 computadoras)
//
// P1 es el coordinador: les pregunta la hora a P2 y a P3,
// saca un promedio con las tres horas y les dice a cada uno
// cuánto debe ajustar su reloj.
//
// La comunicación es la misma de los ejercicios anteriores:
// sockets TCP en localhost y mensajes de texto por línea:
//   "HORA?"          -> pedir la hora
//   "AJUSTE:<ticks>" -> decir cuánto hay que corregir
//   "OK"             -> confirmación
// ============================================================

class ProcesoBerkeley
{
    private readonly int _id;
    private readonly int _puerto;
    private readonly TcpListener _listener;
    private readonly int _retardoRedMs;
    private TimeSpan _desfase;   // cuánto está desfasado este reloj del tiempo real

    // El "reloj" de este proceso: hora real más su desfase.
    // Si _desfase es positivo el reloj está adelantado; si es negativo, atrasado.
    public DateTime Reloj => DateTime.UtcNow + _desfase;

    public ProcesoBerkeley(int id, int puerto, TimeSpan desfase, int retardoRedMs)
    {
        _id = id;
        _puerto = puerto;
        _listener = new TcpListener(IPAddress.Loopback, puerto);
        _desfase = desfase;
        _retardoRedMs = retardoRedMs;
    }

    public void Iniciar()
    {
        _listener.Start();
        Console.WriteLine($"[P{_id}] escuchando en el puerto {_puerto} (mi reloj marca {Reloj:HH:mm:ss.fff})");
    }

    public void Detener() => _listener.Stop();

    // Aplicar el ajuste que manda el coordinador.
    public void Ajustar(TimeSpan cuanto) => _desfase += cuanto;

    // Cada proceso atiende exactamente dos mensajes:
    // primero le preguntan la hora y después le dicen el ajuste.
    public async Task AtenderAsync()
    {
        for (int i = 0; i < 2; i++)
        {
            using TcpClient cliente = await _listener.AcceptTcpClientAsync();
            using NetworkStream stream = cliente.GetStream();
            using var lector = new StreamReader(stream, Encoding.UTF8);
            using var escritor = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            string? mensaje = await lector.ReadLineAsync();

            if (mensaje == "HORA?")
            {
                // Simula que la respuesta tarda un poco en volver por la red.
                await Task.Delay(_retardoRedMs);
                DateTime miHora = Reloj;
                Console.WriteLine($"[P{_id}] me preguntan la hora -> digo {miHora:HH:mm:ss.fff}");
                await escritor.WriteLineAsync(miHora.Ticks.ToString());
            }
            else if (mensaje != null && mensaje.StartsWith("AJUSTE:"))
            {
                long ticks = long.Parse(mensaje["AJUSTE:".Length..]);
                TimeSpan cuanto = TimeSpan.FromTicks(ticks);
                Console.WriteLine($"[P{_id}] ajuste recibido: {cuanto.TotalSeconds:+0.000;-0.000;0.000} s");
                Ajustar(cuanto);
                Console.WriteLine($"[P{_id}] ahora mi reloj marca {Reloj:HH:mm:ss.fff}");
                await escritor.WriteLineAsync("OK");
            }
        }
    }
}

class Program
{
    // Tres computadoras: P1 (coordinador), P2 y P3.
    private static readonly int[] Puertos = { 6001, 6002, 6003 };
    private const int RetardoRedMs = 15;   // retardo simulado de la red

    // El coordinador le pregunta la hora a otro proceso.
    // Mide cuánto tarda la ida y vuelta y le suma la mitad a la hora
    // que recibió, para estimar mejor la hora actual de ese proceso.
    private static async Task<long> PreguntarHoraAsync(int id, int puerto)
    {
        using var cliente = new TcpClient();
        await cliente.ConnectAsync(IPAddress.Loopback, puerto);
        using NetworkStream stream = cliente.GetStream();
        using var escritor = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
        using var lector = new StreamReader(stream, Encoding.UTF8);

        var cronometro = Stopwatch.StartNew();
        await escritor.WriteLineAsync("HORA?");
        long horaRecibida = long.Parse(await lector.ReadLineAsync() ?? "0");
        cronometro.Stop();

        long correccionIda = cronometro.Elapsed.Ticks / 2;
        long horaEstimada = horaRecibida + correccionIda;
        Console.WriteLine($"[P1] P{id} dice {new DateTime(horaRecibida):HH:mm:ss.fff} " +
                          $"(viaje: {cronometro.ElapsedMilliseconds} ms) -> estimo {new DateTime(horaEstimada):HH:mm:ss.fff}");
        return horaEstimada;
    }

    // El coordinador le dice a otro proceso cuánto debe ajustar su reloj.
    private static async Task EnviarAjusteAsync(int id, int puerto, long ticks)
    {
        using var cliente = new TcpClient();
        await cliente.ConnectAsync(IPAddress.Loopback, puerto);
        using NetworkStream stream = cliente.GetStream();
        using var escritor = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
        using var lector = new StreamReader(stream, Encoding.UTF8);

        await escritor.WriteLineAsync($"AJUSTE:{ticks}");
        await lector.ReadLineAsync();   // espero el "OK"
        Console.WriteLine($"[P1] le aviso a P{id} que ajuste su reloj");
    }

    private static async Task Main()
    {
        Console.WriteLine("=== BERKELEY: 3 computadoras se ponen de acuerdo en una hora ===\n");

        // P1 es el coordinador y está en hora; P2 está 60 s adelantado;
        // P3 está 30 s atrasado. El promedio queda en +10 s.
        TimeSpan[] desfases =
        {
            TimeSpan.Zero,
            TimeSpan.FromSeconds(60),
            TimeSpan.FromSeconds(-30)
        };

        var procesos = new ProcesoBerkeley[3];
        for (int i = 0; i < 3; i++)
            procesos[i] = new ProcesoBerkeley(i + 1, Puertos[i], desfases[i], RetardoRedMs);

        foreach (var p in procesos) p.Iniciar();

        // Cada proceso atiende su parte en segundo plano.
        Task[] atenciones =
        {
            procesos[1].AtenderAsync(),
            procesos[2].AtenderAsync()
        };

        await Task.Delay(200);   // tiempo para que todos queden escuchando

        Console.WriteLine("\n--- Horas ANTES del ajuste ---");
        for (int i = 0; i < 3; i++)
            Console.WriteLine($"  P{i + 1}: {procesos[i].Reloj:HH:mm:ss.fff}");

        // 1) El coordinador junta las horas de los tres.
        Console.WriteLine("\n--- P1 les pregunta la hora a P2 y P3 ---");
        long[] horas = new long[3];
        horas[0] = procesos[0].Reloj.Ticks;              // la suya propia
        horas[1] = await PreguntarHoraAsync(2, Puertos[1]);
        horas[2] = await PreguntarHoraAsync(3, Puertos[2]);

        // 2) Saca el promedio: esa será la hora acordada.
        long promedio = (long)horas.Average();
        Console.WriteLine($"\n[P1] promedio de las 3 horas: {new DateTime(promedio):HH:mm:ss.fff}");

        // 3) Manda a cada uno cuánto debe corregir (hora acordada - su hora).
        Console.WriteLine("\n--- P1 manda los ajustes ---");
        await EnviarAjusteAsync(2, Puertos[1], promedio - horas[1]);
        await EnviarAjusteAsync(3, Puertos[2], promedio - horas[2]);

        // 4) El coordinador también se corrige.
        procesos[0].Ajustar(TimeSpan.FromTicks(promedio - horas[0]));
        Console.WriteLine($"[P1] mi ajuste: {(promedio - horas[0]) / 10000.0:+0.00;-0.00;0.00} ms -> " +
                          $"ahora mi reloj marca {procesos[0].Reloj:HH:mm:ss.fff}");

        await Task.WhenAll(atenciones);

        Console.WriteLine("\n--- Horas DESPUÉS del ajuste ---");
        for (int i = 0; i < 3; i++)
            Console.WriteLine($"  P{i + 1}: {procesos[i].Reloj:HH:mm:ss.fff}");

        Console.WriteLine("\n>>> LISTO: los tres relojes quedaron casi iguales.");
        foreach (var p in procesos) p.Detener();
    }
}
