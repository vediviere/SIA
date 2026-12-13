# DEC-007 — SchedulingService calcula las horas de la carga académica; nadie las escribe

- **Fecha:** 2026-12-13
- **Decidió:** líder técnico
- **Estado:** Vigente
- **Fuente:** conversación con el líder técnico, resumida en el comentario de SIA-204 del 2026-12-13
- **Tareas relacionadas:** SIA-205 (SCHED-27), SIA-208 (SCHED-29), SIA-209 (BFF-10), SIA-166 (validación de horas)

## Contexto
Los totales de horas de clase y de apoyo de una carga tienen hoy dos orígenes que se sobrescriben:

- el cliente los envía al crear o editar la carga;
- SchedulingService los recalcula al asignar o quitar una materia o una actividad de apoyo.

Queda el valor del último que actúe, así que una edición puede reemplazar un total correcto. En SIA-166 quedó abierta la pregunta de si las horas se editan o se derivan. PLAN-01-10 pide una única fuente de verdad.

## Decisión
1. SchedulingService calcula siempre ambos totales: las horas de clase, con las materias asignadas; las de apoyo, con las actividades asignadas.
2. Ningún cliente envía esos totales al crear ni al editar una carga. Una carga nueva empieza en 0.
3. Las horas de cada actividad de apoyo las sigue asignando el Jefe de División (PLAN-01-12).

El cambio se hace en dos pasos:

- **Al editar:** en SIA-205, de inmediato.
- **Al crear:** en SIA-209, junto con asignar materias desde AdminBff. Si se quitara antes, las cargas creadas desde el frontend quedarían con 0 horas de clase.

## Alternativas descartadas
- **Enviar también las horas al editar desde AdminBff** (alcance anterior de SIA-205): mantiene los dos orígenes, y una edición podría reemplazar el total calculado.

## Consecuencias
- Cambian los contratos para crear y editar cargas. Hay que avisar a frontend en cada paso.
- Una carga sin materias ni actividades queda en 0 y no puede enviarse a revisión, como ya ocurre hoy.
- **Pendiente:** al terminar SIA-209, actualizar PLAN-07, que describe la creación de la carga con `classHours` y `supportHours`.

## Referencias
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-10-Asignar-horas-frente-grupo.md` § Comando
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-12-Asignar-horas-apoyo.md`
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-07-Prueba-vertical-segundo-tramo-PR-001.md`
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Application/Common/Services/AcademicLoads/AcademicLoadClassHoursCalculator.cs`
- [DEC-006](DEC-006-copia-local-materias-scheduling.md)
