# Registro de decisiones (DEC)

Este registro guarda las decisiones acotadas de diseño, alcance o funcionales que no ameritan un ADR. Hasta ahora muchas quedaban solo en comentarios de Jira o en conversaciones, y por eso se repetían discusiones o se creaban tareas que contradecían lo ya decidido.

## Cuándo usar ADR y cuándo DEC
- **ADR** (`docs/architecture/ADR-NN-*.md`): decisión de arquitectura transversal, como un patrón compartido, seguridad, multi-tenancy o una estrategia de integración entre servicios. La revisa el líder técnico.
- **DEC** (`docs/decisions/DEC-NNN-*.md`): decisión acotada. Ejemplos: qué evento se consume para un caso, quién es dueño de un concepto, qué queda fuera de una tarea o una aclaración de una regla de negocio.

Una DEC **no puede** contradecir un ADR ni las [reglas de arquitectura](../architecture/ARCHITECTURE_RULES.md). Si hace falta, se escribe un ADR nuevo.

Para registrar una decisión se puede usar la skill `guia-sia` en modo `registrar-decision`.

## Decisiones

| Id | Decisión | Fecha | Estado | Tareas |
| --- | --- | --- | --- | --- |
| [DEC-001](DEC-001-jefe-division-en-notificaciones.md) | NotificationsService obtiene `DivisionHeadId → PersonId` del evento de alta de AcademicStaff | 2026-12-06 | Vigente | SIA-188 |
| [DEC-002](DEC-002-dueno-catalogo-etiquetas.md) | El catálogo de etiquetas de competencia y su asociación con materias pertenecen a AcademicService | 2026-12-06 | Vigente | SIA-200 |
| [DEC-003](DEC-003-evento-division-head-updated.md) | No usar `DivisionHeadUpdated` ni `CoordinatorUpdated` en consumidores nuevos: no se publican | 2026-12-06 | Vigente | SIA-188 |
| [DEC-004](DEC-004-politica-contrasenas-identity.md) | Política de contraseñas de IdentityService: 8–128 caracteres, mayúscula, minúscula, dígito y símbolo; sin repetir la anterior | 2026-12-06 | Vigente | SIA-134 |
| [DEC-005](DEC-005-datos-evento-carga-oficializada.md) | El evento de carga oficializada no lleva créditos ni horas teóricas y prácticas: cada consumidor los toma de AcademicService | 2026-12-13 | Vigente | SIA-204, SIA-181, SIA-179 |
| [DEC-006](DEC-006-copia-local-materias-scheduling.md) | SchedulingService conoce los créditos de las materias con una copia local alimentada por los eventos de AcademicService | 2026-12-13 | Vigente | SIA-208, SIA-204 |
| [DEC-007](DEC-007-horas-carga-calculadas.md) | SchedulingService calcula las horas de la carga académica; nadie las escribe al crearla ni al editarla | 2026-12-13 | Vigente | SIA-205, SIA-208, SIA-209 |

## Plantilla

Archivo `DEC-NNN-<descripcion-con-guiones>.md`, con el siguiente número libre:

```markdown
# DEC-NNN — <Decisión en una línea>

- **Fecha:** AAAA-MM-DD
- **Decidió:** <rol o persona: líder técnico, Product Owner…>
- **Estado:** Vigente | Reemplazada por DEC-NNN | Revocada
- **Fuente:** <tarea de Jira, comentario, reunión>
- **Tareas relacionadas:** <SIA-NNN (PREFIJO-NN)>

## Contexto
<Qué problema había y por qué hubo que decidir.>

## Decisión
<Qué se decidió, en términos verificables.>

## Alternativas descartadas
- <Alternativa>: <por qué no>.

## Consecuencias
<Qué cambia, qué queda pendiente y qué documentos se actualizan.>

## Referencias
- `<ruta del documento o código>` § <sección>
```

Si una decisión se reemplaza, no se borra: se cambia su estado y se enlaza la nueva.
