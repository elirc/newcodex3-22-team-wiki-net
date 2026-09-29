var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var pages = new List<Page>
{
    new("pg-root", null, "Engineering Handbook", new[] { "admin", "editor" }),
    new("pg-api", "pg-root", "API Standards", new[] { "admin", "editor" }),
    new("pg-oncall", "pg-root", "On-call Runbook", new[] { "admin", "editor", "viewer" })
};
var revisions = new List<PageRevision>
{
    new("rev-1", "pg-api", 1, "Use problem details for API errors.", "u-ada", DateTimeOffset.UtcNow.AddDays(-3)),
    new("rev-2", "pg-api", 2, "Use problem details for API errors.\nDocument pagination contracts.", "u-grace", DateTimeOffset.UtcNow.AddDays(-1)),
    new("rev-3", "pg-oncall", 1, "Escalate incidents after fifteen minutes.", "u-katherine", DateTimeOffset.UtcNow.AddHours(-8))
};

app.MapGet("/api/pages/tree", () => Results.Ok(BuildTree(null)));

app.MapGet("/api/pages/{pageId}", (string pageId, string role) =>
{
    var page = pages.FirstOrDefault(item => item.Id == pageId);
    if (page is null) return Results.NotFound();
    if (!page.AllowedRoles.Contains(role)) return Results.Forbid();
    var latest = revisions.Where(item => item.PageId == pageId).MaxBy(item => item.Version);
    return Results.Ok(new PageDetail(page, latest, revisions.Where(item => item.PageId == pageId).OrderByDescending(item => item.Version)));
});

app.MapPost("/api/pages/{pageId}/revisions", (string pageId, SaveRevisionRequest request) =>
{
    var page = pages.FirstOrDefault(item => item.Id == pageId);
    if (page is null) return Results.NotFound();
    if (!page.AllowedRoles.Contains(request.Role)) return Results.Forbid();

    var nextVersion = revisions.Where(item => item.PageId == pageId).Select(item => item.Version).DefaultIfEmpty(0).Max() + 1;
    var revision = new PageRevision($"rev-{revisions.Count + 1}", pageId, nextVersion, request.Markdown, request.AuthorId, DateTimeOffset.UtcNow);
    revisions.Add(revision);
    return Results.Created($"/api/pages/{pageId}/revisions/{revision.Version}", revision);
});

app.MapGet("/api/pages/{pageId}/diff", (string pageId, int from, int to) =>
{
    var left = revisions.FirstOrDefault(item => item.PageId == pageId && item.Version == from);
    var right = revisions.FirstOrDefault(item => item.PageId == pageId && item.Version == to);
    return left is null || right is null ? Results.NotFound() : Results.Ok(DiffLines(left.Markdown, right.Markdown));
});

app.MapPost("/api/pages/{pageId}/restore/{version:int}", (string pageId, int version, RestoreRequest request) =>
{
    var source = revisions.FirstOrDefault(item => item.PageId == pageId && item.Version == version);
    if (source is null) return Results.NotFound();
    var nextVersion = revisions.Where(item => item.PageId == pageId).Max(item => item.Version) + 1;
    var restored = new PageRevision($"rev-{revisions.Count + 1}", pageId, nextVersion, source.Markdown, request.AuthorId, DateTimeOffset.UtcNow);
    revisions.Add(restored);
    return Results.Ok(restored);
});

app.MapGet("/api/search", (string q) =>
{
    var terms = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var results = revisions
        .GroupBy(item => item.PageId)
        .Select(group => group.MaxBy(item => item.Version)!)
        .Select(revision => new SearchResult(revision.PageId, pages.First(page => page.Id == revision.PageId).Title, terms.Count(term => revision.Markdown.Contains(term, StringComparison.OrdinalIgnoreCase))))
        .Where(result => result.Score > 0)
        .OrderByDescending(result => result.Score);
    return Results.Ok(results);
});

app.Run();

IReadOnlyList<PageNode> BuildTree(string? parentId) =>
    pages.Where(page => page.ParentId == parentId)
        .Select(page => new PageNode(page.Id, page.Title, BuildTree(page.Id)))
        .ToArray();

static IReadOnlyList<DiffLine> DiffLines(string left, string right)
{
    var a = left.Split('\n');
    var b = right.Split('\n');
    var max = Math.Max(a.Length, b.Length);
    return Enumerable.Range(0, max)
        .Where(index => (index >= a.Length ? "" : a[index]) != (index >= b.Length ? "" : b[index]))
        .Select(index => new DiffLine(index + 1, index < a.Length ? a[index] : null, index < b.Length ? b[index] : null))
        .ToArray();
}

record Page(string Id, string? ParentId, string Title, string[] AllowedRoles);
record PageRevision(string Id, string PageId, int Version, string Markdown, string AuthorId, DateTimeOffset CreatedAt);
record PageNode(string Id, string Title, IReadOnlyList<PageNode> Children);
record PageDetail(Page Page, PageRevision? Latest, IEnumerable<PageRevision> History);
record SaveRevisionRequest(string Markdown, string AuthorId, string Role);
record RestoreRequest(string AuthorId);
record SearchResult(string PageId, string Title, int Score);
record DiffLine(int Line, string? Before, string? After);
