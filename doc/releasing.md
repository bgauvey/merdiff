# Releasing MerDiff

MerDiff ships as a .NET tool on nuget.org. Two GitHub Actions workflows handle builds and releases.

| Workflow | Runs on | What it does |
| --- | --- | --- |
| `.github/workflows/ci.yml` | Every push to `master`/`main`, every pull request | Builds and tests on Windows, macOS and Linux. Then packs the tool as `0.1.0-ci.<run>`, installs it, and smoke-tests it. The package is kept as the `merdiff-package` build artifact. |
| `.github/workflows/release.yml` | Every push to `master` (and on demand) | Checks whether the project's version is already on nuget.org. If it isn't, builds, tests, packs and smoke-tests the tool, publishes it to nuget.org, and tags the commit `v<version>` with a GitHub release. If it is, nothing else runs. |

The smoke test (`build/smoke-test.sh`) installs the packed tool the way a user would and runs it. It checks the launch key, the page, every stylesheet, script and icon the page links to, and opening a Git repository. You can run it locally:

```sh
dotnet pack src/MerDiff.Web -c Release -o artifacts -p:VersionSuffix=local.1
bash build/smoke-test.sh artifacts .
```

## One-time setup

The release workflow publishes with NuGet **trusted publishing**:

- In the publish job, `NuGet/login@v1` exchanges the run's GitHub OIDC token (the job has `id-token: write`) for a nuget.org API key that lasts one hour.
- `dotnet nuget push` uses that key.
- No long-lived API key or secret is stored in GitHub.

Two pieces of setup are needed. They must name the same environment.

1. **On GitHub:** an environment named `nuget`, under **Settings → Environments**. The publish job runs in it, so its protection rules apply before anything is pushed. Suggested rules:
   - Add yourself as a **required reviewer**, so each release waits for your approval.
   - Under **Deployment branches and tags**, allow only the `master` branch. Releases now come from `master`, not from tags, so a rule limited to `v*` tags would block them.

   No secrets are needed.

2. **On nuget.org:** a trusted publishing policy, created while signed in as `bgauvey`:

   | Field | Value |
   | --- | --- |
   | Package owner | `bgauvey` |
   | Repository owner | `bgauvey` |
   | Repository | `merdiff` |
   | Workflow file | `release.yml` (the file name only, not the path) |
   | Environment | `nuget` |
   | Packages | must include the package ID **`MerDiff`** |

   For the package pattern, use `MerDiff`, or `MerDiff*` to also cover future `MerDiff.*` packages. A pattern of `merdiff.*` does **not** match `MerDiff` itself, because it needs a dot after the name, and nuget.org would reject the push.

If the policy's Environment is empty or different, nuget.org won't issue the API key, and the **Get a short-lived NuGet API key** step fails.

## Cutting a release

A release happens when `master` gets a version that isn't on nuget.org yet:

1. On a branch, raise `<VersionPrefix>` in `src/MerDiff.Web/MerDiff.Web.csproj`, for example from `0.1.0` to `0.2.0`.
   - For a prerelease, also add `<VersionSuffix>beta.1</VersionSuffix>` to get `0.2.0-beta.1`. It's published as a NuGet prerelease and marked as a prerelease on GitHub. Remove the suffix again for the final release.
2. Merge to `master`, through a pull request so CI runs first.
3. The **Release** workflow notices the new version and publishes it. If the `nuget` environment has required reviewers, approve the **Publish to nuget.org** job.
4. The workflow tags the commit `v<version>` and creates the GitHub release. You don't create tags yourself.

Pushes to `master` that don't change the version stop after the version check, which takes a few seconds. Each run's summary says what it decided.

nuget.org can take a few minutes to index a new version. After that, anyone can install it with `dotnet tool install --global MerDiff`.

If a release fails part-way, re-run the failed jobs, or start the **Release** workflow by hand from the Actions tab. `--skip-duplicate` makes a second push of the same version a no-op, and an existing GitHub release is left as it is. nuget.org never lets you replace a published version: to fix a bad release, publish a new version and unlist the bad one on nuget.org.
