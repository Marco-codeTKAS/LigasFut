# Ligas de fútbol del pueblo

Aplicación web en C# (Blazor + ASP.NET Core + SQLite) para gestionar varias ligas:
equipos, jugadores, calendario, resultados, tabla de posiciones, goleadores y sanciones.

## Roles y permisos

| Rol | Quién es | Qué puede hacer |
|---|---|---|
| **Administrador del sistema** | El dueño de la aplicación. Se define en `appsettings.json` (`Admin:Usuario` / `Admin:Password`). | Dar de alta y borrar **ligas**, y crear/quitar el **usuario administrador de cada liga** (`/admin/ligas`, `/admin/usuarios`). |
| **Administrador de liga** | Lo crea el administrador del sistema. Está ligado a **una sola liga**. | En su liga: **equipos**, **jugadores** (y sus accesos), **calendario y resultados**, **goles** y **sanciones** (`/admin/equipos`, `/admin/jugadores`, `/admin/partidos`, `/admin/sanciones`). |
| **Jugador** | Lo crea el administrador de su liga desde «Jugadores». Está ligado a **una ficha de jugador**. | En `/mi-equipo`: resultados y próximos partidos de su equipo, la tabla de posiciones y **solo sus** sanciones. |

Cómo se garantiza la separación:

- Cada página lleva `[Authorize(Roles = ...)]`: un rol no puede abrir las páginas de otro.
- La liga del administrador de liga y la ficha del jugador salen de la **cookie de sesión**, nunca de la URL ni de un formulario. Además, cada operación del servicio comprueba que lo que modifica pertenece a esa liga.
- Las contraseñas de la base de datos se guardan con hash (`PasswordHasher` de ASP.NET Core), mínimo 8 caracteres.
- Si se borra un usuario, su sesión deja de valer en la siguiente petición.
- El login tiene límite de 5 intentos por minuto por IP.

Las páginas públicas (`/` y `/liga/{id}`: posiciones, calendario, resultados y goleadores) siguen abiertas sin iniciar sesión. Las **sanciones nunca son públicas**.

## Flujo de trabajo

1. Entras como administrador del sistema → **Ligas** → creas la liga.
2. **Administradores de liga** → creas el usuario y contraseña del administrador de esa liga y se los entregas.
3. El administrador de liga entra y registra equipos, jugadores, calendario, resultados y sanciones.
4. En **Jugadores**, el administrador de liga crea el acceso (usuario y contraseña) de cada jugador que quiera que consulte su información.

## Tipo de liga, máximo por equipo y CURP

- Al **dar de alta una liga** el administrador del sistema elige el **tipo** (Fútbol 5, Fútbol 7, Fútbol 11 o Futsal)
  y el **máximo de jugadores por equipo**. Se propone un valor según el tipo (10 · 14 · 25 · 14) que puede cambiar.
  El máximo no puede ser menor a los jugadores en cancha (5, 7, 11, 5) ni mayor a 60, y se puede ajustar después
  con «Cambiar máximo» (no puede quedar por debajo del equipo más numeroso).
- Al **registrar un jugador** el administrador de liga captura su **CURP**:
  - Se valida el formato (18 caracteres, fecha de nacimiento, sexo, entidad y dígito verificador).
  - **No puede repetirse dentro de la misma liga**, aunque sea en otro equipo. La base de datos también lo impide
    (índice único liga + CURP), por si dos registros llegan al mismo tiempo. El mismo CURP sí puede estar en ligas distintas.
  - No se permite registrar más jugadores que el máximo de la liga en un equipo.
- El CURP es un dato personal: solo lo ve el administrador de su liga (no aparece en las páginas públicas ni en «Mi equipo»).
  Si publicas la aplicación, conviene dar a los jugadores un aviso de privacidad.
- Si un CURP legítimo fuera rechazado por el dígito verificador, se puede desactivar esa comprobación con
  `"Curp": { "ValidarDigitoVerificador": false }` en `appsettings.json` (el resto del formato se sigue validando).

## Requisitos

- [.NET SDK 9](https://dotnet.microsoft.com/download) (compatible con Visual Studio 2022). Si usas otra versión, cambia `TargetFramework` en `LigasFutbol.csproj` y la versión del paquete EF Core para que coincida.

## Ejecutar en tu computadora

```bash
cd LigasFutbol
dotnet run
```

En desarrollo el administrador del sistema es `admin` / `CAMBIAME` (cámbiala en `appsettings.json` o con `dotnet user-secrets`).

La base de datos se crea sola en `App_Data/ligas.db`.

> **Si ya habías ejecutado una versión anterior**, borra `App_Data/ligas.db` antes de correr esta:
> agrega columnas y tablas nuevas (tipo de liga, máximo por equipo, CURP, usuarios y sanciones) y la base existente no se actualiza sola.
> Se perderán los datos de prueba. Más adelante, para actualizar bases con datos reales,
> conviene pasar a migraciones de EF Core.

## Publicar en un solo sitio

```bash
dotnet publish -c Release -o publicar
```

Sube el contenido de `publicar/` a tu hosting. Antes de arrancar en producción **debes**
definir la contraseña del administrador del sistema (la app no inicia con la de ejemplo):

- variable de entorno `Admin__Password` (y opcionalmente `Admin__Usuario`), o
- editar `Admin:Password` en `appsettings.json` del servidor.

Notas de hosting:

- Es **un solo sitio**: público, administración y jugadores viven en la misma app y la misma base de datos.
- Necesita un hosting con soporte para ASP.NET Core (Windows/IIS con el *Hosting Bundle*, un VPS Linux con Kestrel + nginx, o un servicio como Azure App Service).
- Las páginas de administración usan Blazor Server (SignalR/WebSockets). Habilita WebSockets en el hosting si es posible; si no, hace respaldo automático.
- Asegura que la carpeta `App_Data/` sea **escribible** y **no se borre** al re-publicar.
- Respaldo: copia el archivo `App_Data/ligas.db`.
- Si hay un proxy inverso (nginx/IIS) delante, el límite de intentos de login verá la IP del proxy; configura *Forwarded Headers* si necesitas separar por IP real.
- Publica siempre con HTTPS: las contraseñas viajan en el formulario de acceso.

## Reglas de la tabla

3 puntos por victoria, 1 por empate. Desempate: diferencia de goles, goles a favor, nombre.
Se pueden cambiar en `Services/LigaService.cs` (`GetTablaAsync`).

## Estructura

```
Models/          Liga, Equipo, Jugador, Partido, Gol, Sancion · TipoLiga · Usuario y Roles (Seguridad.cs)
Data/            AppDbContext (EF Core + SQLite)
Services/        LigaService (datos de la liga) · UsuarioService (usuarios y contraseñas) · Curp (validación)
                 SesionActual (liga/jugador de la sesión)
Components/
  Pages/         Home, LigaPublica (públicas) · Login · MiEquipo (jugador)
  Pages/Admin/   Index (menú por rol)
                 Ligas, Usuarios            → administrador del sistema
                 Equipos, Jugadores,
                 Partidos, Sanciones        → administrador de liga
  Layout/        MainLayout
wwwroot/app.css  Estilos (pensados para celular)
```

## Ideas para una siguiente versión

Fases/playoffs, escudos de equipos, varias temporadas por liga, suspensiones que se descuenten solas
por partido jugado, migraciones de EF Core, importar calendario desde Excel.
