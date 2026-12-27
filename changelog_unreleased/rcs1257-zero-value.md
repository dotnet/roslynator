### Fixed

- Fix code fix for RCS1257 to not throw or change the value when the value cannot be composed from single flags, e.g. `(RegexOptions)0`
- Fix code fix for RCS1257 to add parentheses when combined flags are part of an expression with higher precedence, e.g. `(RegexOptions)3 & options`
