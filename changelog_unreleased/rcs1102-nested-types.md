### Fixed

- Fix analyzer RCS1102 to not report a class that contains only nested types if any of them is a non-static class or a struct
  - Such a class can be used as a type argument, which is not allowed for a static class.
