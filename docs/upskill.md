# Team Wiki (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `22-team-wiki` (repo `elirc/newcodex3-22-team-wiki`). The whole server is one file, [Program.cs](../server/Program.cs) (96 lines), with in-memory `List<T>` storage. Read it top to bottom, then work through the exercises.

## What Is Actually Here

- [TeamWiki.Api.csproj](../server/TeamWiki.Api.csproj) targets `net8.0` with the Web SDK and **no package references**: no EF Core, no Postgres, no diff library. `dotnet run --project server` should need only the .NET 8 SDK; this was not run.
- Seed data at [Program.cs](../server/Program.cs#L6-L17): 3 pages (a root and two children) and 3 revisions. `pg-root` has no revisions at all.
- "Permissions" are a per-page `AllowedRoles` string array, and the caller **supplies its own role** (query string on read, request body on save). There is no authentication.
- The React client ([App.tsx](../client/src/App.tsx)) is a static mock; it never calls the API.

The README describes the target production design (recursive CTEs, `tsvector` search, ACLs with inherited defaults). None of that is in this code; treat the README's "Production architecture" list as a roadmap.

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/pages/tree` | [L19](../server/Program.cs#L19), [L73-L76](../server/Program.cs#L73-L76) | Recursive in-memory tree of **all** pages, no role filter |
| `GET /api/pages/{pageId}?role=` | [L21-L28](../server/Program.cs#L21-L28) | 404 if missing, `Forbid()` if role not allowed, else latest revision + full history |
| `POST /api/pages/{pageId}/revisions` | [L30-L40](../server/Program.cs#L30-L40) | Same role list as reading; appends version max+1 |
| `GET /api/pages/{pageId}/diff?from=&to=` | [L42-L47](../server/Program.cs#L42-L47) | Positional line diff, no role check |
| `POST /api/pages/{pageId}/restore/{version}` | [L49-L57](../server/Program.cs#L49-L57) | Appends a copy of an old revision, no role check |
| `GET /api/search?q=` | [L59-L69](../server/Program.cs#L59-L69) | Counts matching terms in each page's latest revision, no role check |

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Storage | Prisma + Postgres, `@@unique([pageId, version])` | In-memory lists, no uniqueness guard |
| Revision content | Title + body + summary | Markdown only; titles live on `Page` and are not versioned |
| Current pointer | `Page.currentRevisionId` | None; "latest" is recomputed with `MaxBy(Version)` |
| Permissions | Per-user `PagePermission` rows, view/edit/own levels | Client-asserted role string; one list used for both view and edit |
| Restore | Goes through `updatePage` and its edit check | Separate endpoint with no check ([L49-L57](../server/Program.cs#L49-L57)) |
| Tree | Recursive CTE filtered by permission | In-memory recursion, unfiltered |
| Search | `tsvector`, `ts_rank`, `ts_headline`, permission join | Case-insensitive `Contains` per term; score = number of terms matched |
| Diff | `diffLines` (LCS-based) | Index-by-index comparison ([L78-L87](../server/Program.cs#L78-L87)) |
| Grant permissions | `PUT /:pageId/permissions` | Not implemented |

## Findings Worth Discussing

- **The role is a request parameter.** Anyone can send `role=admin`. This is a scaffold seam, but it is the first thing a reviewer must flag.
- **`Results.Forbid()` without authentication services.** `Program.cs` never calls `AddAuthentication`, and ASP.NET Core's forbid path needs an authentication scheme, so the two `Forbid()` calls ([L25](../server/Program.cs#L25), [L34](../server/Program.cs#L34)) are expected to throw at runtime and surface as 500 rather than 403. Not run; `Results.StatusCode(403)` or `Results.Problem(statusCode: 403)` avoids the dependency.
- **View equals edit.** `pg-oncall` allows `viewer`, and the save endpoint checks the same list, so a viewer can write revisions.
- **Leaky side doors.** Tree, diff, restore, and search ignore roles entirely, so restricted page titles and content are reachable without the page endpoint.
- **Positional diff.** Inserting one line at the top marks every following line as changed.
- **Thread safety.** `List<T>` is shared by concurrent requests; two saves can compute the same `nextVersion`, and ids come from `revisions.Count`.

## Exercises

Each exercise has a **Check** you can run against the code as it is (no `dotnet` needed).

1. **Find every authorization check.** Goal: list which endpoints check a role.
   **Check:** `grep -n "AllowedRoles.Contains" server/Program.cs` prints exactly 2 lines (25 and 34). The other four endpoints have none.

2. **Reproduce the diff.** Goal: predict `GET /api/pages/pg-api/diff?from=1&to=2`.
   **Check:** port of `DiffLines`: `node -e 'const d=(l,r)=>{const a=l.split("\n"),b=r.split("\n"),m=Math.max(a.length,b.length);return [...Array(m).keys()].filter(i=>(a[i]??"")!==(b[i]??"")).map(i=>({line:i+1,before:a[i]??null,after:b[i]??null}))};console.log(JSON.stringify(d("Use problem details for API errors.","Use problem details for API errors.\nDocument pagination contracts.")))'` prints `[{"line":2,"before":null,"after":"Document pagination contracts."}]`.

3. **Break the diff.** Goal: show the weakness of positional diffing.
   **Check:** with the same function, `d("A\nB\nC","X\nA\nB\nC").length` is `4`: one inserted line reports all four lines as changed. An LCS diff (like the TS twin's `diffLines`) reports one addition.

4. **Predict a search score.** Goal: what score does `q=API errors` give `pg-api`?
   **Check:** `node -e 'const t="API errors".split(" ");const md="Use problem details for API errors.\nDocument pagination contracts.";console.log(t.filter(x=>md.toLowerCase().includes(x.toLowerCase())).length)'` prints `2`. Then explain why `pg-root` can never appear (it has no revisions) and why page titles are not searched.

5. **Viewer writes.** Goal: show a `viewer` can save a revision.
   **Check:** `pg-oncall`'s `AllowedRoles` at [L10](../server/Program.cs#L10) includes `"viewer"`, and [L34](../server/Program.cs#L34) checks that same array for saves. Sketch the fix: separate `ViewRoles` and `EditRoles`.

6. **Restore semantics.** Goal: confirm restore appends instead of rewriting history.
   **Check:** [L53-L55](../server/Program.cs#L53-L55) computes `Max(Version) + 1` and calls `revisions.Add`; no existing record is replaced (records are immutable anyway). Restoring v1 of `pg-api` produces v3.

7. **UI wiring.** Goal: list which mock buttons do anything.
   **Check:** in [App.tsx](../client/src/App.tsx), "Restore this version" (L35) has no `onClick`; the history list (L41-L45) always shows `pg-api`'s two revisions whatever page is selected.

## Interview Prompts

- Why are immutable revisions easier to reason about than in-place edits?
- What is the difference between a diff view and a restore action, and which one needs an authorization check?
- Why is "role from the request" not authorization? What would you replace it with in ASP.NET Core (authentication handler + policy)?
- How would you hide restricted pages from search and from the tree?
- How would you move this to EF Core + Postgres with a recursive CTE for the tree?

## Production Checklist (not implemented here)

- Unique version per page enforced by the database.
- Server-derived identity and role; separate view and edit permissions.
- Authorization on tree, diff, restore, and search, not only on page reads.
- Audit restore events.
- Sanitize rendered Markdown.
- Real full-text index refreshed on each new revision.
