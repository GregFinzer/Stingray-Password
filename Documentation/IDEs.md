# Run and test from an IDE

Complete [environment setup](Environment.md) first. Open the repository
root or `Stingray.Password.slnx` so the IDE sees all four projects. The
executable is **Stingray.Password.Desktop**. The xUnit project is
**Stingray.Password.Tests**.

## Visual Studio Code

1. Install Microsoft's **C# Dev Kit** extension. Open the repository folder
   and select `Stingray.Password.slnx` if prompted. Let package restore finish.
2. **Run** — In Solution Explorer, right-click the Desktop project and
   choose **Debug → Start New Instance**. Alternatively, open
   `Stingray.Password.Desktop/Program.cs` and press F5. Select C# and the
   Desktop project if asked to choose a debugger or target.
3. **Test** — Open **Testing** using the beaker icon. Select **Refresh Tests**
   if the list is empty, then **Run Tests** at the solution or project level.
   Use the gutter icon beside a test to run or debug that case.

See [C# Dev Kit testing](https://code.visualstudio.com/docs/csharp/testing).

## JetBrains Rider

1. Open `Stingray.Password.slnx`, let Rider restore packages and build the
   solution. If no SDK is found, check **Settings → Build, Execution,
   Deployment → Toolset and Build**.
2. **Run** — Choose the Desktop configuration in the toolbar and click
   **Run** or **Debug**. If missing, open **Run → Edit Configurations**,
   add a **.NET Project** configuration, and choose the Desktop project.
3. **Test** — Open **View → Tool Windows → Unit Tests**. On **Explorer**,
   choose **Run All Tests** or select a class and run the selection. Open
   a failed test in the session tab for its assertion and stack trace.

See [Rider's Unit Tests window](https://www.jetbrains.com/help/rider/Reference_Windows_Unit_Tests.html).

## Visual Studio on Windows

1. Use Visual Studio 2026 with the **.NET desktop development** workload
   and the .NET 10 SDK. Open `Stingray.Password.slnx` and select
   **Build → Build Solution**.
2. **Run** — Right-click the Desktop project in Solution Explorer and
   select **Set as Startup Project**. Press F5 to debug or Ctrl+F5 to
   run without debugging.
3. **Test** — Open **Test → Test Explorer** and select **Run All Tests**.
   Right-click a single test and select **Debug** to stop at breakpoints.
   The test project includes the Visual Studio xUnit adapter.

See [Test Explorer](https://learn.microsoft.com/en-us/visualstudio/test/run-unit-tests-with-test-explorer)
and the [.NET SDK compatibility table](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs).

## Troubleshooting and continuous integration

Run these from the repository root in any IDE terminal to isolate a
discovery issue or debug one layer.

```sh
dotnet test --list-tests
dotnet test --filter FullyQualifiedName~PreferencesTests
dotnet test --filter FullyQualifiedName~PasswordGeneratorTests
dotnet test --filter FullyQualifiedName~ValidationTests
```

The [Pull Request workflow](../.github/workflows/pull-request.yml) runs on
open, additional commits and reopen. The [Merge workflow](../.github/workflows/merge.yml)
checks the merged result after a pull request closes. A close without a
merge skips the job. Both invoke [the same Release build and test job](../.github/workflows/build-and-test.yml).
Use the [first checkout commands](Environment.md#first-checkout) to reproduce
its restore, build and test steps. Select a badge in the README to inspect
individual runs on GitHub.
