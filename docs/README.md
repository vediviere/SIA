# Documentación de SIA — índice

Punto de entrada a la documentación del proyecto. Antes de proponer, crear tareas o afirmar que algo "no existe" o "no está decidido", ubica aquí los documentos del tema y **léelos completos**.

La skill `guia-sia` (`.claude/skills/guia-sia/`) usa este índice. Si agregas o renombras un documento, actualiza este archivo.

## Orden de autoridad
Si dos fuentes se contradicen, manda la de mayor autoridad y, dentro del mismo nivel, la más reciente. La contradicción se reporta para corregirla.

1. **Decisiones:** [registro de decisiones](decisions/README.md) (`DEC-NNN`) y ADRs de `architecture/`.
2. **Reglas:** [reglas de arquitectura](architecture/ARCHITECTURE_RULES.md) y [onboarding](onboarding/README.md) (DoR, DoD, reglas del equipo).
3. **Documentación funcional de cada servicio:** `src/**/Docs/*.md` (PLAN, Paso, WORK, SEC).
4. **Patrones obligatorios y deuda técnica conocida:** [`CLAUDE.md`](../CLAUDE.md).

## Gobierno y arquitectura
| Tema | Documento |
| --- | --- |
| Reglas de arquitectura (1–10) | [ARCHITECTURE_RULES.md](architecture/ARCHITECTURE_RULES.md) |
| Mapa de servicios | [SERVICE_MAP.md](architecture/SERVICE_MAP.md) |
| Revisión de la propuesta de carga en Workflow | [ADR-01](architecture/ADR-01-workflow-review-process.md) |
| Vínculo cuenta–perfil de staff y `X-Service-Key` entre servicios | [ADR-02](architecture/ADR-02-staff-account-link.md) |
| Filtro global de tenant (`ITenantOwned`, `TenantScope`) y RLS | [ADR-03](architecture/ADR-03-tenant-query-filters.md) |
| Documentos oficiales: PDF al descargar, foto de datos, membretes por vigencia | [ADR-04](architecture/ADR-04-official-documents-generation.md) |
| Decisiones acotadas (`DEC-NNN`) | [decisions/README.md](decisions/README.md) |

## Forma de trabajo
| Tema | Documento |
| --- | --- |
| Onboarding técnico | [TECHNICAL_ONBOARDING.md](onboarding/TECHNICAL_ONBOARDING.md) |
| Juniors, seniors, líder técnico; `junior-friendly` / `senior-only`; escalamiento | [TEAM_WORK_RULES.md](onboarding/TEAM_WORK_RULES.md) |
| Definition of Ready | [DEFINITION_OF_READY.md](onboarding/DEFINITION_OF_READY.md) |
| Definition of Done | [DEFINITION_OF_DONE.md](onboarding/DEFINITION_OF_DONE.md) |
| Puertos locales | [LOCAL_PORTS.md](onboarding/LOCAL_PORTS.md) |

## Gateways y BFFs
| Tema | Documento |
| --- | --- |
| PublicGateway: responsabilidad | [README](../src/gateways/SIA.PublicGateway/Docs/README.md) |
| GW-01 Ruta PublicGateway → AdminBff | [GW-01](../src/gateways/SIA.PublicGateway/Docs/GW-01-PublicGateway-AdminBff.md) |
| GW-03 Integración de TeacherBff | [GW-03](<../src/gateways/SIA.PublicGateway/Docs/GW-03 Integración de TeacherBff.md>) |
| BFF-01 Estándar base de AdminBff | [Bff-01](../src/bff/SIA.AdminBff/Docs/Bff-01-Definir-standar-base-AdminBff.md) |

## Documentación por servicio
| Servicio | Documentos |
| --- | --- |
| **Identity** | [README](../src/services/SIA.IdentityService/SIA.IdentityService.Api/Docs/README.md) · [PLAN-01-01 Ingresar a SIA](../src/services/SIA.IdentityService/SIA.IdentityService.Api/Docs/PLAN-01-01-Ingresar-SIA.md) · [PLAN-01-03 Modelo de planeación (vista AdminBff)](../src/services/SIA.IdentityService/SIA.IdentityService.Api/Docs/PLAN-01-03-Modelo-Planeacion-Academica.md) |
| **Tenancy** | [README](../src/services/SIA.TenancyService/SIA.TenancyService.Api/Docs/README.md) · [Modelo inicial Tenant / InstituteCode](../src/services/SIA.TenancyService/SIA.TenancyService.Api/Docs/ModeloFuncionalInicialTenantInstituteCode.md) |
| **Academic** | [README](../src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/README.md) · [PLAN-01-04 Periodo escolar](../src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/PLAN-01-04-Consultar-Periodo-Escolar.md) · [PLAN-01-05 Plan de estudios](../src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/PLAN-01-05-Cargar-Plan-Estudios.md) · [PLAN-05 Catálogo de etiquetas (CompetencyTag)](../src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/PLAN-05-Crear-Etiquetas-TagCompetency.md) · [PLAN-05 Etiquetas de materias](../src/services/SIA.AcademicService/SIA.AcademicService.Api/Docs/PLAN-05-EtiquetasMaterias.md) |
| **AcademicStaff** | [README](../src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/README.md) · [PLAN-01-02 Seleccionar programa educativo](../src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/PLAN-01-02-Seleccionar-Programa-Educativo.md) · [PLAN-05 Etiquetas de docentes](../src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/PLAN-05-EtiquetasDocentes.md) · [PLAN-11 Vínculo cuenta–perfil de staff](../src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/PLAN-11-Vinculo-Cuenta-Perfil-Staff.md) |
| **Scheduling** | [README](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/README.md) · [PLAN-01-03 Modelo de planeación](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-03-Modelo-Planeacion-Academica.md) · [PLAN-01-06 Grupos](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-06-Definir-Grupos.md) · [PLAN-01-07 Seleccionar docente](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-07-Seleccionar-docente.md) · [PLAN-01-08 Verificar docente](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-08-Verificar-docente.md) · [PLAN-01-09 Asignar materia](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-09-Asignar-materia-docente.md) · [PLAN-01-10 Horas frente a grupo](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-10-Asignar-horas-frente-grupo.md) · [PLAN-01-11 Actividades de apoyo](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-11-Seleccionar-actividades-apoyo-docencia.md) · [PLAN-01-12 Horas de apoyo](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-12-Asignar-horas-apoyo.md) · [PLAN-01-13 Registrar propuesta](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-13-Registrar-propuesta-Carga-Academica-SIA.md) · [PLAN-01-14 Enviar propuesta a Coordinación](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-01-14-Enviar-propuesta-coordinacion-academica.md) · [PLAN-05 Tutores de grupo](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-05-TutoresGrupos.md) · [PLAN-06 Consumo de carga aprobada](<../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-06-Definir reglas de consulta y consumo de carga académica aprobada.md>) · [PLAN-07 Prueba vertical, segundo tramo](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-07-Prueba-vertical-segundo-tramo-PR-001.md) · [PLAN-08 Compatibilidad etiqueta–materia–docente](../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-08-ReglaFuncional-compatibilidad-etiqueta-materia-docente.md) · [Paso-25 Generar carga académica](<../src/services/SIA.SchedulingService/SIA.SchedulingService.Api/Docs/Paso-25-Generar-carga-académica.md>) |
| **Workflow** | [PR-001 Paso-20 Propuestas pendientes](<../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/PR-001-Paso-20-Recibir-notificación-propuestas-pendientes.md>) · [PLAN-03 Paso-21 Revisión y retrabajo](<../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/PLAN-03-Paso-21-Reglas-funcionales-revisión-retrabajo-propuesta-carga-académica.md>) · [PLAN-03 Paso-22 Observaciones](../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/PLAN-03-Paso-22-Registrar-observaciones-requeridas.md) · [PLAN-03 Paso-23 Regreso para ajustes](../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/PLAN-03-Paso-23-Enviar-propuesta-regreso-para-ajustes.md) · [Paso-24 Aprobar carga](<../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/Paso-24-Aprobar-carga-académica.md>) · [WORK-05 Consultas de revisión](<../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/WORK-05-Implementar consultas de procesos de revisión.md>) · [SEC-01 JWT y aislamiento tenant](<../src/services/SIA.WorkflowService/SIA.WorkflowService.Api/Docs/SEC-01-JWT-Authentication -Tenant-Isolation-WorkflowService.md>) |
| **Notifications** | [WORK-02 Recepción inicial de la propuesta en revisión](../src/services/SIA.NotificationsService/SIA.NotificationsService.Api/Docs/WORK-02-Recepcion-inicial-propuesta-revision.md) · [Paso-26 Estatus de propuesta aprobada](../src/services/SIA.NotificationsService/SIA.NotificationsService.Api/Docs/Paso-26-Actualizar-estatus-propuesta-aprobada.md) |
| **Documents** | [README: réplicas, membretes, documentos](../src/services/SIA.DocumentsService/SIA.DocumentsService.Api/Docs/README.md) |
| **Reporting** | [PLAN-09 Documento oficial de carga aprobada](<../src/services/SIA.ReportingService/SIA.ReportingService.Api/Docs/Plan_09_Documento_oficial_carga_académica_aprobada.md>) · [PLAN-10 Indicadores iniciales de carga](../src/services/SIA.ReportingService/SIA.ReportingService.Api/Docs/PLAN-10-Definir_indicadores_iniciales_carga_academica.md) |
| **SchoolControl** | [README](../src/services/SIA.SchoolControlService/SIA.SchoolControlService.Api/Docs/README.md) · [Modelo inicial Student / Matrícula](../src/services/SIA.SchoolControlService/SIA.SchoolControlService.Api/Docs/ModeloFuncionalInicialStudentMatricula.md) |

## Temas transversales: dónde buscar
| Tema | Dónde |
| --- | --- |
| Flujo PR-001 (planeación y carga docente) | PLAN-01-xx de Scheduling, Paso-20 a 24 de Workflow, Paso-25 de Scheduling, Paso-26 y WORK-02 de Notifications, PLAN-06, PLAN-07, PLAN-09 |
| Etiquetas de competencia | PLAN-05 de Academic (catálogo y materias), PLAN-05 de AcademicStaff (docentes), PLAN-08 de Scheduling (compatibilidad), [DEC-002](decisions/DEC-002-dueno-catalogo-etiquetas.md) |
| Multi-tenancy | ADR-03, SEC-01, README de cada servicio |
| Réplicas locales alimentadas por eventos | README de Documents, ADR-04 §6, PLAN-10, [DEC-001](decisions/DEC-001-jefe-division-en-notificaciones.md), [DEC-003](decisions/DEC-003-evento-division-head-updated.md), [DEC-005](decisions/DEC-005-datos-evento-carga-oficializada.md), [DEC-006](decisions/DEC-006-copia-local-materias-scheduling.md) |
| Horas de la carga académica | PLAN-01-10 (clase), PLAN-01-11 y PLAN-01-12 (apoyo), PLAN-10 RF-01, [DEC-006](decisions/DEC-006-copia-local-materias-scheduling.md), [DEC-007](decisions/DEC-007-horas-carga-calculadas.md) |
| Cuentas, roles y perfil de staff | README de Identity, PLAN-11, ADR-02 |
| Contraseñas | README de Identity § Política de contraseñas, [DEC-004](decisions/DEC-004-politica-contrasenas-identity.md) |

**Numeración de pasos:** los `Paso-XX` de los documentos del repo no coinciden con la numeración del BPMN original en PDF; lo corrige SIA-199 (GOV-02). Cita el paso por su nombre además del número.
