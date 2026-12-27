# CLAUDE.md

## Tooling preference: IDE integration

I work on this project either in JetBrains Rider or in Visual Studio 2026. Use the integration with the IDE that is currently running, and prefer its tools over generic ones whenever they fit:

- **JetBrains Rider:** `mcp__rider__*` tools, described in the "JetBrains Rider" section.
- **Visual Studio 2026** with the Claude Code for Visual Studio extension: `mcp__vs-semantic__*`, `mcp__vs-debug__*` and `mcp__ide__getDiagnostics` tools, described in the "Visual Studio 2026" section.

The tools are deferred: load their schemas with ToolSearch (e.g. `select:mcp__rider__find_usages` or `select:mcp__vs-semantic__vs_find_references`) before calling them.

### Which IDE to use

- Usually only one IDE is running, so the tools of the other one are missing or cannot connect. This is expected: use the connected IDE and do not report the other one as a problem.
- If both are connected, use the one that has the solution (`Spamik.slnx`) loaded. If both have it loaded, use Rider.
- If neither is connected, or the connected IDE does not have the solution loaded, tell me instead of silently falling back to Grep or the shell.

### JetBrains Rider

Rider's C# analysis understands Razor, source generators and ReSharper inspections, so it is more accurate than text search.

- **Code navigation:** `find_usages`, `find_implementations`, `get_symbol_info`, `get_class_hierarchy`, `search_symbol`. Do not use Grep to find symbol usages or declarations.
- **Refactoring:** `rename_refactoring`, `extract_method`, `extract_interface`, `extract_base_class`, `move_type_to_namespace`, `safe_delete`. Do not rename or move symbols by hand-editing across files.
- **Diagnostics:** after editing C# or Razor files, run `get_file_problems` (or `post_edit_quality_check`) on the changed files and fix what it reports. Use `get_project_problems` for a wider check.
- **Build and tests:** `build_solution_start` / `build_solution_state` and `test_run_start` / `test_run_state` / `findTests`, instead of running `dotnet build` / `dotnet test` in the shell.

### Visual Studio 2026

The extension provides Roslyn code navigation (`vs-semantic`), and build, tests and the debugger (`vs-debug`). If these tools return `"available": false` or report that there is no active build configuration, Visual Studio has only the folder open or is still loading the solution.

- **Code navigation:** `vs_search_symbols`, `vs_find_references`, `vs_go_to_definition`, `vs_find_implementations`, `vs_type_hierarchy`, `vs_call_hierarchy`. Do not use Grep to find symbol usages or declarations in C# code. Pass the `symbolId` returned by `vs_search_symbols` to the other tools.
- **XAML:** the navigation tools cover only C# code. Search the `*.xaml` files with Grep to find names used there, for example in bindings.
- **Refactoring:** there are no refactoring tools. Before renaming, moving or deleting a symbol, find all its uses with `vs_find_references` and in the `*.xaml` files, update every one of them, and then build the solution.
- **Diagnostics:** after editing C# or XAML files, run `vs_build` and fix the errors it returns. Compiler and analyzer warnings are reported as errors, because `TreatWarningsAsErrors` is on. Ignore the "Missing translation" warnings for `DevExpressTexts`: they come from the ResXManager extension, and the neutral file is empty on purpose. `mcp__ide__getDiagnostics` reads the Error List, which may be out of date until the next build.
- **Build:** `vs_build`, instead of running `dotnet build` in the shell.
- **Tests:** `vs_list_tests` / `vs_run_test` / `vs_rerun_failed`. In version 1.22.0 of the extension the last two fail with an `ArgumentException` about `TestFilterOptions`. Only in that case run `dotnet test --project <test project> --no-build` in the shell after `vs_build`.
- **Debugging one test:** `vs_debug_test` finds an NUnit test only by its display name, not by the `fullyQualifiedName` that `vs_list_tests` returns. Pass the method name alone, and for a `[TestCase]` add the arguments, for example `Trusted_sender_overrides_all_rules("spam.example",True)`. The tool returns `"ok": true` even when no test was run, so always check the result in the "Tests" pane with `vs_read_output`. "No tests found to run" means that the name was wrong.
- **Projects and packages:** `vs_solution_model` returns the evaluated settings and package versions, including those from `Directory.Build.props` and `Directory.Packages.props`.
- **Library code:** `vs_decompile` shows the code of .NET and NuGet types, for example DevExpress controls.
- **Debugging:** `vs_debug_test`, `vs_set_breakpoint`, `vs_debug_state`, `vs_evaluate` and the other `vs-debug` tools, when run-time values are needed.

### Still fine to use generic tools for

- Plain-text search (comments, strings, config, Markdown): Grep.
- Reading and editing files: Read / Edit / Write.
- Git operations: Bash.

## Git commits

- Never add a `Co-Authored-By` line to commit messages. Use only the message I asked for.
- Commit messages write in English.

## English language in source code and documentation

- All source code comments write in English.
- Class names, properties, methods and other programming symbols should be in English.
- Neutral language for the application is English (it is defined in the `Directory.Build.props` file). Secondary language is Polish. All texts visible to application users (messages, user interface elements, etc.) should be contained in resource files (*.resx).
- Documentation in the README.md file and in other files intended for end users must be written in Polish.

## Text formatting

- Follow the rules specified in the `.editorconfig` file.
