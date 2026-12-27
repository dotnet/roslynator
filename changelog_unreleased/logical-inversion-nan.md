### Fixed

- Fix inversion of floating point comparison, e.g. `x > 1` is inverted to `!(x > 1)` instead of `x <= 1` because the result is different when `x` is `NaN`
  - This applies to code fixes for RCS1073, RCS1104, RCS1208 and RCS1218 and to refactorings that invert a condition, e.g. RR0189.
