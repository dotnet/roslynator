### Fixed

- Fix analyzer RCS1132 to not report `GetHashCode` when the type also overrides `Equals(object)`, because removing it would cause CS0659
