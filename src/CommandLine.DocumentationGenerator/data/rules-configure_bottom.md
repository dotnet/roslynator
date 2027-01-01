## How Rules Are Selected

The command runs analyzers on existing code to find out which rules the code complies with.
Rules are tried only in memory, no file is changed by the trial. Then the selected rules are added to `.editorconfig`, unless `--dry-run` is used.

### Which Rules Are Considered

* Rules that are disabled by default and whose severity is not configured.
* Rules that are enabled by default but do nothing because a required option is missing.

Rules that are already configured are not changed. If you do not want to use a rule, set its severity to `none` and the rule will not be offered again.

If a rule is configured only for some files, only diagnostics in the remaining files are counted.

### Rules Without an Option to Select

This applies to rules that do not require an option and to rules whose required option is already set.

The rule is enabled if it reports at most `--max-diagnostics` diagnostics in existing code. Default is 0, which means that the code has to fully comply with the rule.

* The limit is an absolute number. Analyzers report only places that do not comply with a rule, so it is not possible to compute a percentage.
* The limit applies to each rule separately, not to the total number of diagnostics.
* The limit cannot be used with `--mode all`, which enables rules regardless of the number of diagnostics.

### Rules With a Required Option

If a required option is not set, all its values are tried. The value is selected if at least 90 % of places comply with it and no other value has the same or better result. The remaining places will be reported by the rule.

The threshold of 90 % cannot be changed and `--max-diagnostics` does not apply to these places. If the option is already set for some files, its value is not changed there and diagnostics in these files are compared with `--max-diagnostics`.

With `--mode all`, the value with the lowest number of diagnostics is selected even if it does not reach the threshold.

### Why a Rule Is Not Enabled

Use `--verbosity detailed` to show rules that were not enabled, grouped by reason:

* Existing code does not comply with the rule, or the rule reports more diagnostics than allowed by `--max-diagnostics`.
* No value of a required option reaches the threshold of 90 %.
* There is no code that would show which value of a required option to use.
* Another rule requires the opposite. A rule is not enabled if the opposite rule is already enabled. If both rules can be enabled, the one with fewer diagnostics is used. If the number of diagnostics is the same, neither is enabled, unless `--mode all` is used.
* The rule requires specific line endings (`RCS0044`, `RCS0045`). Line endings can be changed by Git so the rule has to be chosen manually.
* New entries would change severity or an option that is already configured for some files.
* Severity or option of the rule is invalid or missing. Use command `rules audit` to find it.
* The analyzer failed.

### Limitations

* No diagnostics does not have to mean that the code follows the rule. The code may not contain the construct that the rule analyzes at all. Review the enabled rules before you commit the change.
* `.editorconfig` can also apply to projects that were not analyzed, for example projects from another solution. The enabled rules can report diagnostics there.

## Examples

### Example: Show which rules would be enabled

```shell
roslynator rules configure my.sln --dry-run
```

Add `--verbosity detailed` to also show why other rules would not be enabled:

```shell
roslynator rules configure my.sln --dry-run --verbosity detailed
```

### Example: Enable rules that existing code complies with

```shell
roslynator rules configure my.sln
```

### Example: Enable also rules that require a small number of changes

Each enabled rule can report up to 10 diagnostics in existing code:

```shell
roslynator rules configure my.sln --max-diagnostics 10
```

The number of places to change is displayed next to each rule. Use command `fix` to fix them.
