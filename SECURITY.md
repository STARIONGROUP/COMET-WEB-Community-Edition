# Security Policy

## Supported versions

Security fixes are made on the `development` branch and released as a new version; earlier versions are not patched.

| Product | Supported |
|---------|-----------|
| Web application container image (`stariongroup/comet-web-community-edition`) | the newest `web-x.y.z` release (also tagged `latest`) |
| [CDP4.WEB.Common](https://www.nuget.org/packages/CDP4.WEB.Common) and [CDP4.WEB.Common.Test](https://www.nuget.org/packages/CDP4.WEB.Common.Test) | the newest release |

The data model and the data access layer come from the [COMET SDK](https://github.com/STARIONGROUP/COMET-SDK-Community-Edition); report vulnerabilities in it to that repository.

## Reporting a vulnerability

Do not open a public issue for a vulnerability. Report it privately through GitHub: **Security → Report a vulnerability** on this repository, or [open a draft security advisory](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/security/advisories/new) directly.

Please include:

- the affected product and version (image tag or package version);
- a description of the vulnerability and its impact;
- the steps or a proof of concept to reproduce it.

We acknowledge the report in the advisory, keep you informed while we fix it, and credit you in the published advisory unless you ask us not to.

## What a release contains

Each release can be checked for known vulnerabilities:

- **Container image**: every image pushed to Docker Hub, and from the release after `web-10.1.0` also to the GitHub Container Registry (`ghcr.io/stariongroup/comet-web-community-edition`), has an SBOM and a provenance attestation attached (`docker buildx imagetools inspect stariongroup/comet-web-community-edition:web-x.y.z --format '{{ json .SBOM }}'`); both registries hold the same image. From `web-10.1.0`, the `web-x.y.z` GitHub release has the same SBOM as a file (`sbom-web-x.y.z.spdx.json`, SPDX), to download without Docker tools, and the vulnerability scan report of the image (`trivy-report-web-x.y.z.txt`). Released images are scanned again every week, and the results are listed under **Security → Code scanning**.
- **NuGet packages**: the `common-x.y.z` GitHub release has a CycloneDX SBOM (`<package>.<version>.cdx.json`) for each package, and a signed attestation binding the package to it. nuget.org adds its repository signature to a package, which changes the file, so verify the `.nupkg` attached to the GitHub release:

  ```
  gh attestation verify CDP4.WEB.Common.x.y.z.nupkg --repo STARIONGROUP/COMET-WEB-Community-Edition --predicate-type https://cyclonedx.org/bom
  ```

Releases published after `web-10.1.0` and `common-10.1.0` are immutable: once a release is published, its files cannot be added, changed or removed, its tag cannot be moved or deleted while the release exists, and the tag name cannot be reused after the release is deleted. GitHub signs an attestation for each published release, so a release and any file downloaded from it can be checked:

```
gh release verify web-x.y.z --repo STARIONGROUP/COMET-WEB-Community-Edition
gh release verify-asset web-x.y.z sbom-web-x.y.z.spdx.json --repo STARIONGROUP/COMET-WEB-Community-Edition
```

## Handling a vulnerability (maintainers)

**In a dependency** (a NuGet package, the .NET runtime or an Alpine package):

1. `dotnet restore` fails on a high or critical NuGet vulnerability (NuGetAudit, see `Directory.Build.props`); the container scan in `publish-docker-container.yml` fails on a fixable high or critical vulnerability in the image.
2. Update the package, or override a vulnerable transitive package in the "override transitive vulnerable dependency" ItemGroup of the project that brings it in. A vulnerable base image is updated by the pull request of `docker-base-image-update.yml`.
3. Release new versions of the affected products (see [Releasing](README.md#releasing)).

**In our own code**:

1. Work on the fix in the private security advisory (**Security → Advisories**), using its temporary private fork, so the fix is not visible before the release.
2. In the advisory, list the affected products and versions (`CDP4.WEB.Common` on nuget.org, the container image) and request a CVE.
3. Merge the fix and release new versions.
4. Publish the advisory. Once it is in the GitHub Advisory Database, nuget.org flags the affected `CDP4.WEB.Common` versions, and NuGetAudit warns everyone who restores them.
5. On nuget.org, deprecate the affected package versions with reason "critical bugs" and point to the fixed version.
