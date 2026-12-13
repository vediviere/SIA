# DEC-005 — El evento de carga oficializada no lleva créditos ni horas teóricas y prácticas

- **Fecha:** 2026-12-13
- **Decidió:** líder técnico
- **Estado:** Vigente
- **Fuente:** SIA-204 (SCHED-26), descripción y comentario del 2026-12-13
- **Tareas relacionadas:** SIA-204 (SCHED-26), SIA-181 (DOC-02), SIA-179 (REPORT-02)

## Contexto
SIA-204 publica un evento por cada carga académica oficializada, que consumen DocumentsService (oficio) y ReportingService (indicadores). PLAN-10 (RF-13) pedía incluir los créditos de cada materia, y ADR-04 (§6.3), además, las horas teóricas y prácticas.

SchedulingService no guarda esos datos: de cada materia asignada solo conserva `SubjectId`, el grupo y las horas de clase. Pertenecen a AcademicService, que ya los publica en `SubjectCreatedIntegrationEvent` y `SubjectUpdatedIntegrationEvent`.

## Decisión
1. El evento de carga oficializada no incluye créditos, horas teóricas ni horas prácticas. Por materia lleva `SubjectId`, nombre del grupo y horas de clase.
2. El consumidor que necesite esos datos los toma de los eventos de materias de AcademicService y los guarda en una copia local, como ya hace DocumentsService con `SubjectReference`.
3. La versión de la carga es el `ReviewVersion` de la propuesta aprobada. Es distinta de `Version`, que es la versión del contrato.

Las reglas de cálculo de PLAN-10 no cambian: las horas clase se siguen obteniendo de los créditos (RF-01).

## Alternativas descartadas
- **Que Scheduling copie los créditos y las horas para incluirlos en el evento:** publicaría datos que no le pertenecen. Es el mismo motivo por el que ADR-04 (§6.4) descartó incluir los nombres.

## Consecuencias
- Se corrigen PLAN-10 (RF-11, RF-13 y sección 14) y ADR-04 (§6.3).
- DocumentsService no cambia: ya copia los tres datos.
- **Pendiente:**
  - **Créditos en ReportingService:** no tiene copia local de materias y su proyección guarda las horas de clase de la carga, no los créditos. Para cumplir RF-01 necesita esa copia. Si se prefiere usar las horas de clase, hay que cambiar RF-01 con la Product Owner.
  - **Horas de clase por materia en SchedulingService:** `AcademicOffering.ClassHours` se crea en 0 y ningún caso de uso llama a `AssignClassHours`. Mientras no se registren, el evento llevaría 0 horas en cada materia. Se resuelve en SIA-208, según [DEC-006](DEC-006-copia-local-materias-scheduling.md).

## Referencias
- `docs/architecture/ADR-04-official-documents-generation.md` § 6
- `src/services/SIA.ReportingService/SIA.ReportingService.Api/Docs/PLAN-10-Definir_indicadores_iniciales_carga_academica.md` RF-01, RF-11, RF-13 y sección 14
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-10-Asignar-horas-frente-grupo.md`
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Domain/Entities/Academics/AcademicOffering.cs`
- `src/services/SIA.DocumentsService/SIA.DocumentsService.Domain/References/SubjectReference.cs`
- `src/services/SIA.ReportingService/SIA.ReportingService.Domain/Entities/ApprovedAcademicLoad.cs`
