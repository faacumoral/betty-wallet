# AGENTS.md

Guidance for coding agents (and people) changing this repository. What the application does and why it is built this
way is in [README.md](README.md).

## Commands

```
dotnet run --project src/Betty.Wallet.ConsoleApp
bash scripts/check.sh                  # build, tests and coverage
git config core.hooksPath .githooks    # once per clone
```

Run `bash scripts/check.sh` before every commit. Do not skip the hook. Close any running instance of the application
first: it locks the build output.

## Layers

`Domain` has no dependencies, `Application` depends on `Domain`, `Infrastructure` on `Application`, and `ConsoleApp`
wires everything. `ServiceRegistration` is the only place that knows the concrete implementations.

## Rules

- Money is a `Money` value (integer cents). Never `float` or `double`.
- Expected failures return `Result<T>`. Exceptions are only for the unexpected.
- Every movement and the new balance are saved in one transaction, through `IWalletStore.Commit`.
- Every write checks the account version and signs the balance.
- Extend by adding a class behind an interface: a new console command implements `ICommand` and is registered.
- Game limits and the pay table are configuration (`appsettings.json`), not code.
- Warnings are errors. Line coverage stays at 80% or more.
- Code, comments and documentation are written in English.
- Update the README when behavior or a design decision changes.
