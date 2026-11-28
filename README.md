# Práctica de Sincronización en C#

Los tres ejercicios del TP de Sincronización hechos en C# (.NET 9). Todo está en esta carpeta y no hace falta instalar paquetes extra: el .NET ya incluye lo que usamos.

## ¿Qué hay acá?

| Carpeta | Ejercicio del TP | ¿Qué hace? |
|---|---|---|
| `Lamport/` | A | Cuatro procesos (P1 a P4) que ejecutan **en ese orden** usando un contador en vez de un reloj. |
| `Berkeley/` | B | Tres relojes desfasados que se ponen de acuerdo sacando un **promedio**. |
| `Cristian/` | C | Un cliente con el reloj atrasado que le pregunta la hora a un **servidor** y se corrige. |

Cada programa es independiente: se ejecuta solo, termina solo y muestra por pantalla todo lo que fue pasando. No hay que levantar servidores aparte ni abrir varias terminales.

## Requisito único

Tener instalado el **SDK de .NET 9**. Para comprobarlo, abrí una terminal (PowerShell o CMD) y escribí:

```powershell
dotnet --version
```

Tiene que responder algo como `9.0.317`. Si no está, descargalo de <https://dotnet.microsoft.com/download/dotnet/9.0> e instalalo (el instalador hace todo).

## Cómo ejecutarlo (la forma más simple)

Abrí una terminal **en esta carpeta** (`Practica Sincronización`) y escribí una línea por vez:

```powershell
dotnet run --project Lamport
dotnet run --project Berkeley
dotnet run --project Cristian
```

Probá uno, mirá lo que imprime, y después pasá al siguiente. Cada uno tarda menos de un segundo.

Si ya los compilaste una vez y querés que arranquen más rápido:

```powershell
dotnet run --project Lamport --no-build
```

(lo mismo para `Berkeley` y `Cristian`).


## Puertos que usa cada ejercicio

| Ejercicio | Puertos |
|---|---|
| Lamport | 5001, 5002, 5003, 5004 |
| Berkeley | 6001, 6002, 6003 |
| Cristian | 7000 |

Se usan puertos distintos para que los tres programas puedan correr sin pisarse. Todo es dentro de la misma PC (`localhost`), así que no hace falta red ni permisos especiales.

## Si algo sale mal

- **"No se reconoce `dotnet`"**: el SDK no está instalado o la terminal no lo ve. Cerrá y abrí la terminal de nuevo; si sigue, reinstalá el SDK.
- **"El puerto ya está en uso"**: hay otra copia del programa corriendo en otra terminal. Cerrala, o cambiá el número de puerto en el código (`puertos` en Lamport, `Puertos` en Berkeley, `7000` en Cristian).
- **"Se queda esperando y no imprime nada"**: revisá que no haya otra ventana con el mismo programa; si hace falta, cerrá la terminal y volvé a correr.
- **Los números no coinciden con los ejemplos**: es normal, las horas y los milisegundos cambian en cada ejecución.

