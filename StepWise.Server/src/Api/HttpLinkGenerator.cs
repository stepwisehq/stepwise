using Microsoft.Extensions.Options;
using StepWise.Configuration.Options;

public class HttpContextLinkGenerator(
    IHttpContextAccessor http,
    LinkGenerator links,
    IOptions<StepWiseOptions> options) {

    public string? GetLink(string action, object values) {
        _ensureHttpContext();
        var link = links.GetUriByAction(
            http.HttpContext!,
            action: action,
            values: values
        );

        return link;
    }

    public string? GetLinkAbsolute(string action, object values) {
        _ensureHttpContext();
        var link = links.GetUriByAction(
            http.HttpContext!,
            action: action,
            values: values,
            scheme: Uri.UriSchemeHttps
        );

        return link;
    }

    public string? GetUriByAction(string? action = null, string? controller = null, object? values = null, string? scheme = null, HostString? host = null, PathString? pathBase = null, FragmentString fragment = default(FragmentString), LinkOptions? options = null) {
        _ensureHttpContext();
        var link = links.GetUriByAction(
            http.HttpContext!,
            action, controller, values, scheme, host, pathBase, fragment, options
            );

        return link;
    }

    public string? GetUiUriByName(string endpointName, object values) {
        _ensureHttpContext();
        var baseUri = options.Value.UiBaseUrl;
        var pathBase = baseUri is null
            ? (PathString?)null
            : new PathString(PathString.FromUriComponent(baseUri).Value?.TrimEnd('/'));
        return links.GetUriByName(
            http.HttpContext!, endpointName, values,
            scheme: baseUri?.Scheme,
            host: baseUri is null ? null : HostString.FromUriComponent(baseUri.Authority),
            pathBase: pathBase);
    }

    private void _ensureHttpContext() {
        if (http.HttpContext is null) {
            throw new InvalidOperationException("HttpContext is null");
        }
    }
}
