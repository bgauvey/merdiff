# MerDiff — v1 Design Decisions

Nov 28, 2026 · Agreed in a design review with the project owner. This record settles the open questions in the [charter](charter.md) and adds detail the charter leaves open.

## Platform and packaging

- **Local-first.** Each user runs MerDiff on their own machine. A hosted public site is a later phase and would offer only File System and Remote modes.
- **Stack:** .NET 10 Blazor Web App with interactive server rendering. Mermaid.js is used **only for rendering**, through JS interop.
- **Distribution:** a `dotnet tool`, launched as `merdiff [path]`.
  - Kestrel binds to **127.0.0.1 only**, on a random free port, and opens the browser.
  - `path` sets the default repository for Local Repo mode.
  - A per-launch token in the URL keeps other local processes and sites out.
- **Offline:** a pinned copy of Mermaid.js is bundled in `wwwroot`. No CDN and no telemetry. Mermaid upgrades are deliberate, and the regression fixtures re-run on every upgrade.
- *As built:*
  - The package ID is `MerDiff`, version 0.1.0, with `RollForward=Major`.
  - The launch link's key is moved into an HttpOnly, `SameSite=Strict` cookie on the first visit.
  - Requests with any other `Host` are rejected, which blocks DNS rebinding.
  - The key is skipped in Development (`dotnet run`).
- **Container image:** deferred to the hosted phase.
- **Licence:** MIT.
- **CI:** GitHub Actions builds, tests and packs the tool on every push. Tagged releases publish to NuGet.

## Project structure

| Project | Contents |
| --- | --- |
| `src/MerDiff.Core` | Graph model, parsers, matcher, classifier, Mermaid source emitter. No ASP.NET dependency. |
| `src/MerDiff.Sources` | File System, local Git (LibGit2Sharp), GitHub and Azure DevOps connectors behind `IRemoteSource` |
| `src/MerDiff.Web` | Blazor UI and the rendering interop |
| `test/…` | Test projects split the same way |

Keeping the engine separate leaves room for a future CLI (`merdiff diff a.mmd b.mmd --md`) and a PR bot.

## Diff engine

### Parsing

- MerDiff has **its own C# parser** for a declared subset of flowchart and sequence syntax.
- Unsupported syntax produces an explicit `unsupported syntax at line N` error, never a silently wrong diff.
- Both sides are still rendered by Mermaid, so invalid Mermaid is reported too.

### Flowchart matching

- **Nodes:** matched by ID first. Leftover nodes are then paired by **exact label**, only where the pairing is one-to-one, and shown as **renamed**.
- **Edges:** identified by (source, target), with a counter for duplicate edges.

### Flowchart classification

| Difference | Reported as |
| --- | --- |
| Node label | modified |
| Node shape (`[ ]`, `( )`, `{ }`, …) | modified |
| Edge label, arrow type, line style (`-->`, `-.->`, `==>`) | modified |
| Node moved to a different subgraph | modified |
| Subgraph added, removed or renamed | its own element |
| `style`, `classDef`, `class`, `linkStyle` | **styling changed**, reported separately from structural changes |
| Direction (`LR` → `TD`) | one diagram-level note |
| Comments (`%%`), whitespace, line order | ignored |

### Sequence diagrams

- Participants are matched by ID. Participant order is ignored.
- Messages are an **ordered** list, aligned with longest common subsequence on (from, to, text, arrow). A moved message shows as removed in one place and added in another.
- `loop`, `alt` and `opt` blocks are compared as nested lists. Notes and activations are elements too.
- *As built (step 6):*
  - Between two aligned statements, an unmatched old and new statement of the same kind are paired as **modified**: messages between the same participants, notes over the same participants, blocks of the same kind. So a changed message text reads as one modified message.
  - Block branches (`else`/`and`/`option`) align by label, so inserting a branch doesn't shift the others.
  - Highlights are applied to Mermaid's SVG using the `data-id="i<n>"` tags Mermaid 12 draws. The parser computes the same index.
  - Sequence diagrams are shown side by side only; there is no overlay.

### Fallback

For unsupported diagram types (class, state, ER, others), or when one side fails to parse, MerDiff renders both sides **without highlights**. It shows a text diff and a banner explaining why.

## Rendering and UI

- **Flowchart highlights:** `classDef added/removed/modified` and `linkStyle` lines are added to the Mermaid source before rendering. MerDiff doesn't modify the generated SVG for flowcharts.
- **Sequence highlights:** the SVG is post-processed through JS interop, matching elements by order.
- **Overlay mode:** one **union diagram**, made of the new version plus the removed elements drawn as faded, dashed ghosts. It is laid out fresh, not pinned to the new version's positions.
- **Change styles:**
  - Colours: added green, removed red, modified amber, renamed blue, styling-only dotted outline.
  - Each change also carries a `+ − ~ →` badge, so colour is never the only signal.
  - Light and dark mode are followed, using Mermaid's matching theme.
- **Side-by-side:** pan and zoom are synced, with a toggle to unlink them.
- **Change-list panel:**
  - Changes are grouped as added, removed, modified, renamed and styling, with a count for each.
  - Clicking an entry pans and zooms to the element and pulses it.
  - The Markdown export uses the same list.
- **Markdown files with several Mermaid blocks:**
  - Blocks pair by position by default (block *n* on the left with block *n* on the right), with a dropdown on each side to change the pairing.
  - Blocks are labelled by their first line and the nearest preceding heading.
  - This applies in every input mode.

## Inputs

- **File System:** pick or drag in two `.mmd` / `.md` files.
- **Local Repo:**
  - The repo comes from the CLI `path`, a path box, or a recent-repos list. Files are picked from a tree of `.mmd` / `.md` files.
  - Each side offers: Working copy, Staged, branches, tags, and commits that touched the file, following renames like `git log --follow`.
  - Defaults are left = `HEAD`, right = Working copy.
  - A **changed files** view lists every Mermaid file that differs between two refs.
- **Remote:**
  - GitHub signs in with OAuth device flow (read-only) or a fine-grained PAT.
  - Azure DevOps uses a PAT with *Code (Read)* scope. Entra sign-in comes in v1.x.
  - Tokens are kept **in memory for the session only** in v1. OS keychain storage comes in v1.x.
  - Existing Git Credential Manager and `gh` tokens are **not** used, because they're usually write-scoped.
  - **Compare a PR:** paste a GitHub or Azure DevOps PR URL to see the changed Mermaid files, diffed base against head. It's read-only: no comments and no bot.
  - GitLab and Bitbucket come in v1.x as further `IRemoteSource` implementations.
  - *As built (step 7):*
    - Tokens and anonymous access to public GitHub repositories work.
    - **GitHub's OAuth device flow is pending.** It needs an OAuth App client ID registered by the project owner.
    - Pull requests compare the **merge base** with the head, which is what the providers show as "files changed".
    - Remote file history doesn't follow renames.

## Export

- **SVG / PNG:** the current view (side-by-side as one image, or overlay), with the legend.
- **Markdown:**
  - The change list, with a header naming both sources (file or ref, plus commit SHA).
  - The union diagram is embedded as a ```` ```mermaid ```` block, so the export renders in PR descriptions.

*As built (step 8):*

- Mermaid draws labels as SVG text (`htmlLabels: false`) everywhere, on screen and in exports.
  - Browsers won't export a canvas that has drawn HTML labels (`foreignObject`), so this is what makes PNG export work. It also keeps exported SVGs self-contained.
  - Labels that rely on HTML, such as Font Awesome icons or inline HTML tags, show as plain text.
- Sequence diagrams embed both versions in the Markdown export, because they have no overlay and their highlights can't be written in Mermaid text.

## Testing

- **Fixtures:** `test/fixtures/<type>/<case>/{old,new}.mmd` plus `expected.json` with the classified changes. xUnit runs one test per fixture folder.
- **Parser:** has its own unit tests.
- **Performance:** a test generates a 200-node flowchart. The engine target is well under 100 ms of the 2 s budget.
- **Visual regression:** Playwright screenshot tests are added once the side-by-side view exists.

## Build order

1. Flowchart engine and fixture harness (`MerDiff.Core`)
2. File System input
3. Side-by-side view and change-list panel
4. Local Repo
5. Overlay view
6. Sequence diagrams
7. Remote connectors (GitHub, then Azure DevOps) and Compare a PR
8. Export

## Deferred to v1.x or later

- Class, state and ER diagrams
- Fuzzy label matching and manual match overrides in the UI
- OS keychain token storage
- GitLab and Bitbucket connectors
- Entra sign-in for Azure DevOps
- Hosted site and container image
- Contributors and phase dates: deferred until Gate 1
