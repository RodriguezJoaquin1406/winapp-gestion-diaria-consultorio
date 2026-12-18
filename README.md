# Gestor de Consultorio Odontológico

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows%20(WinForms)-0078D6?logo=windows&logoColor=white)
![Database](https://img.shields.io/badge/Database-SQLite-003B57?logo=sqlite&logoColor=white)
![Tests](https://img.shields.io/badge/Tests-xUnit-25A162)

Aplicación de escritorio en **Windows Forms (.NET 8)** y **SQLite local** diseñada para gestionar la actividad financiera y operativa diaria de un consultorio odontológico.

Está orientada a una ejecución **100% local, monousuario y sin dependencias de servidores externos**, priorizando el bajo consumo de memoria/CPU para funcionar de forma fluida incluso en equipos de bajos recursos.

---

## Tabla de contenidos

- [Características principales](#características-principales)
- [Stack tecnológico](#stack-tecnológico)
- [Requisitos previos](#requisitos-previos)
- [Cómo levantar el proyecto](#cómo-levantar-el-proyecto)
- [Ejecución de pruebas](#ejecución-de-pruebas)
- [Compilación para distribución](#compilación-para-distribución)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Persistencia y modelo de datos](#persistencia-y-modelo-de-datos)
- [Documentación adicional](#documentación-adicional)
- [Posibles mejoras futuras](#posibles-mejoras-futuras)
- [Licencia](#licencia)

---

## Características principales

- **Acceso local:** Pantalla de inicio de sesión al abrir la aplicación para restringir el uso en el equipo local.
- **Ingreso Diario:**
  - Registro y edición de jornadas por fecha (con bloqueo de fechas futuras).
  - Carga de actividad por doctor con reparto de ganancias (`Ganancia Doctor` + `Ganancia Consultorio`) y desglose por medio de pago (`Efectivo`, `Transferencia` y `Seña`).
  - Carga de gastos categorizados indicando si se descuentan de caja (`Efectivo / Caja`) o corresponden a `Transferencia`.
  - Indicadores de caja diaria en tiempo real: recaudación total, ingresos y egresos discriminados, **Saldo Efectivo en Caja** y **Ganancia Neta**.
  - Notas generales de la jornada y consumo automático e irreversible de señas aplicadas.
- **Vista de Mes (Calendario):** Cuadrícula mensual interactiva que distingue visualmente días con actividad cargada, días pasados sin registrar y días futuros, con navegación directa al ingreso diario.
- **Gestión de Doctores:** Panel de tarjetas con métricas históricas acumuladas por profesional (días trabajados, ganancia del doctor, ganancia del consultorio y total recaudado) más administración completa (alta, edición de nombre y baja lógica/reactivación).
- **Reporte de Gastos:** Consulta por rango de fechas, totales consolidados por categoría y administración de categorías con baja lógica.
- **Histórico Global:** Resumen anual distribuido en 12 tarjetas mensuales con navegación directa al calendario de cada mes.
- **Gestión de Señas:** Alta, edición y seguimiento de señas activas y aplicadas.

---

## Stack tecnológico

- **Lenguaje / Runtime:** C# / .NET 8 (`net8.0-windows`)
- **Interfaz gráfica:** Windows Forms (WinForms)
- **Base de datos:** SQLite embebido (`Microsoft.Data.Sqlite` 8.0.8)
- **Pruebas:** xUnit (`xunit` 2.9.3)

---

## Requisitos previos

- **Windows 10 / 11**
- **.NET 8 SDK** (para compilar y ejecutar pruebas desde código fuente)

---

## Cómo levantar el proyecto

```bash
git clone <url-del-repositorio>
cd app-consultorio
dotnet build WinAppConsultorio/WinAppConsultorio.sln
dotnet run --project WinAppConsultorio/WinAppConsultorio/WinAppConsultorio.csproj
```

---

## Ejecución de pruebas

```bash
dotnet test WinAppConsultorio/WinAppConsultorio.sln
```

---

## Compilación para distribución

Para generar una versión compilada en modo `Release` lista para usar en una PC con Windows:

```bash
# Dependiente del runtime (.NET 8 Desktop Runtime instalado en el equipo destino)
dotnet publish WinAppConsultorio/WinAppConsultorio/WinAppConsultorio.csproj -c Release -o ./publish

# Autocontenida (no requiere instalar .NET en el equipo destino)
dotnet publish WinAppConsultorio/WinAppConsultorio/WinAppConsultorio.csproj -c Release -r win-x64 --self-contained true -o ./publish
```

> Al ejecutar el `.exe` resultante, la base de datos se creará en la subcarpeta `data/consultorio.db` relativa a la ubicación del ejecutable, facilitando respaldos manuales y portabilidad.

---

## Estructura del proyecto

```text
app-consultorio/
├── ARCHITECTURE.md                         # Arquitectura, decisiones técnicas y modelo de datos
├── README.md                               # Documentación principal del proyecto
└── WinAppConsultorio/
    ├── WinAppConsultorio.sln               # Solución principal
    ├── WinAppConsultorio/                  # Proyecto WinForms (.NET 8)
    │   ├── Data/                           # Inicialización de SQLite y repositorio de datos
    │   ├── Domain/                         # Entidades y modelos calculados del dominio
    │   ├── Forms/                          # Formularios y UserControls de la interfaz
    │   ├── Services/                       # Lógica auxiliar (autenticación, armado de calendario)
    │   └── Program.cs                      # Punto de entrada e inicialización de la BD
    └── WinAppConsultorio.Tests/            # Suite de pruebas unitarias y de integración (xUnit)
```

---

## Persistencia y modelo de datos

Los datos se almacenan en SQLite con claves foráneas habilitadas (`PRAGMA foreign_keys = ON`) y fechas en formato ISO (`YYYY-MM-DD`):

- `Dia`: jornadas registradas y notas del día.
- `Doctor`: catálogo de profesionales con baja lógica (`Activo`).
- `JornadaDoctor`: actividad económica por doctor y fecha, incluyendo desglose de efectivo, transferencia y seña aplicada.
- `CategoriaGasto`: catálogo de categorías de egresos con baja lógica (`Activo`).
- `GastoJornada`: egresos diarios clasificados por categoría y marca de descuento de caja (`SeDescuentaCaja`).
- `Senia`: registro de señas de pacientes, monto, fechas de ingreso/egreso y estado (`Activo`).

Las entidades de catálogo (`Doctor` y `CategoriaGasto`) utilizan **borrado lógico** para preservar la integridad de reportes históricos.

---

## Documentación adicional

- [Arquitectura y decisiones técnicas](ARCHITECTURE.md)

---

## Posibles mejoras futuras

- Exportación de reportes de gastos e histórico anual a CSV / Excel / PDF.
- Backup y restauración de la base de datos `consultorio.db` desde la interfaz.
- Emisión / impresión de comprobantes de seña y liquidación diaria.
- Gestión de credenciales de acceso desde la interfaz en lugar de constantes en código.

---

## Licencia

Este proyecto no tiene actualmente un archivo `LICENSE` definido. Si planeás publicarlo en GitHub como código abierto, agregá una licencia (por ejemplo, MIT) en la raíz del repositorio y actualizá esta sección.
