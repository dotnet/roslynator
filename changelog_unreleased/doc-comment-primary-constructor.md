### Fixed

- Fix analyzers RCS1013, RCS1020, RCS1139, RCS1141, RCS1142, RCS1226, RCS1228, RCS1232, RCS1243, RCS1253 and RCS1263 to not report the same diagnostic twice in a documentation comment of a type with a primary constructor
  - This also fixes 'Fix All' for RCS1228 and RCS1263, which failed in that case
