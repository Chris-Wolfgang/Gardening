type: internal

`MaterialCatalog` builds its placeholder catalog through an internal `CreatePlaceholder()` that tests can call afresh, and `BedEstimate` moves its grouping lambdas into helpers so three mutants no test can observe are annotated alone; no behaviour change.
