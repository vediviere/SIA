---
name: guia-sia
description: Guía y árbitro de la documentación y las decisiones de SIA (ADR, PLAN, Paso-XX, reglas del equipo, DoR/DoD, registro de decisiones y Jira). Úsala SIEMPRE antes de crear, editar o validar una tarea de Jira, antes de proponer un diseño u opciones entre servicios, antes de afirmar que algo "falta", "no existe" o "no está decidido", y al revisar código para proponer un cambio. Úsala también para registrar una decisión que se acaba de tomar. Modos consultar, validar-tarea y registrar-decision.
argument-hint: "consultar <tema> | validar-tarea <SIA-NNN o borrador> | registrar-decision <decisión>"
---

Petición: **$ARGUMENTS**

Esta skill existe porque varias tareas se crearon con errores por leer la documentación de forma parcial:
- prefijos repetidos (PLAN-11);
- conceptos dados por "no decididos" cuando un PLAN ya los asignaba (catálogo de etiquetas);
- tareas apoyadas en un evento que nadie publica (`DivisionHeadUpdatedIntegrationEvent`).

El objetivo es que toda afirmación sobre el proyecto tenga una fuente y que las decisiones queden escritas.

## Reglas comunes a todos los modos
- **Fuentes y autoridad:** las define `.claude/agents/yacatecuhtli-el-guia.md`. El índice de temas está en `docs/README.md` y las decisiones en `docs/decisions/`.
- **Delegar la lectura:** encarga la lectura de documentos y código al subagente `yacatecuhtli-el-guia`. Pásale el tema, los servicios y los conceptos (en español y en inglés), y la pregunta concreta. Así la lectura completa no llena el contexto principal.
- **Jira:** lo consultas tú, no el subagente. Si no tienes acceso a Jira, dilo en "Qué no revisé".
- **Citas:** cada afirmación lleva archivo y sección (o `ruta:línea`, o la clave de Jira).
- **Verificado contra inferido:** sepáralos siempre y di qué no revisaste.
- **Búsquedas vacías:** una búsqueda sin resultados no prueba nada; usa sinónimos y lee los documentos del área.
- **Cambios:** esta skill no modifica código. Solo escribe en `docs/decisions/` y `docs/README.md` (modo `registrar-decision`).

## Modo `consultar <tema>`
1. Lanza `yacatecuhtli-el-guia` con el tema.
2. Busca en Jira tareas y comentarios del tema: `text ~ "<término>"` y `summary ~ "<término>"`. Revisa los comentarios de las tareas clave, porque ahí suelen quedar decisiones.
3. Une ambas respuestas con el formato del subagente y agrega una sección `## Jira`.
4. **Decisiones sin registrar:** si una decisión solo está en Jira o en la conversación y no en `docs/`, señálala y propón registrarla con `registrar-decision`.

## Modo `validar-tarea <SIA-NNN o borrador>`
Lee la tarea completa (descripción, épica, etiquetas, responsable y comentarios) y revisa cada punto de [references/checklist-tarea.md](references/checklist-tarea.md). Lanza `yacatecuhtli-el-guia` para los puntos de documentación y de código.

Entrega:
```
## Veredicto: ✅ lista | ⚠️ ajustes | ❌ contradice documentación o decisiones
## Hallazgos
| # | Punto del checklist | Estado | Evidencia (fuente) | Corrección propuesta |
## Qué no revisé
```

No edites la tarea en Jira: propón el texto corregido y espera la confirmación, salvo que el usuario ya haya pedido corregirla.

## Modo `registrar-decision <decisión>`
1. **Confirma qué se decidió.** Necesitas:
   - quién lo decidió y cuándo;
   - la fuente: tarea, comentario o conversación;
   - las alternativas descartadas.

   Si falta algo de esto, pregúntalo; no lo inventes.
2. **Revisa el registro existente.** Lanza `yacatecuhtli-el-guia` para comprobar que la decisión no contradice un ADR, una regla o una decisión vigente.
   - Si **reemplaza** a otra, marca la anterior como `Reemplazada por DEC-NNN`.
   - Si contradice un ADR o una regla de arquitectura, **detente**: eso es un ADR nuevo y lo revisa el líder técnico.
3. **Escribe la decisión.**
   - Número: siguiente libre en `docs/decisions/`.
   - Plantilla: la de `docs/decisions/README.md`.
   - Nombre del archivo: `DEC-NNN-<descripcion-con-guiones>.md`.
   - Agrégala a la tabla de `docs/decisions/README.md` y, si abre un tema nuevo, a `docs/README.md`.
4. **Enlaza los documentos afectados.** Si la decisión cambia lo que dice un PLAN o un README, propón el cambio a ese documento. No lo reescribas sin confirmación.
5. **Entrega.** Los cambios van por rama y PR a `develop`, como cualquier cambio de documentación.

## Cuándo usar ADR y cuándo DEC
- **ADR:** decisión de arquitectura transversal, como un patrón compartido, seguridad, multi-tenancy o la integración entre servicios. Va en `docs/architecture/ADR-NN-*.md`.
- **DEC:** decisión acotada de diseño, de alcance o funcional. Ejemplos: qué evento se consume, quién es dueño de un concepto, qué queda fuera de una tarea, o una aclaración de una regla de negocio.
