# DEC-002 — El catálogo de etiquetas de competencia y su asociación con materias pertenecen a AcademicService

- **Fecha:** 2026-12-06 (registro); la decisión ya estaba en la documentación funcional
- **Decidió:** documentación funcional PLAN-05 y PLAN-08; confirmado por el líder técnico
- **Estado:** Vigente
- **Fuente:** documentos PLAN-05 de AcademicService y AcademicStaffService, y PLAN-08 de SchedulingService
- **Tareas relacionadas:** SIA-200 (ACAD-24), SIA-161 (BFF-06), SIA-199 (GOV-02)

## Contexto
Durante la revisión del modelo relacional de PR-001 se trató el dueño del catálogo `CompetencyTag` como "pendiente de decidir", aunque los documentos funcionales ya lo asignaban. Se registra aquí para que no vuelva a tratarse como abierto.

## Decisión
- **AcademicService** es dueño del catálogo `CompetencyTag` y de la asociación materia–etiqueta (`SubjectCompetencies`, con `Weight` de 1 a 3, asociada a `Subject`).
- **AcademicStaffService** es dueño de las competencias de cada docente (`TeacherCompetency`), que referencian etiquetas del catálogo.
- **SchedulingService** calcula la compatibilidad docente–materia (PLAN-08) consultando esa información mediante contratos. PLAN-08 no fija si es por eventos o por consulta; el diseño del contrato se revisa en SIA-200.

## Alternativas descartadas
Ninguna registrada. La asignación viene de los documentos funcionales.

## Consecuencias
- El catálogo y la asociación no están implementados todavía (SIA-200).
- Hasta entonces, `TeacherCompetency.CompetencyId` referencia un catálogo que no existe, y la compatibilidad de PLAN-08 no se puede calcular.

## Referencias
- `src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/PLAN-05-Crear-Etiquetas-TagCompetency.md`
- `src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/PLAN-05-EtiquetasMaterias.md`
- `src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/PLAN-05-EtiquetasDocentes.md`
- `src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-08-ReglaFuncional-compatibilidad-etiqueta-materia-docente.md`
