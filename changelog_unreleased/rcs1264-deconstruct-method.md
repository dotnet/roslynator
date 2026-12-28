### Fixed

- Fix code fix for RCS1264 to not fail when `var (a, b)` deconstructs a type other than a tuple, e.g. `foreach (var (key, value) in dictionary)`
