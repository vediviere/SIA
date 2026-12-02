using SIA.DocumentsService.Domain.Documents;

namespace SIA.DocumentsService.Application.Interfaces.Documents;

/// <summary>
/// Convierte la foto de datos a texto para guardarla con cada versión del documento y la recupera para regenerarlo.
/// </summary>
public interface IDocumentDataSerializer
{
    string Serialize(AcademicLoadDocumentData data);

    AcademicLoadDocumentData Deserialize(string json);
}
