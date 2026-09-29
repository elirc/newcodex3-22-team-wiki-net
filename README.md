# 22. Team Wiki with Version History (.NET + React)

ASP.NET Core and React TypeScript clone for nested wiki pages, immutable revisions, diff/restore workflows, page permissions, and full-text search.

## What is inside

- Minimal API with page tree traversal, revision creation, simple diff output, restore, permissions, and ranked search.
- React UI showing nested pages, markdown revisions, and restore/diff actions.
- Docs covering revision schemas, recursive CTEs, text diffing, and Postgres full-text search.

## Production architecture

- Store `pages` as mutable metadata and `page_revisions` as immutable content snapshots.
- Query nested page trees with recursive CTEs.
- Implement permissions as page ACLs with inherited workspace defaults.
- Use Postgres `tsvector`, `ts_rank`, and trigram search for discoverability.
