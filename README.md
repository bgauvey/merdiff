# MerDiff

**A visual diff for Mermaid diagrams.** MerDiff renders two versions of a Mermaid diagram and highlights the nodes and edges that were added, removed or changed, right on the diagram, so you don't have to read a text diff and picture the chart in your head.

> **Status:** Flowchart diffs work end to end from the file system and from local Git repositories (any two of: working copy, staged, branches, tags and commits). Flowcharts get side-by-side and overlay views; sequence diagrams get side-by-side views. GitHub and Azure DevOps repositories and pull requests can be compared too, and results export as SVG, PNG or Markdown. It installs as a `dotnet tool`. A CI pipeline that publishes to NuGet comes next.

## Why

Mermaid diagrams are kept in source control as text, so reviewers usually compare line diffs. That causes two problems:

- **Noise.** If an edge moves to a different line or a node is reformatted, the text diff shows a change even though the diagram is the same.
- **Hidden changes.** A real structural change is easy to miss in a long line diff.

MerDiff parses each version into a graph and compares the graphs, not the text. If only line order or whitespace changed in a flowchart, it reports **zero differences**. (In sequence diagrams, message order is meaningful, so it is compared.)

## Features

- **Three ways to load the two versions**
  - **File System**: pick or drag in two `.mmd` or `.md` files. For Markdown files, you choose which embedded Mermaid block to compare.
  - **Local Repo**: browse a local Git repository, pick a file, then pick two commits, branches or tags. The working copy and the staged version count as choices too. You can also list every Mermaid file that changed between two refs.
  - **Remote Repo**: connect to a repository you already have access to (GitHub and Azure DevOps first), pick a file and two revisions, or paste a pull-request URL to compare its base and head.
- **Semantic diff engine**: matches nodes and edges by ID and then by exact label, and marks each one as *added*, *removed*, *modified*, *renamed* or *unchanged*. Styling-only changes are reported separately.
- **Visual diff views**: side-by-side (with synced pan and zoom) and overlay modes, a legend you can toggle, and a change list you can click to jump to any change.
- **Export**: save the highlighted diff as SVG or PNG, and save a summary of the changes as Markdown.

### Diagram support

| Diagram type | Planned for |
| --- | --- |
| Flowchart | v1 (done) |
| Sequence | v1 (done) |
| Class, State, ER | v1.x |

Diagram types that aren't supported yet are still shown side by side, without highlights, along with a text diff.

## How it works

All three input modes share a single comparison core. Each mode only has to fetch the two versions of the text.

```mermaid
flowchart LR
    FS[File System] --> Core
    LR[Local Repo<br/>via LibGit2Sharp] --> Core
    RR[Remote Repo<br/>GitHub / Azure DevOps] --> Core
    subgraph Core[Shared comparison core]
        direction LR
        P[Parse to graph] --> M[Match nodes & edges] --> C[Classify changes] --> R[Render highlighted diff]
    end
    Core --> UI[Web UI: side-by-side / overlay]
    Core --> X[Export: SVG, PNG, Markdown]
```

- MerDiff runs on your own machine. You launch it as a `dotnet tool` (`merdiff`), and it serves the UI on 127.0.0.1 only, behind a one-time key.
- Because the server is your machine, Local Repo mode reads Git history directly. There's no separate service.
- Remote Repo mode uses read-only connectors and the user's own credentials.
- It works offline. Mermaid.js is bundled with the tool, and nothing is sent to a CDN or to telemetry.

## Security and privacy

- **Read only, everywhere.** MerDiff never commits, pushes or posts comments.
- Remote connectors only send read requests, only to `api.github.com` or `dev.azure.com`. Tokens are kept in memory for the browser session only, never written to disk, and never logged. Public GitHub repositories work without a token.
- Content from the file system and from local repos stays on your machine. The app only listens on 127.0.0.1, refuses requests from other machines and other host names, and only answers the launch link's one-time key.
- MerDiff remembers recently opened repository paths (paths only) in a small file in your application-data folder.

## Not in scope for v1

- Editing or merging diagrams
- Three-way diffs and merge-conflict resolution
- Formats other than Mermaid (PlantUML, draw.io, Visio)
- Pull-request integration such as a bot or extension (a candidate for a later phase)

## Goals

- In flowcharts, reordering lines or changing whitespace, with no structural change, reports zero differences.
- A 200-node flowchart is diffed and rendered in under 2 seconds in a current browser.
- Works in current Chromium, Firefox and Safari.

## Install and run

MerDiff is a .NET tool. It needs the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) or newer.

Once a release is published: `dotnet tool install --global MerDiff`. Until then, or to try a local build, pack it and install it from the `artifacts` folder:

```sh
dotnet pack src/MerDiff.Web -c Release -o artifacts
dotnet tool install --global MerDiff --add-source ./artifacts
```

Then run it:

```sh
merdiff                      # start on the Files page
merdiff ~/source/my-repo     # open a repository in Repository mode
merdiff --port 5050          # use a fixed port instead of a free one
merdiff --no-browser         # just print the link
merdiff --help
```

MerDiff listens on `127.0.0.1` only, prints a link with a one-time key, and opens it in your browser. Only that link can use it: requests without the key are refused, so other programs and websites can't use the app. Press Ctrl+C to stop it.

To update or remove it: `dotnet tool update --global MerDiff --add-source ./artifacts` or `dotnet tool uninstall --global MerDiff`.

## Develop

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The SDK version is pinned in `global.json`.

```sh
dotnet build              # build the solution
dotnet test               # run the tests
dotnet run --project src/MerDiff.Web   # start on http://localhost:5073 (no key needed in Development)
dotnet run --project src/MerDiff.Web -- ~/source/my-repo   # start with a repository open
```

`tools/make-icons.py` regenerates the app and package icons from the same design as `src/MerDiff.Web/wwwroot/favicon.svg`.

## Tech stack

- **.NET 10** with a **Blazor Web App** that uses interactive server rendering, packaged as a `dotnet tool`
- Purpose-built **C# Mermaid parsers** for flowchart and sequence diagrams
- **Mermaid.js 12.4.0** (bundled in `wwwroot/lib/mermaid`, pinned; see its README) for rendering only, called through JS interop
- **LibGit2Sharp 0.32** for local Git history (read only)
- **xUnit** for tests

## Repository layout

| Path | Contents |
| --- | --- |
| `MerDiff.slnx` | Solution file |
| `src/MerDiff.Core/` | Diff engine: graph model, flowchart parser, matcher, classifier (Mermaid emitter planned) |
| `src/MerDiff.Sources/` | File loading, Markdown block extraction, block pairing, local Git access, and read-only GitHub and Azure DevOps connectors |
| `src/MerDiff.Web/` | Blazor web app: UI and rendering interop |
| `test/MerDiff.Core.Tests/` | Engine tests: parser, diff engine, fixtures, performance |
| `test/MerDiff.Sources.Tests/` | File loading and Markdown extraction tests |
| `test/MerDiff.Tests/` | Web app tests |
| `test/fixtures/<type>/<case>/` | Diagram pairs: `old.mmd`, `new.mmd` and `expected.json` |
| `doc/` | Charter, design decisions, architecture overview, user and contributor guides |

## Documentation

- [Project charter](doc/charter.md)
- [v1 design decisions](doc/design-decisions.md)
- [Releasing](doc/releasing.md): CI, the release workflow, and the one-time nuget.org setup

## License

MIT.
