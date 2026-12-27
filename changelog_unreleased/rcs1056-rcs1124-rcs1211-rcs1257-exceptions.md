### Fixed

- Fix exceptions thrown by RCS1056 (alias of a tuple, array or pointer), RCS1124 (anonymous type), RCS1211 (top-level statement, `else` is no longer reported there) and RCS1257 (zero value)
- Fix code fix for RCS1257 to not change the value of the expression (wrong field, missing parentheses)
