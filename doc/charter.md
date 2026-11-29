# MerDiff — Project Charter

Nov 28, 2026 · @Bill Gauvey

## Purpose

MerDiff is a web-based tool that shows what changed between two versions of a Mermaid diagram as a rendered, visual diff instead of a text diff.

Mermaid diagrams live in source control as text, so reviewers today compare line diffs and mentally re-render the chart. A reordered edge or renamed node looks like noise in a text diff, and a real structural change can hide in it. MerDiff renders both versions and highlights added, removed and changed nodes and edges directly on the diagram.

The tool accepts its two versions from three places: two files on the local file system, two revisions of a file in a local Git repository, and two revisions of a file in a remote repository the user has been granted access to.

## Objectives and success criteria

MerDiff succeeds when a reviewer can tell what changed in a Mermaid diagram at a glance, from any of the three sources, without reading the text diff.

| Objective | Success criterion |
| --- | --- |
| Semantic, not textual, comparison | In flowcharts, reordering lines or whitespace with no structural change reports zero differences; in sequence diagrams, participant order and whitespace are ignored but message order is significant |
| Clear visual highlighting | Added, removed and modified nodes and edges are each shown in a distinct, legend-backed style on the rendered diagram |
| Three input modes | File system, local repo and remote repo each produce a diff from the same comparison engine |
| Broad diagram coverage | Flowchart and sequence diagrams fully supported in v1; class, state and ER diagrams in v1.x |
| Responsive on real diagrams | A 200-node flowchart diffs and renders in under 2 seconds in a current browser |
| Secure remote access | Remote repos are read only with the user's own granted credentials; no tokens stored in plain text |

## Scope

Version 1 covers a web UI, a Mermaid-aware comparison engine, and the three input modes named in the project brief.

**In scope**

- **Web-based UI**: pick two versions, view side-by-side and overlay diff modes, toggle the change legend, zoom and pan
- **File System input**: select or drag in two `.mmd` / `.md` files; Markdown files offer a choice of embedded Mermaid blocks
- **Local Repo input**: browse a local Git repository, select a file, pick two commits, branches or tags (including the working copy)
- **Remote Repo input**: connect to a remote repository with granted permissions (GitHub and Azure DevOps first), select a file and two revisions
- **Diff engine**: parse each version to a graph model, match nodes and edges by ID and label, classify each as added, removed, modified or unchanged
- **Export**: save the highlighted diff as SVG or PNG, and a change summary as Markdown

**Out of scope for v1**

- Editing or merging diagrams inside MerDiff
- Three-way diffs and merge-conflict resolution
- Non-Mermaid diagram formats (PlantUML, draw.io, Visio)
- Write access to any repository: MerDiff never commits, pushes or comments
- Pull-request integration (a bot or extension) — a candidate for a later phase

## Deliverables

| Deliverable | Description | Location |
| --- | --- | --- |
| Diff engine library | Parser-to-graph model plus matching and classification, with unit tests on a fixture set of diagram pairs | `src/` |
| Web application | UI for the three input modes and the visual diff views | `src/` |
| Local repo access | Read-only Git history via LibGit2Sharp, inside the locally run server (no separate service) | `src/` |
| Remote repo connectors | Read-only connectors for GitHub and Azure DevOps using user-granted tokens | `src/` |
| Test suite | Unit, integration and visual-regression tests, run in CI | `test/` |
| Documentation | Architecture overview, user guide, contributor guide, [design decisions](design-decisions.md) and this charter | `doc/` |
| CI/CD pipeline | GitHub Actions: build, test and pack the `dotnet tool` on every push; publish to NuGet on tagged releases (container image deferred to the hosted phase) | repo root |

## Approach and architecture

One shared comparison core (parse to a graph, match, classify, render) sits behind all three input modes, so each mode only has to fetch two versions of text.

&#91;embedded content: MerDiff architecture · 3 inputs, 1 shared core\]

The diff runs on the graph model, not the text, which is why reordered lines report no change. MerDiff is local-first: a .NET 10 Blazor Server app shipped as a `dotnet tool`, bound to 127.0.0.1, so the server can read local Git history directly. See [design decisions](design-decisions.md) for the full v1 design.

## Milestones and phasing

Delivery runs in four phases, each closed by a gate, and ends with the v1 release.

&#91;embedded content: Delivery roadmap · 4 phases, 4 gates\]

Class, state and ER diagram support and pull-request integration follow as v1.x work after the release.

## Stakeholders and roles

| Role | Who | Responsibility |
| --- | --- | --- |
| Project sponsor and owner | @Bill Gauvey | Approves scope, priorities and releases |
| Architect and lead developer | @Bill Gauvey | Architecture, diff engine design, code review |
| Contributors | Deferred until Gate 1 | Feature work, tests, documentation |
| Primary users | Engineers, architects and reviewers who keep Mermaid diagrams in source control | Use the tool, report issues, shape priorities |
| Repository providers | GitHub, Azure DevOps | Supply the APIs and auth used by remote connectors |

## Assumptions, constraints and dependencies

**Assumptions**

- Diagrams are valid Mermaid that the official Mermaid renderer can draw
- Users already have read access to the remote repositories they want to compare
- Most diagrams of interest are flowcharts and sequence diagrams

**Constraints**

- Web-based UI, usable in current Chromium, Firefox and Safari
- Read-only access to every source; nothing is written back to a repository
- File-system and local-repo content stays on the user's machine

**Dependencies**

- Mermaid.js for rendering (bundled and pinned; MerDiff parses with its own C# parser)
- LibGit2Sharp for local Git history
- GitHub and Azure DevOps REST APIs and their OAuth or personal-access-token flows

## Risks and mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Our own parser falls behind Mermaid syntax | High | Declared supported subset; explicit "unsupported syntax at line N" errors; fallback to unhighlighted side-by-side plus text diff; pinned Mermaid version with regression fixtures |
| Node matching is ambiguous when IDs change but labels stay (or the reverse) | High | Match on ID first, then exact label, one-to-one only (shown as "renamed"); fuzzy matching and UI overrides in v1.x |
| Layout shifts between versions make highlights hard to follow | Medium | Overlay mode renders one union diagram with removed elements as ghosts; side-by-side with synced pan and zoom; change-list panel with click-to-focus |
| Browsers cannot read a local Git repo directly | Medium | Local-first Blazor Server app reads Git on the user's machine; bound to 127.0.0.1 with a per-launch token |
| Remote tokens leak or are over-scoped | High | Request read-only scopes; keep tokens in memory only in v1 (OS keychain in v1.x); never log them; don't reuse write-scoped Git/`gh` credentials |
| Scope creep toward editing and merging | Medium | Out-of-scope list in this charter; changes go through the owner |

## Open questions and approval

All resolved on Nov 28, 2026. See [design decisions](design-decisions.md).

- [x] Tech stack: .NET 10 Blazor Server; own C# parser; Mermaid.js for rendering only
- [x] Local Repo mode: no separate service; the locally run Blazor Server app reads Git via LibGit2Sharp
- [x] Remote providers beyond GitHub and Azure DevOps: GitLab and Bitbucket in v1.x
- [x] Hosting model: local-first `dotnet tool` for v1; hosted site and container in a later phase
- [x] Licence: MIT
- [x] Contributors and target dates: deferred until Gate 1

**Approval**

| Role | Name | Decision | Date |
| --- | --- | --- | --- |
| Project sponsor | @Bill Gauvey |  |  |
