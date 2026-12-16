![COMET-WEB-Community-Edition](https://raw.githubusercontent.com/STARIONGROUP/COMET-WEB-Community-Edition/development/COMET-Community-Edition.png)

The CDP4-COMET-WEB Community Editition (CE) is the Starion Group open source Concurrent Design web based application compliant with ECSS-E-TM-10-25 Annex A and Annex C. The solution provides the following items:
  - COMET.Web.Common: A Common Library for any Blazor based application related to ECSS-E-TM-10-25. This can be used to develop various ECSS-E-TM-10-25 web applications and is distributed with the APACHE 2.0 license.
  - COMET.Web.Common.Test: A Common Library that includes DevExpress Blazor and Tasks test helpers and is distributed with the APACHE 2.0 license.
  - COMETwebapp: The CDP4-COMET web application which depends on `COMET.Web.Common` and is distributed with the AGPL version 3.0 license.

A demo version of the web application is available at https://comet-web.cdp4.org

![GitHub issues](https://img.shields.io/github/issues/STARIONGROUP/COMET-WEB-Community-Edition.svg)

[![Publish Docker Container](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/publish-docker-container.yml/badge.svg)](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/publish-docker-container.yml)
[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Code Smells](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=code_smells)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=coverage)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Lines of Code](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=ncloc)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Maintainability Rating](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=sqale_rating)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Reliability Rating](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=reliability_rating)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Security Rating](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=security_rating)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Technical Debt](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=sqale_index)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)
[![Vulnerabilities](https://sonarcloud.io/api/project_badges/measure?project=STARIONGROUP_COMET-WEB-Community-Edition&metric=vulnerabilities)](https://sonarcloud.io/summary/new_code?id=STARIONGROUP_COMET-WEB-Community-Edition)

## Build Status

GitHub actions are used to build and test the software

Branch | Build Status
------- | :------------
Master | ![Build Status](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/CodeQuality.yml/badge.svg?branch=master)
Development | ![Build Status](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/CodeQuality.yml/badge.svg?branch=development)

> The CDP4-COMET-WEB SPA is automaticaly deployed to https://comet-web.cdp4.org using a [Github action](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/publish-docker-container.yml)

## Concurrent Design

The Concurrent Design method is an approach to design activities in which all design disciplines and stakeholders are brought together to create an integrated design in a collaborative way of working.

The Concurrent Design method brings many advantages to the early design phase by providing a structure for this otherwise chaotic phase. Many design concepts have been implemented in the Concurrent Design method to help a team of stakeholders perform their task. The design work is done in collocated sessions with all stakeholders involved and present, creating an integrated design and enabling good communication and exchange of information between team members.

## Package Installation

The packages are available on Nuget at:

  - [CDP4.WEB.Common](https://www.nuget.org/packages/CDP4.WEB.Common): ![NuGet Version](https://img.shields.io/nuget/v/CDP4.WEB.Common)
  - [CDP4.WEB.Common.Test](https://www.nuget.org/packages/CDP4.WEB.Common.Test): ![NuGet Version](https://img.shields.io/nuget/v/CDP4.WEB.Common.Test)

## Releasing

Both release paths run on GitHub Actions; nothing needs to be built or pushed from a developer machine.

### NuGet packages

1. In a pull request, set `<Version>` and `<PackageReleaseNotes>` in `COMET.Web.Common/COMET.Web.Common.csproj` and `COMET.Web.Common.Test/COMET.Web.Common.Test.csproj`; both packages are released with the same version. Merge it into `development`.
2. Run the [Nuget-Release](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/nuget-release.yml) workflow (**Actions → Nuget-Release → Run workflow**) with that version. It checks the version against both csproj files, builds and tests the solution, packs both packages (each `.nupkg` contains an SPDX SBOM, written by `dotnet pack`), generates a CycloneDX SBOM for each and attests it, and pushes the packages to nuget.org using [trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing), then tags the commit `common-x.y.z` and creates a draft GitHub release with the release notes, packages and SBOMs.
3. Review the draft release and publish it. Releases are immutable: check the attached files first, because nothing can be added, changed or removed after publishing.

### Web application

1. In a pull request, set `<Version>` in `COMETwebapp/COMETwebapp.csproj` and merge it into `development`.
2. Tag that commit `web-x.y.z` and push the tag. The [Publish Docker Container](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/publish-docker-container.yml) workflow builds the image and scans it for vulnerabilities; it stops when the image has a high or critical vulnerability with a fix available. Otherwise it pushes the image, with an SBOM and provenance attestation, to [Docker Hub](https://hub.docker.com/r/stariongroup/comet-web-community-edition) and the [GitHub Container Registry](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/pkgs/container/comet-web-community-edition) (`ghcr.io/stariongroup/comet-web-community-edition`) as `web-x.y.z` and `latest`, redeploys https://comet-web.cdp4.org, and creates a draft `web-x.y.z` GitHub release with notes generated from the pull requests merged since the previous `web-x.y.z` tag, and the scan report and the image's SBOM (SPDX) attached.

   ```
   $ git tag -a web-x.y.z -m "Release web-x.y.z"
   $ git push origin web-x.y.z
   ```
3. Review the draft release, edit the notes and publish it. Releases are immutable: check the attached files first, because nothing can be added, changed or removed after publishing.

Do not create the GitHub release yourself, and do not create the tag with `gh release create` or in the GitHub release form: the workflow then stops before publishing anything. If that release is still a draft, delete it (keep the tag) and re-run the workflow. A published release cannot be recovered, because releases are immutable and its tag name cannot be reused: release the next patch version instead.

## Web Application Build and Deploy using Podman - Manual

The CDP4-COMET-WEB SPA is built as an OCI container image, ready to be deployed or pushed to Docker Hub. The examples below use [Podman](https://podman.io); the Docker CLI accepts the same commands (replace `podman` with `docker`). The Dockerfile is located in the COMETwebapp project folder.

> The commands need to be executed from the commandline in the **solution** folder. The Dockerfile is a multi-stage file: in the first stage the application is built using the private DevExpress NuGet feed and the STARIONGROUP GitHub Packages feed. To access these feeds, export the DevExpress API key and a GitHub token with `read:packages` scope to environment variables; they are passed to the build as secrets and do not end up in the image.

```
$ ./solutionfolder# export DEVEXPRESS_NUGET_KEY=<YOUR-API-KEY>
$ ./solutionfolder# export PACKAGE_TOKEN=<YOUR-GITHUB-TOKEN>
$ ./solutionfolder# podman build --secret id=DEVEXPRESS_NUGET_KEY,env=DEVEXPRESS_NUGET_KEY --secret id=PACKAGE_TOKEN,env=PACKAGE_TOKEN -f COMETwebapp/Dockerfile -t docker.io/stariongroup/comet-web-community-edition:latest -t docker.io/stariongroup/comet-web-community-edition:<specific-version> .
$ ./solutionfolder# podman run -p 8080:8080 --name comet-web docker.io/stariongroup/comet-web-community-edition:latest
```

> Podman stores an image tagged without a registry under `localhost/`, so tag it with the full `docker.io/` name in order to push it to Docker Hub.

Push to docker hub

```
$ ./solutionfolder# podman login docker.io
$ ./solutionfolder# podman push docker.io/stariongroup/comet-web-community-edition:latest
$ ./solutionfolder# podman push docker.io/stariongroup/comet-web-community-edition:<specific-version>
```

> The CDP4-COMET-WEB SPA is automaticaly deployed to https://comet-web.cdp4.org using a [Github action](https://github.com/STARIONGROUP/COMET-WEB-Community-Edition/actions/workflows/publish-docker-container.yml)

## COMET-SDK

The CDP4-COMET-WEB Community Edition make use of the [COMET-SDK](https://github.com/STARIONGROUP/COMET-SDK-Community-Edition).

## Keyboard navigation

The application shell (the side bar, the open-tabs strip and the page landmarks) can be operated from the keyboard. See [docs/keyboard-shortcuts.md](docs/keyboard-shortcuts.md) for the full list of shortcuts.

# License

The CDP4-COMET-WEB Community Edition is provided to the community under the GNU Affero General Public License. The COMET Community Edition relies on open source and proprietary licensed components. Some of these components have a license that is not compatible with the GPL or AGPL. For these components Additional permission under GNU GPL version 3 section 7 are granted. See the license files for the details. The license can be found [here](LICENSE).

The COMET.WEB.Common and COMET.WEB.Common.Test libraries (nuget packages) are provided to the community under the APACHE 2.0 License.

The [Starion Group](https://www.stariongroup.eu) also provides the [CDP4-COMET Web Services Enterprise Edition](https://github.com/STARIONGROUP/CDP4-WebServices-Community-Edition/wiki/CDP4-Web-Services-Enterprise-Edition) which comes with commercial support and more features. [Contact](https://www.stariongroup.eu/contact) us for more details.

# Contributions

Contributions to the code-base are welcome. However, before we can accept your contributions we ask any contributor to sign the Contributor License Agreement (CLA) and send this digitaly signed to s.gerene@stariongroup.eu. You can find the CLA's in the CLA folder.