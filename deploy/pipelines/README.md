# Pipelines de SIA

Los pipelines son **zona de alto impacto** ([TEAM_WORK_RULES](../../docs/onboarding/TEAM_WORK_RULES.md)): cualquier cambio necesita plan y revisión del líder técnico.

## CI (Integración Continua) — CI-01 / SIA-138

- **Archivo:** [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml) (GitHub Actions). GitHub exige que viva en `.github/workflows/`; esta carpeta solo lo documenta.
- **Cuándo corre:**
  - En cada Pull Request hacia `develop`. Un commit nuevo en el PR cancela la corrida anterior.
  - En cada `push` a `develop` (después del merge).
  - A mano desde la pestaña *Actions* (`workflow_dispatch`).
- **Qué hace** (job `Build y pruebas`, `ubuntu-latest`, .NET 10):

  ```
  Restore → Build (Release) → Test (solución completa) → Resultado
  ```

  El Build usa `-warnaserror`: **cualquier advertencia de compilación rompe CI** (DoD: "no genera advertencias nuevas"). La línea base es 0 advertencias en Release (2026-12-06).

  Si un paso falla, el job termina en rojo. Los resultados `.trx` se publican como artefacto `test-results` (14 días), incluso cuando las pruebas fallan.
- **Secretos:** ninguno. El workflow solo tiene permiso de lectura del repositorio.
- **Infraestructura:** ninguna. Las pruebas usan EF Core InMemory o SQLite en memoria y `WebApplicationFactory`. Las que mencionan `UseSqlServer("…ModelOnly…")` solo construyen el modelo y no se conectan. MassTransit no necesita un RabbitMQ disponible para que las pruebas pasen.

## Reproducirlo en local

Ejecuta lo mismo que CI antes de abrir el PR:

```bash
dotnet restore SIA.Platform.slnx
dotnet build SIA.Platform.slnx --configuration Release --no-restore -warnaserror
dotnet test SIA.Platform.slnx --configuration Release --no-build
```

No hace falta levantar Docker, SQL Server ni RabbitMQ.

## Si CI falla

1. Abre el job en la pestaña *Checks* del PR y busca el primer paso en rojo.
2. **Build:** si es una advertencia (`warning CS…` convertida en error), corrígela; no la silencies con `NoWarn` sin acordarlo en revisión. Si es un error, casi siempre es un error de compilación en un proyecto que no abriste. Por ejemplo, cambiaste una interfaz y no actualizaste un fake de `Tests/`. Compila la solución completa, no solo tu servicio.
3. **Test:** descarga el artefacto `test-results` o lee el log del paso. Reproduce en local con `dotnet test` sobre el proyecto que falló.
4. Si funciona en Windows y falla en CI, revisa mayúsculas y minúsculas en rutas y nombres de archivo: el runner es Linux.
5. No desactives ni omitas pruebas para que CI pase. Si una prueba es inestable, repórtala en Jira.

## Pendiente

- Hacer obligatorio el check `Build y pruebas` en la protección de la rama `develop`. Se activará cuando CI esté en verde sobre `develop` (requiere SCHED-25 / SIA-203).