### Fixed

- Fix analyzer RCS1250 to not suggest replacing a collection expression with explicit creation when `roslynator_use_collection_expression = true` and `roslynator_use_var_instead_of_implicit_object_creation = true`, unless the creation type style is `explicit`
