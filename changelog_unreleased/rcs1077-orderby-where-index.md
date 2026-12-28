### Fixed

- Fix analyzer RCS1077 to not suggest swapping `OrderBy`/`OrderByDescending` with `Where` whose predicate uses the element's index, e.g. `items.OrderBy(x => x).Where((x, i) => i > 0)`
