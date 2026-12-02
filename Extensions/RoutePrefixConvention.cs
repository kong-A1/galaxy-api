using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Routing;

namespace galaxy_api.Extensions;

// เติม prefix (เช่น "api") นำหน้า route ของทุก controller
public class RoutePrefixConvention(string prefix) : IApplicationModelConvention
{
    private readonly AttributeRouteModel _prefix = new() { Template = prefix };

    public void Apply(ApplicationModel application)
    {
        var selectors = application.Controllers
            .SelectMany(c => c.Selectors)
            .Where(s => s.AttributeRouteModel is not null);

        foreach (var selector in selectors)
        {
            selector.AttributeRouteModel =
                AttributeRouteModel.CombineAttributeRouteModel(_prefix, selector.AttributeRouteModel);
        }
    }
}
