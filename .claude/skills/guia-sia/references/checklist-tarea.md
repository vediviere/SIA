# Checklist para validar una tarea de Jira

Cada punto se marca como ✅, ⚠️ o ❌ y lleva su evidencia (archivo y sección, `ruta:línea` o clave de Jira).

## 1. Definition of Ready (`docs/onboarding/DEFINITION_OF_READY.md`)
- [ ] Tiene descripción y objetivo claros.
- [ ] Tiene criterios de aceptación verificables.
- [ ] Tiene épica asignada, y la épica corresponde al servicio o al área: consultar las épicas en Jira (`issuetype = Epic`); el prefijo y la épica deben ser coherentes.
- [ ] El alcance es limitado; lo que queda fuera se dice explícitamente.
- [ ] Tiene responsable: el dueño del módulo. Se identifica por quién ha llevado las tareas recientes de ese servicio en Jira.
- [ ] Tiene las dependencias identificadas, con su clave y prefijo (por ejemplo, `SIA-159 (NOTIF-01)`).
- [ ] Tiene etiquetas relevantes y el nivel indicado (`Junior-frendly`, `Senior-Review` o `Senior-only`).
- [ ] No contradice las reglas de arquitectura.
- [ ] **Tarea funcional:** indica actor, flujo, resultado esperado, reglas de negocio aplicables y servicio.
- [ ] **Tarea técnica:** indica área, riesgo, regla relacionada y criterios técnicos.

## 2. Nivel de riesgo (`docs/onboarding/TEAM_WORK_RULES.md` §8 y §9)
Responder las 10 preguntas de §8:
- ¿afecta varios servicios?
- ¿hay un patrón previo?
- ¿toca contratos, eventos, seguridad, multi-tenancy, infraestructura u ownership de datos?

Si toca una zona de alto impacto (CLAUDE.md, "Zonas de alto impacto"), la tarea **no** puede ser `Junior-frendly` sin revisión senior.

## 3. Formato del equipo
- Título: `PREFIJO-NN — Título en infinitivo`, con raya larga.
- Secciones: contexto, `## Alcance`, `## Criterios de aceptación` y `## Dependencias`.
- Los criterios incluyen "Se agregan pruebas" y "Las pruebas existentes permanecen verdes" cuando hay código.
- **Prefijo único.** Buscar el `PREFIJO-NN` en tres lugares:
  - títulos de Jira (`summary ~ "PREFIJO-NN"`);
  - texto de Jira (`text ~ "PREFIJO-NN"`, que incluye descripciones y comentarios);
  - el repo, en nombres de archivo y contenido, sobre todo `src/**/Docs/` y `docs/`. Los PLAN-XX también se numeran por documento.
- Los nombres de etiquetas existentes se respetan tal cual, incluida la ortografía de `Junior-frendly`. No se inventan etiquetas.

## 4. Contra la documentación (subagente `yacatecuhtli-el-guia`)
- [ ] El servicio dueño coincide con lo que dicen los PLAN, los ADR y `docs/decisions/`.
- [ ] Las reglas de negocio citadas existen y dicen lo que la tarea afirma (por ejemplo, el número de RN y su contenido).
- [ ] No contradice una decisión vigente (`DEC-*`) ni un ADR.
- [ ] Si el documento funcional y la tarea difieren, se señala qué fuente manda.
- [ ] Si la tarea cambia un flujo, un contrato o una regla, incluye actualizar la documentación (DoD §11).

## 5. Contra el código (subagente `yacatecuhtli-el-guia`)
- [ ] Cada clase, evento, endpoint o archivo citado existe en la rama base (`develop`) o en la rama de la dependencia indicada.
- [ ] **Eventos:** se publican de verdad (hay caso de uso que los emite y registro en `Program.cs`), no solo existe el contrato.
- [ ] El patrón de referencia propuesto existe y es del mismo servicio, o se justifica por qué es de otro.
- [ ] La deuda técnica de `CLAUDE.md` que la tarea toca está considerada: no la amplía.
- [ ] No exige comunicación entre servicios fuera de contratos o eventos (Reglas 2 a 4).

## 6. Sprint y prioridad
- [ ] Si entra al sprint, cumple la DoR. Si no, queda en el backlog con su motivo.
- [ ] Si depende de algo que está en otra rama o sin integrar, se dice cuál.
