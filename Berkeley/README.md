# Berkeley con 3 computadoras

Programa en C# que aplica el algoritmo de Berkeley para sincronizar tres relojes.

## ¿Qué hace?

Hay tres procesos, uno por computadora:

| Proceso | Rol | Puerto | Reloj inicial |
|---|---|---|---|
| P1 | Coordinador | 6001 | En hora (0 s) |
| P2 | participante | 6002 | 60 s adelantado |
| P3 | participante | 6003 | 30 s atrasado |

P1 les pregunta la hora a P2 y P3, saca un promedio con las tres horas y les dice a cada uno cuánto debe ajustar. Al final los tres relojes quedan casi iguales.

## Comunicación

Usa la misma idea de los otros ejercicios: **sockets TCP en localhost** y mensajes de texto por línea.

- `"HORA?"` → el proceso responde con su hora (en *ticks*).
- `"AJUSTE:<ticks>"` → el proceso corrige su reloj y responde `"OK"`.

El coordinador mide cuánto tarda cada respuesta y le suma la mitad a la hora recibida, para compensar el viaje del mensaje (igual que en Cristian). El retardo de red se simula con `RetardoRedMs = 15`.

## Cómo ejecutarlo

No hace falta levantar tres programas: el `Main` crea los tres procesos y los ejecuta juntos en una misma PC.

```powershell
cd "Practica Sincronización/Berkeley"
dotnet run
```

También podés abrir `PracticaSincronizacion.sln` en Visual Studio y ejecutar el proyecto **Berkeley**.

## Salida esperada (resumen)

```text
--- Horas ANTES del ajuste ---
  P1: 17:16:13.206
  P2: 17:17:13.206
  P3: 17:15:43.206

[P1] promedio de las 3 horas: 17:16:23.255

--- Horas DESPUÉS del ajuste ---
  P1: 17:16:23.385
  P2: 17:16:23.320
  P3: 17:16:23.301
```

Las pequeñas diferencias de milisegundos son normales: el tiempo sigue avanzando mientras se imprimen los resultados.


