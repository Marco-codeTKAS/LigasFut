# Ligas de fútbol del pueblo

Aplicación web en C# (Blazor + ASP.NET Core + SQLite) para gestionar varias ligas:
equipos, jugadores, calendario, resultados, tabla de posiciones y goleadores.

- **Público**: ve ligas, posiciones, calendario/resultados y goleadores (`/`).
- **Administrador**: inicia sesión en `/login` y captura todo desde `/admin`.

## Requisitos

- [.NET SDK 9](https://dotnet.microsoft.com/download) (compatible con Visual Studio 2022). Si usas otra versión, cambia `TargetFramework` en `LigasFutbol.csproj` y la versión del paquete EF Core para que coincida.

## Ejecutar en tu computadora

```bash
cd LigasFutbol
dotnet run
```

Abre la dirección que muestre la consola. En desarrollo el usuario es `admin` y la
contraseña `CAMBIAME` (cámbiala en `appsettings.json` o con `dotnet user-secrets`).

La base de datos se crea sola en `App_Data/ligas.db`.

## Publicar en un solo sitio

```bash
dotnet publish -c Release -o publicar
```

Sube el contenido de `publicar/` a tu hosting. Antes de arrancar en producción **debes**
definir la contraseña del administrador (la app no inicia con la de ejemplo):

- variable de entorno `Admin__Password` (y opcionalmente `Admin__Usuario`), o
- editar `Admin:Password` en `appsettings.json` del servidor.

Notas de hosting:

- Es **un solo sitio**: público y administración viven en la misma app y la misma base de datos.
- Necesita un hosting con soporte para ASP.NET Core (Windows/IIS con el *Hosting Bundle*, un VPS Linux con Kestrel + nginx, o un servicio como Azure App Service).
- El panel admin usa Blazor Server (SignalR/WebSockets). Habilita WebSockets en el hosting si es posible; si no, hace respaldo automático.
- Asegura que la carpeta `App_Data/` sea **escribible** y **no se borre** al re-publicar.
- Respaldo: copia el archivo `App_Data/ligas.db`.
- Si hay un proxy inverso (nginx/IIS) delante, el límite de intentos de login verá la IP del proxy; configura *Forwarded Headers* si necesitas separar por IP real.

## Reglas de la tabla

3 puntos por victoria, 1 por empate. Desempate: diferencia de goles, goles a favor, nombre.
Se pueden cambiar en `Services/LigaService.cs` (`GetTablaAsync`).

## Estructura

```
Models/          Liga, Equipo, Jugador, Partido, Gol
Data/            AppDbContext (EF Core + SQLite)
Services/        LigaService (consultas, tabla, goleo, altas/bajas)
Components/
  Pages/         Home, LigaPublica (públicas) · Login
                 Admin/Index (menú), Ligas, Equipos, Jugadores, LigaAdmin (partidos y goles)
  Layout/        MainLayout
wwwroot/app.css  Estilos (pensados para celular)
```

## Ideas para una siguiente versión

Fases/playoffs, tarjetas amarillas/rojas y sanciones, escudos de equipos, varias temporadas por liga,
usuarios por liga (un delegado por liga), importar calendario desde Excel.
