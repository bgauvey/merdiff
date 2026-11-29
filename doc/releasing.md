# Releasing MerDiff

MerDiff ships as a .NET tool on nuget.org. Two GitHub Actions workflows handle builds and releases.

| Workflow | Runs on | What it does |
| --- | --- | --- |
| `.github/workflows/ci.yml` | Every push to `master`/`main`, every pull request | Builds and tests on Windows, macOS and Linux. Then packs the tool as `0.1.0-ci.<run>`, installs it, and smoke-tests it. The package is kept as the `merdiff-package` build artifact. |
| `.github/workflows/release.yml` | Pushing a version tag such as `v0.1.0` or `v0.2.0-beta.1` | Builds, tests, packs with the tag's version and smoke-tests the tool. Then publishes it to nuget.org and creates a GitHub release with the package attached. |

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

There is no GitHub setup to do: no secrets and no environment. The only setup is the trusted publishing policy on nuget.org, signed in as `bgauvey`:

| Field | Value |
| --- | --- |
| Package owner | `bgauvey` |
| Repository owner | `bgauvey` |
| Repository | `merdiff` |
| Workflow file | `release.yml` (the file name only, not the path) |
| Environment | *(empty)* |
| Packages | must include the package ID **`MerDiff`** |

For the package pattern, use `MerDiff`, or `MerDiff*` to also cover future `MerDiff.*` packages. A pattern of `merdiff.*` does **not** match `MerDiff` itself, because it needs a dot after the name, and nuget.org would reject the push.

### Optional: approve each release

To have each publish wait for your approval:

1. On GitHub, create an environment under **Settings → Environments** (for example `nuget`) with yourself as a required reviewer.
2. Add `environment: nuget` to the `publish` job in `release.yml`.
3. Set the same name in the nuget.org policy's **Environment** field.

The workflow and the policy must agree. When the policy names an environment, only jobs in that environment can publish.

## Cutting a release

1. Make sure CI is green on the commit you want to release.
2. Optionally, raise `<VersionPrefix>` in `src/MerDiff.Web/MerDiff.Web.csproj` to the new version. Releases take their version from the tag; the prefix is only used for CI builds.
3. Tag and push:

   ```sh
   git tag v0.1.0
   git push origin v0.1.0
   ```

   A tag with a suffix, such as `v0.2.0-beta.1`, is published as a NuGet prerelease and marked as a prerelease on GitHub.

4. If you've set up an approval environment, approve the **Publish to nuget.org** job in the workflow run.

nuget.org can take a few minutes to index a new version. After that, anyone can install it with `dotnet tool install --global MerDiff`.

If a release fails after the push to nuget.org, re-run the failed jobs. `--skip-duplicate` makes a second push of the same version a no-op. nuget.org never lets you replace a published version: to fix a bad release, publish a new version and unlist the bad one on nuget.org.
