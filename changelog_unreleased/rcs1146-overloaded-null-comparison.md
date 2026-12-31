### Fixed

- Fix analyzer RCS1146 to not report null comparisons that call an overloaded operator (except the generated operators of a record class) or a user-defined conversion, or that have a `dynamic` operand
