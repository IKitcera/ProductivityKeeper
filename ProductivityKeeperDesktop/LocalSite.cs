using Microsoft.Web.WebView2.Core;

namespace ProductivityKeeperDesktop;

/// <summary>
/// Serves the built Angular client from disk at http://keeper.localhost, so the page
/// (and the timer in it) loads even with no internet. *.localhost counts as a secure
/// context in Chromium, and it is a real http origin the API can allow in CORS.
/// Unknown paths fall back to index.html, so client routes like /focus work.
/// </summary>
internal sealed class LocalSite
{
    public const string Origin = "http://keeper.localhost";

    private readonly string _root;

    private static readonly Dictionary<string, string> Mime = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".mjs"] = "text/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".json"] = "application/json; charset=utf-8",
        [".webmanifest"] = "application/manifest+json",
        [".svg"] = "image/svg+xml",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".ico"] = "image/x-icon",
        [".woff"] = "font/woff",
        [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf",
        [".txt"] = "text/plain; charset=utf-8",
        [".map"] = "application/json",
    };

    public LocalSite(string root)
    {
        _root = Path.GetFullPath(root);
    }

    public bool HasClient => File.Exists(Path.Combine(_root, "index.html"));

    public string Root => _root;

    public void Attach(CoreWebView2 web)
    {
        web.AddWebResourceRequestedFilter(Origin + "/*", CoreWebView2WebResourceContext.All);
        web.WebResourceRequested += (_, e) => e.Response = Respond(web.Environment, e.Request.Uri);
    }

    private CoreWebView2WebResourceResponse Respond(CoreWebView2Environment env, string uri)
    {
        var path = Uri.TryCreate(uri, UriKind.Absolute, out var u) ? Uri.UnescapeDataString(u.AbsolutePath) : "/";
        var file = Resolve(path);

        if (file == null)
        {
            return env.CreateWebResourceResponse(null, 404, "Not Found", "Content-Type: text/plain");
        }

        var ext = Path.GetExtension(file);
        var type = Mime.GetValueOrDefault(ext, "application/octet-stream");
        // index.html must never be cached, so a new build shows up on the next start
        var cache = ext.Equals(".html", StringComparison.OrdinalIgnoreCase) ? "no-cache" : "max-age=3600";
        var stream = new MemoryStream(File.ReadAllBytes(file));
        return env.CreateWebResourceResponse(stream, 200, "OK",
            $"Content-Type: {type}\r\nCache-Control: {cache}\r\nAccess-Control-Allow-Origin: {Origin}");
    }

    private string? Resolve(string urlPath)
    {
        // No service worker here: files already come from disk, and its own fetches
        // would bypass this handler and fail offline. A 404 makes Angular skip it.
        if (urlPath.EndsWith("ngsw-worker.js", StringComparison.OrdinalIgnoreCase) ||
            urlPath.EndsWith("safety-worker.js", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var relative = urlPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(_root, relative));

        // never leave the web root
        if (!full.StartsWith(_root, StringComparison.OrdinalIgnoreCase)) return null;

        if (File.Exists(full)) return full;

        // client-side route (no extension) -> the app shell
        if (string.IsNullOrEmpty(Path.GetExtension(full)))
        {
            var index = Path.Combine(_root, "index.html");
            return File.Exists(index) ? index : null;
        }
        return null;
    }
}
