# Team Wiki Upskill Notes

## Core patterns

- Keep page metadata mutable and page revisions immutable.
- Restore by creating a new revision from an old revision, not by rewriting history.
- Use recursive CTEs to fetch nested page trees.
- Use `tsvector` columns and `ts_rank` for ranked full-text search.
- Combine workspace roles with page-specific ACLs for permissions.

## Production checklist

- Unique version number per page.
- Audit restore events.
- Sanitize rendered markdown.
- Search index refreshed when a new revision is saved.
- Permission checks on both page reads and search results.

## Interview prompts

- Why are immutable revisions easier to reason about?
- How do recursive CTEs help with nested pages?
- What is the difference between a diff view and a restore action?
- How would you hide restricted pages from search?
