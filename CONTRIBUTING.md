# Contributing

Install the .NET 10 SDK. Nothing else is needed. Run the checks from the repository root.

```sh
dotnet test
```

The command builds with the compiler and the .NET analyzers, and a warning from either fails the build. It then runs the tests in `tests/Ecourier.Tests`. They check the formatting, send requests to a server on loopback, and install the NuGet package into a temporary project. All test HTTP traffic stays on loopback. Contributors can run these checks without credentials. When the formatting test fails, `dotnet format` fixes what it found.

The tests use MSTest, so your editor lists them and can run or debug one. Each `Test…` method tests one rule. From the command line, a filter runs the tests whose names match.

```sh
dotnet test --filter "Name~TestDefaultBaseUrl"
```

Models are read and written by hand, without reflection: a response type has a `Read` function and a request type a `Write` function, each naming the fields of its type. When you add a property, add it to that function. The compiler refuses a `Read` that leaves out a required property, and a test fails for a `Write` that leaves out a property a caller can set. The build runs the analyzers for trimming and native AOT, and fails on a warning from them.

The shared conformance fixtures are available to maintainers. Without them, the tests that need them are reported as skipped, with the reason, and the summary counts them. Before merging a change, a maintainer runs the same command with both paths supplied. A relative path is taken from the repository root.

```sh
CONFORMANCE_DIR=/path/to/contract CONFORMANCE_LOCK=/path/to/lock dotnet test
```

Each fixture is then a test of its own, named for the fixture, and no test is skipped. The fixture server uses an ephemeral port on 127.0.0.1. Before the first fixture runs, the tests use `git` to check the lock file against the checkout, and that the checkout has no changes.

The tests run on .NET 10. Set `TEST_DOTNET_MAJOR` to run them on a newer version that is installed, such as `TEST_DOTNET_MAJOR=11 dotnet test`. A test fails when they run on another version than the one asked for.

## Releasing

1. Run the checks with the fixtures on every supported runtime available to you. Check that the summary counts no skipped test.
2. Check that the lock file records both the full implementation commit and a published platform release. A release requires both. Put both values in the GitHub release notes and state that the footer of the eCourier portal shows the running platform release.
3. Once, before the first release: on nuget.org, under Trusted Publishing, add a policy for this repository with the workflow file `publish.yml` and no environment. Store the nuget.org user name that owns the policy, which is not an email address, as the `NUGET_USER` repository secret. No API key is stored. Enable private vulnerability reporting in the repository settings.
4. Publish a GitHub release with a new `v<version>` tag. The release workflow checks all supported runtimes, packs the package with the version from the tag, and publishes it to NuGet. The source project keeps its development version at `0.0.0`.
