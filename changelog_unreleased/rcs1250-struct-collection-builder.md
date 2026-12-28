### Fixed

- Fix analyzer RCS1250 to not suggest replacing `new ImmutableArray<T>()` with `[]`, which changes an uninitialized array to an empty one
  - The same applies to any other struct with `CollectionBuilderAttribute`.
