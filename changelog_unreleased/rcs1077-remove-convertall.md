### Changed

- Analyzer RCS1077 no longer suggests replacing `list.Select(...).ToList()` with `list.ConvertAll(...)`
  - The replacement brings no benefit on modern .NET.
  - Other suggestions of RCS1077 are not affected.
