// Fetch URLs that someone else named, such as a user or a model. Pass your own as arguments.
using Switchknife.SafeFetch;

string[] urls = args.Length > 0 ? args :
[
    "file:///etc/passwd",
    "http://127.0.0.1/admin",
    "http://169.254.169.254/latest/meta-data/",
    "http://[::1]/",
    "http://10.0.0.1/",
    "http://localhost/",
    "http://someone@example.com/",
    "https://example.com:8443/",
];

using var http = new HttpClient(GuardedFetcher.CreateHandler());
var fetcher = new GuardedFetcher(http);

foreach (var url in urls)
{
    var page = await fetcher.FetchAsync(new Uri(url), CancellationToken.None);
    var detail = page.Ok ? ReadableText.Extract(page.Body!, maxChars: 60).ReplaceLineEndings(" ") : page.Detail; // derive: keeps one output line short
    Console.WriteLine($"{page.Outcome,-8} {url,-42} {detail}");
}
