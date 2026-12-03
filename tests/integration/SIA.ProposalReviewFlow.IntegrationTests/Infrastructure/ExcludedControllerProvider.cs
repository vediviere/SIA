using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace SIA.ProposalReviewFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Quita del host de prueba los controllers indicados. Solo para defectos ajenos al flujo que impiden arrancar el
/// servicio; cada uso debe tener su bugfix abierto.
/// </summary>
public sealed class ExcludedControllerProvider : IApplicationFeatureProvider<ControllerFeature>
{
    private readonly HashSet<string> _controllerNames;

    public ExcludedControllerProvider(params string[] controllerNames)
    {
        _controllerNames = new HashSet<string>(controllerNames, StringComparer.Ordinal);
    }

    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (var controller in feature.Controllers.Where(controller => _controllerNames.Contains(controller.Name)).ToList())
        {
            feature.Controllers.Remove(controller);
        }
    }
}
