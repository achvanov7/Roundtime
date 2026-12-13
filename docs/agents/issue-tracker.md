# GitHub Issues

Use the GitHub connector or `gh` for `achvanov7/Roundtime`.
Verify the target repository before creating an issue.

Publish specs and tickets as issues. When fetching a ticket, read its
body, labels, and comments. Post the reason for closing before closing it.

Link child tickets as sub-issues and record blockers with GitHub dependencies.
If unavailable, use `Part of #N` and `Blocked by: #N` in the issue body.
A ticket is unblocked when all its blockers are closed.

**PRs as a request surface: no.**

## Wayfinder

Use a `wayfinder:map` issue and label its children `wayfinder:research`,
`wayfinder:prototype`, `wayfinder:grilling`, or `wayfinder:task`.
Take the first open, unassigned, unblocked child in map order.
Assign it to the developer, comment with the answer, close it, and
link the outcome under `Decisions so far` on the map.
