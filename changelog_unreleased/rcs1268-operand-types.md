### Fixed

- Fix analyzer RCS1268 to not report comparison when the result could change
  - Unsigned integers are reported only for `==`, nullable types are not reported for `==`.
  - Floating point types and types with user-defined operator `-` or user-defined conversion to a number are not reported.
