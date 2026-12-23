# Plantilla.AzureFunctions

Plantilla de Humanware para procesos en segundo plano sobre Dataverse. Reemplaza a los **WebJobs**
(continuos y triggered) y a las llamadas a Kudu.

- **.NET 10**, Azure Functions v4, modelo **isolated worker** (el modelo "in-process" deja de tener soporte en noviembre de 2026).
- **Dataverse** con `ServiceClient` (`Microsoft.PowerPlatform.Dataverse.Client`): maneja reintentos y throttling.
- **Credenciales centralizadas** en la tabla SQL compartida (mismo modelo que API.Web.US21): si cambia un
  client secret, se cambia en un solo lugar y la Function lo toma sola.
- **Sin claves en el código ni en el repo**: Service Bus y SQL con identidad administrada, clave maestra en Key Vault.

---

## 1. Crear un proyecto nuevo

```bash
# Una vez por máquina (o para actualizar la plantilla):
git clone https://github.com/DanielQuirozHW/Plantilla.AzureFunctions.git
dotnet new install ./Plantilla.AzureFunctions

# Cada proyecto nuevo:
dotnet new hw-func -n Cliente.Proceso
```

`-n` reemplaza `Plantilla.AzureFunctions` en carpetas, archivos, namespaces y workflows.
También aparece en Visual Studio > Nuevo proyecto, buscando "Humanware".

Para actualizar la plantilla: `git pull` en el clon y otra vez `dotnet new install ./Plantilla.AzureFunctions --force`.

## 2. Qué trae

| Carpeta / archivo | Para qué |
|---|---|
| `Funciones/ProcesarMensajeDataverse.cs` | Escucha la cola de Service Bus. **Reemplaza al WebJob continuo.** |
| `Funciones/TareaDiaria.cs` | Corre en un horario. **Reemplaza al WebJob triggered + Settings.job.** |
| `Funciones/Salud.cs` | `GET /api/salud` para monitoreo. |
| `Procesos/` | La lógica de negocio. Un proceso = una clase `IProceso`, elegida por nombre. |
| `Credenciales/` | Lee la tabla de credenciales y descifra el secreto. |
| `Dataverse/DataverseClientFactory.cs` | Un `ServiceClient` por cliente, con token de MSAL. |
| `host.json` | Timeout (2 h), concurrencia de Service Bus y renovación del lock. |
| `.github/workflows/` | CI (compila y testea) y Deploy (apagado hasta configurarlo). |
| `.github/dependabot.yml` | PR automáticos cuando hay versiones nuevas de paquetes. |
| `Directory.Packages.props` | Todas las versiones de paquetes en un solo lugar. |

### Flujo desde Dataverse

```
Plugin asíncrono (Plantilla.PluginDataverse)
  └─ pone humanware.proceso y humanware.cliente en SharedVariables
  └─ llama al Service Endpoint (formato JSON)
        └─ cola de Service Bus
              └─ ProcesarMensajeDataverse
                    └─ busca la credencial de humanware.cliente en SQL
                    └─ ejecuta el IProceso llamado humanware.proceso
```

Si el proceso falla, el mensaje vuelve a la cola y se reintenta. Después de "Max delivery count" intentos
(10 por defecto, se configura en la cola) pasa a la cola de mensajes muertos (dead-letter), donde se puede revisar.
Un mensaje inválido (formato incorrecto, proceso inexistente, cliente sin credencial) va directo a dead-letter.

> **Service Bus entrega "al menos una vez".** Un proceso puede recibir el mismo mensaje dos veces:
> escribirlo para que repetirlo no duplique nada (verificar antes de crear, Upsert, claves alternativas).

## 3. Agregar un proceso

1. Crear una clase en `Procesos/` que implemente `IProceso` (copiar `ProcesoEjemplo.cs`).
2. Registrarla en `Program.cs`: `procesos.Agregar<MiProceso>();`
3. En Dataverse, el paso del plugin lleva `MiProceso` (el `Nombre`) en la configuración no segura.

## 4. Correr en local

Requisitos: SDK de .NET 10, [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local),
[Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) y Azure CLI (`az login`).

1. Copiar `local.settings.example.json` a `local.settings.json` (está en `.gitignore`, nunca se sube).
2. Completar los valores. Con `Authentication=Active Directory Default` y `az login`, SQL usa tu usuario: no hace falta contraseña.
3. `func start` (o F5 en Visual Studio).

Para probar sin tocar producción: una cola de prueba en el mismo namespace (o el
[emulador de Service Bus](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)) y una credencial de un ambiente de test.

## 5. Configuración

| App setting | Ejemplo | Notas |
|---|---|---|
| `ServiceBus__fullyQualifiedNamespace` | `hw-bus.servicebus.windows.net` | Identidad administrada, sin SAS. |
| `Mensajes__Cola` | `dataverse-eventos` | |
| `Programacion__TareaDiaria` | `0 0 11 * * *` | NCRONTAB de 6 campos, **en UTC** (11 UTC = 8 AR). |
| `Programacion__Clientes` | `clienteA,clienteB` | Clientes para la tarea programada. |
| `Credenciales__ConnectionString` | `...;Authentication=Active Directory Managed Identity;` | Sin contraseña. |
| `Credenciales__Tabla` | `dbo.Credenciales` | |
| `Credenciales__CacheSegundos` | `300` | Tiempo máximo hasta tomar un secreto rotado. |
| `Credenciales__ClientePorDefecto` | | Si la app atiende a un solo cliente. |
| `ENCRYPTION_MASTER_KEY` | `@Microsoft.KeyVault(SecretUri=https://<kv>.vault.azure.net/secrets/<nombre>/)` | **Siempre** referencia a Key Vault. |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | | Logs y métricas. |

La app **no arranca** si falta la configuración de credenciales o la clave maestra (falla cerrado).

## 6. Preparar Azure (una vez por Function App)

1. **Function App** .NET 10 isolated. Puede ir en el App Service Plan existente o en Flex Consumption (solo Linux).
   En un plan dedicado, activar **Always On** para que los disparadores no se duerman.
2. **Identidad administrada** del sistema: activada.
3. Permisos de esa identidad:
   - Service Bus: rol **Azure Service Bus Data Receiver** sobre la cola (o el namespace).
   - Key Vault: rol **Key Vault Secrets User** (para la referencia de `ENCRYPTION_MASTER_KEY`).
   - SQL: crear el usuario y darle solo lectura sobre la tabla:
     ```sql
     CREATE USER [<nombre-de-la-function-app>] FROM EXTERNAL PROVIDER;
     GRANT SELECT ON dbo.Credenciales TO [<nombre-de-la-function-app>];
     ```
4. Cargar los app settings de la sección 5.

## 7. Publicar con GitHub Actions (opcional)

El workflow `Deploy` **no hace nada** hasta que se configure. Si falta algo, queda "skipped".

- **Test**: se publica solo con cada push a `main`.
- **Prod**: **solo a mano** (Actions > Deploy > Run workflow > `prod`) y solo desde `main`.
  En GitHub Free con repos privados no existe el paso de "aprobación"; el control es que solo quien
  tiene permiso de escritura en el repo puede apretar el botón.

Configuración (Settings > Secrets and variables > Actions):

| Tipo | Nombre | Valor |
|---|---|---|
| Variable | `DEPLOY_HABILITADO` | `true` (cualquier otro valor lo apaga) |
| Variable | `AZURE_FUNCTIONAPP_TEST` | Nombre de la Function App de test |
| Variable | `AZURE_FUNCTIONAPP_PROD` | Nombre de la Function App de prod |
| Variable | `AZURE_FUNCTIONAPP_SKU` | `flexconsumption` solo si es Flex; si no, no crearla |
| Secret | `AZURE_CLIENT_ID` | App registration usada para publicar |
| Secret | `AZURE_TENANT_ID` | |
| Secret | `AZURE_SUBSCRIPTION_ID` | |

La app registration se autentica por **OIDC**: en Entra ID > App registration > Certificates & secrets >
Federated credentials > GitHub Actions, entidad "Branch" = `main`. **No lleva client secret.**
Darle el rol **Website Contributor** solo sobre las Function Apps.

Costo: en repos privados, GitHub Free incluye 2.000 minutos por mes; un build + deploy usa unos 2 a 4.
Si se acaban, se desactiva el workflow (o `DEPLOY_HABILITADO` ≠ `true`) y se publica desde Visual Studio
(Publicar > Azure > Function App).

## 8. Límites a tener en cuenta

- **Timeout**: `host.json` lo fija en 2 horas. En plan dedicado o Flex se puede subir; un proceso que
  tarde más conviene partirlo en pasos (un mensaje por paso) o usar Durable Functions.
- **Lock de Service Bus**: se renueva solo hasta `maxAutoLockRenewalDuration` (2 h, igual que el timeout).
- **HTTP**: 230 segundos por respuesta como máximo. Para trabajos largos, encolar y responder 202.
- **Timer**: el horario es UTC. Si la app estaba detenida a esa hora, `IsPastDue` avisa.

## 9. Seguridad de las credenciales (pendiente: "Parte 2")

Hoy se lee el formato de cifrado actual (AES-CBC, compatible con HWAPortales y US21), con la clave maestra
en Key Vault. Está previsto mejorarlo en un proyecto aparte (AES-GCM con clave en Key Vault, secretos en
Key Vault, o eliminar los client secrets con identidad administrada como credencial federada).

Cuando se haga, se reemplaza **solo** `ISecretProtector` (o `ICredencialStore`) en
`Configuracion/ServiceCollectionExtensions.cs`. Las funciones y los procesos no cambian.
