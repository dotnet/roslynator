### Fixed

- Fix analyzers RCS1014 and RCS1250 to not suggest replacing a collection expression with explicit creation when `roslynator_use_collection_expression = true`, unless the creation type style is `explicit`
