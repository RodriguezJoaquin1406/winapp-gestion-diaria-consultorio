# Arquitectura y Decisiones Técnicas

Este documento resume la arquitectura, el modelo de datos y las decisiones de diseño de **Gestor de Consultorio Odontológico**, una aplicación de escritorio orientada a la gestión financiera y operativa diaria de un consultorio.

---

## 1. Objetivos y restricciones de diseño

- **Ejecución 100% local y monousuario:** Sin dependencias de servidores externos ni servicios en la nube.
- **Bajo consumo de recursos:** Interfaz ligera en Windows Forms (.NET 8) y motor embebido SQLite (`Microsoft.Data.Sqlite`), pensada para responder de forma fluida en equipos de bajos recursos.
- **Portabilidad:** La base de datos se crea e inicializa automáticamente en el primer arranque (`data/consultorio.db` junto al ejecutable), facilitando respaldos manuales mediante copia de archivo.

---

## 2. Arquitectura en capas (N-Tier)

El proyecto separa responsabilidades en cuatro capas dentro de `WinAppConsultorio/`:

```text
Forms (UI WinForms / UserControls)
  └── Services (Autenticación, construcción de calendario)
        └── Data (Inicialización DDL y ConsultorioRepository)
              └── SQLite (data/consultorio.db)
```

- **Forms (`Forms/`):** Formularios y `UserControl` encargados exclusivamente de la interacción con el usuario, enlace de datos y navegación. La ventana principal (`MainForm`) gestiona un menú lateral y renderiza dinámicamente cada vista en el contenedor central.
- **Services (`Services/`):** Lógica auxiliar desacoplada de la UI, como `AuthenticationService` y `MonthCalendarBuilder`.
- **Domain (`Domain/`):** Entidades de negocio y modelos de proyección/resumen (`Dia`, `Doctor`, `JornadaDoctor`, `CategoriaGasto`, `GastoJornada`, `Senia`, `DoctorEstadistica`, `ResumenCategoriaGasto`, `ResumenMesHistorico`).
- **Data (`Data/`):** `DatabaseInitializer` ejecuta la creación idempotente de tablas e índices al iniciar; `ConsultorioRepository` encapsula las consultas y operaciones asíncronas sobre SQLite.

---

## 3. Modelo de datos y persistencia (SQLite)

La base trabaja con claves foráneas habilitadas (`PRAGMA foreign_keys = ON`) y fechas almacenadas como `TEXT` en formato ISO (`YYYY-MM-DD`) para permitir ordenamiento y filtrado por rango directamente en SQL.

```mermaid
erDiagram
    DIA {
        TEXT Fecha PK "YYYY-MM-DD"
        TEXT Notas
    }
    DOCTOR {
        INTEGER DoctorId PK
        TEXT Nombre
        INTEGER Activo "1 = Activo, 0 = Baja lógica"
    }
    JORNADA_DOCTOR {
        TEXT Fecha FK
        INTEGER DoctorId FK
        REAL GananciaDoctor
        REAL GananciaConsultorio
    }
    CATEGORIA_GASTO {
        INTEGER CategoriaId PK
        TEXT Nombre
        INTEGER Activo "1 = Activo, 0 = Baja lógica"
    }
    GASTO_JORNADA {
        INTEGER GastoId PK
        TEXT Fecha FK
        INTEGER CategoriaId FK
        TEXT Descripcion
        REAL Monto
    }
    SENIA {
        INTEGER SeniaId PK
        REAL Monto
        INTEGER Activo "1 = Disponible, 0 = Aplicada"
    }

    DIA ||--o{ JORNADA_DOCTOR : "incluye"
    DOCTOR ||--o{ JORNADA_DOCTOR : "registra"
    DIA ||--o{ GASTO_JORNADA : "registra"
    CATEGORIA_GASTO ||--o{ GASTO_JORNADA : "clasifica"
```

---

## 4. Decisiones técnicas y reglas de negocio

1. **Borrado lógico (Soft Delete) en catálogos:**
   `Doctor` y `CategoriaGasto` utilizan un flag `Activo` en lugar de eliminarse físicamente. Esto evita romper la integridad referencial y garantiza que los reportes históricos sigan reflejando jornadas y gastos pasados, mientras oculta los registros inactivos en nuevas cargas.

2. **Modelo centrado en la jornada (`Dia`):**
   Toda la operación diaria gira en torno a la fecha (`YYYY-MM-DD`). La recaudación total del día se calcula agregando la actividad de los doctores registrados en esa jornada, y la ganancia neta descuenta los egresos diarios.

3. **Discriminación por medio de pago y caja:**
   Tanto los ingresos por doctor (`Efectivo`, `Transferencia`, `Seña`) como los gastos (`SeDescuentaCaja`) distinguen el flujo físico de caja del flujo bancario/virtual, permitiendo calcular en tiempo real el **Saldo Efectivo en Caja** y la **Ganancia Neta**.

4. **Ciclo de vida de señas (`Senia`):**
   Las señas de pacientes se registran de forma independiente y permanecen activas hasta que se vinculan a la jornada de un doctor, momento en el que pasan a estado consumido para evitar reutilizaciones accidentales.

5. **Separación de proyecto de pruebas (`WinAppConsultorio.Tests`):**
   La suite en **xUnit** valida reglas del dominio, cálculos financieros y operaciones del repositorio de datos de forma aislada respecto a la capa WinForms.

---

## 5. Módulos de la interfaz

- **Acceso (`LoginForm`):** Pantalla inicial de bloqueo local previa al ingreso al sistema.
- **Ingreso Diario (`DailyEntryControl`):** Carga y edición de doctores, medios de pago, gastos, señas aplicadas y notas de la jornada.
- **Vista de Mes (`MonthViewControl`):** Calendario mensual interactivo que diferencia días futuros, días con actividad y días sin registrar, con navegación directa al ingreso diario.
- **Gestión de Doctores (`DoctorManagementControl` / `DoctorManagementForm`):** Métricas acumuladas por profesional y ABM con baja lógica.
- **Reporte de Gastos (`ExpensesControl` / `CategoryManagementForm`):** Consolidado por categoría en un rango de fechas y administración de categorías.
- **Histórico Global (`HistoryControl`):** Resumen anual en 12 tarjetas mensuales con acceso directo al calendario de cada mes.
- **Gestión de Señas (`SeniasControl` / `SeniaEditForm`):** Alta, edición y seguimiento de señas activas y aplicadas.
