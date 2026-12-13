# DEC-006 — SchedulingService conoce los créditos de las materias con una copia local alimentada por eventos

- **Fecha:** 2026-12-13
- **Decidió:** líder técnico
- **Estado:** Vigente
- **Fuente:** conversación con el líder técnico, resumida en el comentario de SIA-204 del 2026-12-13
- **Tareas relacionadas:** SIA-208 (SCHED-29), SIA-204 (SCHED-26)

## Contexto
Las horas de clase de una materia son sus créditos (PLAN-10, RF-01) y las determina SchedulingService al asignarla (PLAN-01-09 y PLAN-01-10). Hoy no puede hacerlo: de cada materia solo guarda `SubjectId` y no recibe ningún dato de AcademicService. Por eso `AcademicOffering.ClassHours` queda en 0.

## Decisión
1. SchedulingService guarda una copia local de las materias con sus créditos.
2. La copia se alimenta de `SubjectCreatedIntegrationEvent` y `SubjectUpdatedIntegrationEvent`, que AcademicService ya publica. Se sigue el patrón de `SubjectReference` en DocumentsService.
3. AcademicService sigue siendo el dueño de las materias. La copia guarda solo lo necesario para calcular las horas.

PLAN-01-09 y PLAN-01-10 piden no copiar la materia en SchedulingService. Esta decisión lo precisa: no se copia su información completa, pero sí los créditos.

## Alternativas descartadas
- **Consultar a AcademicService por HTTP al asignar:** si AcademicService no responde, no se podrían asignar materias.

## Consecuencias
- SchedulingService agrega una tabla y un consumidor. Se implementa en SIA-208.
- Asignar una materia que no está en la copia se rechaza con 409.
- **Pendiente:**
  - **Materias anteriores a la copia:** falta definir cómo se cargan. Hasta entonces no se podrían asignar.
  - **Cambio de créditos:** falta confirmar con la Product Owner si las asignaciones ya hechas conservan sus horas.

## Referencias
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-09-Asignar-materia-docente.md` § Persistencia
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-10-Asignar-horas-frente-grupo.md` § Persistencia
- `src/services/SIA.ReportingService/SIA.ReportingService.Api/Docs/PLAN-10-Definir_indicadores_iniciales_carga_academica.md` RF-01
- `src/services/SIA.DocumentsService/SIA.DocumentsService.Infrastructure/MessageBus/Consumers/References/SubjectReferenceConsumer.cs`
- [DEC-005](DEC-005-datos-evento-carga-oficializada.md)
