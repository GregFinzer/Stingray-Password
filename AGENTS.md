# Working on Stingray Password

Read [ARCHITECTURE.md](ARCHITECTURE.md) and [TESTING.md](TESTING.md) before changing the affected layer.
For a reported defect, reproduce it with a failing regression test before implementing the fix whenever practical.
Use synthetic inputs and keep passwords, clipboard contents, settings values and user paths out of diagnostics.
Preserve the cryptographic random number generator and cross-platform Avalonia behavior.
Run the relevant tests and the Release suite. Report any platforms or packaging steps you could not check.
