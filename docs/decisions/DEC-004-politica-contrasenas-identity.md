# DEC-004 — Política de contraseñas de IdentityService: 8–128 caracteres con composición y sin repetir la anterior

- **Fecha:** 2026-12-06
- **Decidió:** líder técnico, al iniciar SIA-134
- **Estado:** Vigente
- **Fuente:** SIA-134 (IDENT-19). El criterio "requisitos definidos por SIA" no tenía reglas escritas en ningún documento.
- **Tareas relacionadas:** SIA-134 (IDENT-19)

## Contexto
SIA-134 pide una política única de contraseñas que valide "longitud mínima y los requisitos definidos por SIA". Esos requisitos no estaban definidos: el PLAN-01-01 solo dice "Validar contraseñas", y el README de IdentityService, los ADR y Jira no fijan reglas. Los cinco flujos que crean o cambian contraseñas solo validaban que no vinieran vacías.

## Decisión
`PasswordPolicy` (IdentityService, capa Application) exige:
- de 8 a 128 caracteres;
- al menos una mayúscula, una minúscula, un dígito y un símbolo (cualquier carácter que no sea letra, dígito, espacio ni carácter de control).

Además, en el cambio de contraseña y en la contraseña inicial, la nueva debe ser distinta de la actual o de la provisional.

La política se aplica en el autorregistro, la contraseña inicial, el cambio de contraseña, el alta de personal y el aprovisionamiento inicial. No se aplica al iniciar sesión, para que las cuentas anteriores sigan entrando. Si una contraseña no cumple, el servicio responde `400` con las reglas incumplidas, sin incluir la contraseña.

## Alternativas descartadas
- **Solo longitud (12–128) sin composición, como recomienda NIST:** se prefirió la composición clásica porque es la más conocida para los usuarios institucionales.
- **Longitud de 12 o más y composición:** se descartó por ser la más estricta para el primer acceso.

## Consecuencias
- Si `Provisioning:TemporaryPassword` (User Secrets o variables de entorno) no cumple la política, IdentityService no arranca. Cada desarrollador debe revisar su valor local.
- Las cuentas existentes con contraseñas que no cumplen siguen funcionando hasta su próximo cambio.
- Cambiar estas reglas requiere una DEC nueva y actualizar `PasswordPolicy`, sus pruebas y el README de IdentityService.

## Referencias
- `src/services/SIA.IdentityService/SIA.IdentityService.Application/Common/Security/PasswordPolicy.cs`
- `src/services/SIA.IdentityService/SIA.IdentityService.Api/Docs/README.md` § Política de contraseñas (IDENT-19)
- `src/services/SIA.IdentityService/SIA.IdentityService.Api/Docs/PLAN-01-01-Ingresar-SIA.md` ("Validar contraseñas")
