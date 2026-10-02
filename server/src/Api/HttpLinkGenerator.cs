public class HttpContextLinkGenerator {
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly LinkGenerator _linkGen;

    public HttpContextLinkGenerator(
        IHttpContextAccessor httpContextAccessor,
        LinkGenerator linkGen) {
        _httpContextAccessor = httpContextAccessor;
        _linkGen = linkGen;
    }

    public string? GetLink(string action, object values) {
        _ensureHttpContext();
        var link = _linkGen.GetUriByAction(
            _httpContextAccessor.HttpContext!,
            action: action,
            values: values
        );

        return link;
    }

    public string? GetLinkAbsolute(string action, object values) {
        _ensureHttpContext();
        var link = _linkGen.GetUriByAction(
            _httpContextAccessor.HttpContext!,
            action: action,
            values: values,
            scheme: Uri.UriSchemeHttps
        );

        return link;
    }

    public string? GetUriByAction(string? action = null, string? controller = null, object? values = null, string? scheme = null, HostString? host = null, PathString? pathBase = null, FragmentString fragment = default(FragmentString), LinkOptions? options = null) {
        _ensureHttpContext();
        var link = _linkGen.GetUriByAction(
            _httpContextAccessor.HttpContext!,
            action, controller, values, scheme, host, pathBase, fragment, options
            );

        return link;
    }

    private void _ensureHttpContext() {
        if (_httpContextAccessor.HttpContext is null) {
            throw new InvalidOperationException("HttpContext is null");
        }
    }
}