using System.Text.Json;
using System.Text.Json.Serialization;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;

namespace SIA.DocumentsService.Infrastructure.Documents;

/// <summary>
/// JSON de la foto de datos. Los enums van como texto para que la foto sea legible y no dependa de valores numéricos.
/// Al leer, los constructores de los registros vuelven a validar los datos.
/// </summary>
public sealed class DocumentDataJsonSerializer : IDocumentDataSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false
    };

    public string Serialize(AcademicLoadDocumentData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        return JsonSerializer.Serialize(data, Options);
    }

    public AcademicLoadDocumentData Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("La foto de datos está vacía.", nameof(json));
        }

        var data = JsonSerializer.Deserialize<AcademicLoadDocumentData>(json, Options)
            ?? throw new InvalidOperationException("La foto de datos no se pudo leer.");

        if (data.SchemaVersion > AcademicLoadDocumentData.CurrentSchemaVersion)
        {
            throw new InvalidOperationException($"La foto de datos usa la versión {data.SchemaVersion}, que este servicio no conoce.");
        }

        return data;
    }
}
