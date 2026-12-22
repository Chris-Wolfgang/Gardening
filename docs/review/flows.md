# Review flow map — Gardening

The thorough code review (`claude-sessions/standards/code-review.md`) uses this map. A **file pass** reads every file. A **flow pass** traces each flow below end to end, through every file it crosses, and checks the invariants listed against it. When a reviewer finds a flow that is missing, they add it here in the ledger PR.

Gardening holds two .NET projects and a documentation site. `Wolfgang.Gardening.Calculator` is the raised-bed calculation library (bed geometry, cut list, stock packing, fasteners, soil). `Wolfgang.Gardening.Calculator.Web` is a Blazor WebAssembly front end that keeps a bed list in browser local storage and prices it from a placeholder catalog (`MaterialCatalog.Placeholder`). The MkDocs Material site is built from `docs/` and `mkdocs.yml` and published to GitHub Pages; `data/` holds the plant data the docs draw on. Neither project is packed or released, and no workflow deploys the web app. The map describes `main` as it is now.

Skipped from the file pass: `src/Wolfgang.Gardening.Calculator.Web/wwwroot/icon-192.png` (binary image). The uv-compiled lock files `.github/requirements/semgrep.txt`, `zizmor.txt` and `mkdocs.txt` are generated; read them only for pins, not line by line.

## Areas

A file belongs to the first area whose pattern it matches.

| # | Area | Paths | Files | Lines (approx.) |
|---|---|---|---|---|
| 1 | app-docs | `src/`, `data/`, `docs/`, `overrides/`, `mkdocs.yml`, `examples/`, `benchmarks/`, `changelog/`, root `*.md`, `LICENSE` | 114 | 5.0k |
| 2 | tests | `tests/` (Calculator and Calculator.Web unit tests, `stryker-config.json`) | 24 | 3.2k |
| 3 | ci-build | `.github/`, `scripts/`, `.githooks/`, `.config/`, and the root build and config files (`Directory.Build.props`, `.editorconfig`, `.globalconfig`, `BannedSymbols.txt`, `global.json`, `*.slnx`, `coverlet.runsettings`, `.gitleaks*`, `.gitattributes`, `.gitignore`) | 56 | 10.9k (the uv-compiled lock files in `.github/requirements/` are part of it) |

## Invariants

| Id | Name | Meaning |
|---|---|---|
| I1 | units | Every length is converted to inches exactly once (`Length.ToInches`) before geometry, and volumes to cubic feet once (`Length.ToCubicFeet`). Feet and inches input give the same bed. Display converts back only for output (`Display`), and rounding happens only there. |
| I2 | geometry | `StackedBoardBed` dimensions, wall height (`Courses` × board width), inside size (less board thickness) and `CutList()` agree with each other: the cut list covers every wall course and corner post for the chosen `CornerBracing`, with the right `PiecePurpose`, and nothing is counted twice. Negative or zero sizes are rejected (`Guard`), and negative zero behaves as zero. |
| I3 | packing | `StockPacker.Pack` places every cut piece on exactly one board of the same `LumberKind`, never exceeds a board's length after saw kerf, accounts leftovers correctly, and terminates within its search bounds (falls back to the heuristic, never hangs). The purchase list (`PackingResult`) matches the packed boards; a cheaper valid option is never passed over for a dearer one. |
| I4 | quantities | Bed quantity multiplies cut pieces, screws and soil exactly once. `BedEstimate.CombineCutLists` merges equal pieces across beds without losing or duplicating any; offcuts are shared between beds only through the packer. Screw boxes and soil bags round up (`ScrewProduct.BoxesFor`, `SoilProduct`), and totals equal the sum of their lines. |
| I5 | soil | `SoilCalculator.VolumeCubicFeet` uses the inside size and the fill depth (wall height less headroom) plus the settling allowance; `Split` divides a volume across the mix by parts and the parts sum to the whole. Prebagged and three-part mixes give the same total volume. |
| I6 | input-bounds | `BedEstimator.FindInvalidInput` / `FindInvalidSize` reject every out-of-range input (quantity, size checked before conversion so huge values cannot overflow, courses, fill depth, settling) with a message, and the library is never called with input it would throw on. A piece longer than any stock board yields a message, not an exception. |
| I7 | persistence | `SavedBeds.Serialize` / `Deserialize` round-trip every field the form edits (`SavedBed`, `SavedList`, source-generated `SavedBedsJson`). Stored state from another version, unparseable JSON, unknown enum values, unknown boards or out-of-range values load as nothing rather than crash the page. A local-storage failure (`JSException`) disables saving and tells the user, and never overwrites a saved list with an empty one. |
| I8 | estimate-freshness | The estimate shown always matches the current bed list: `Home.CurrentEstimate` recomputes whenever the serialized list changes and reuses it only when it has not. Selecting, adding and removing beds keep `Selected` in range. |
| I9 | culture | Money, lengths and percentages parse and format the same whatever the browser culture (`Display`, `string.Create(CultureInfo.InvariantCulture, ...)` where invariant output is meant). |
| I10 | docs-site | The MkDocs build is strict: every nav entry and internal link resolves, `data/` references in the docs match the data files, and the site deploys only from `main`. |
| I11 | fail-closed | A CI gate that cannot evaluate fails instead of passing. Coverage and mutation floors read real results. |

## Flows

| Id | Flow | Path | Invariants |
|---|---|---|---|
| F1 | Estimate a bed list (UI) | `Program` (Blazor host, `App.razor`, `MainLayout.razor`) → `Pages/Home.razor` (form fields bound to `BedForm`, `AddBed` via `BedForm.Copy`, `Remove`, `Summary`, `HeightLabel`) → `CurrentEstimate` → `BedEstimator.Estimate(IReadOnlyList<BedOrder>, MaterialCatalog.Placeholder)` → `EstimateOutcome` (`Succeeded` / `Failed`) → `Pages/EstimateView.razor` (beds, `CutPatterns`, lumber, screws, soil, `TotalCost`) via `Display` | I8 I6 I4 I9 I1 |
| F2 | Bed calculation | `BedEstimator.Estimate` → `FindInvalidInput` / `FindInvalidSize` / `MaxSide` → `Line` (`Length.ToInches`, `new StackedBoardBed(board, treatment, length, width, courses, corner post)`, `SoilCalculator.VolumeCubicFeet` with `SoilOptions`, `FastenerRule.ScrewsPerBoardEnd`) → `BedLine` → `BedEstimate.CombineCutLists` (`StackedBoardBed.CutList`, `Merge`) → `FindPieceLongerThanStock` → `BedEstimate` (`Screws`, `ScrewBoxes`, `ScrewCost`, soil grouped by product, `SoilCost`, `TotalCost`) | I1 I2 I4 I5 I6 |
| F3 | Stock packing | `new StockPacker(kerf).Pack(cutPieces, stockOptions)` → `Validate` → per `LumberKind` `PackKind` → `Search` (`AddPatterns`, `Solve` with memo, `Subtract`) or `SearchInRuns` / `Heuristic` (`FirstFitDecreasing`) → `Cheapest` / `Leftover` / `Used` → `PackedBoard` → `PackingResult` (purchases, `TotalCost`) → `BedEstimate.CutPatterns` (`ToCutPattern`, `CutsKey`) → `CutPattern` | I3 I4 |
| F4 | Soil | `SoilCalculator.VolumeCubicFeet(StackedBoardBed, SoilOptions)` → `Length.ToCubicFeet`; `SoilCalculator.Split(cubicFeet, SoilIngredient[])` → `SoilRequirement` (`Cost` from `SoilProduct` yield and price); `SoilMode.Prebagged` uses `MaterialCatalog.PrebaggedSoil`, otherwise `MaterialCatalog.MixIngredients` | I5 I4 I1 |
| F5 | Save and restore the bed list | `Home.OnAfterRenderAsync(firstRender)` → `localStorage.getItem(SavedBeds.StorageKey)` → `SavedBeds.Deserialize` (`SavedBedsJson`, version check, `ToOrder` validation) → `Beds`; later renders → `SavedBeds.Serialize` → compare with `_saved` → `localStorage.setItem`; `JSException` → `_storageAvailable = false` | I7 I8 |
| F6 | Material catalog and fasteners | `MaterialCatalog.CreatePlaceholder` (stock lengths and prices per `BoardProfile` and `Treatment`, `ScrewProduct`, soil products) → `StockOption` / `LumberKind`; `FastenerRule(minimumPerBoardEnd, spacingInches)` → `ScrewsPerBoardEnd` / `ScrewsFor` → `ScrewProduct.BoxesFor` | I4 I3 |
| F7 | Documentation site | `docs/**` + `mkdocs.yml` + `overrides/partials/comments.html` + `data/` → `mkdocs.yaml` (build on PR, deploy to GitHub Pages on push to `main`, pinned `.github/requirements/mkdocs.txt`) | I10 I11 |
| F8 | CI gates | `pr.yaml` stages and `build-pr.ps1` (build, unit tests, coverage), `changelog/unreleased` fragment check (`scripts/changelog.ps1`), `stryker.yaml` (both test projects' `stryker-config.json`, score history to gh-pages), `sourcelink.yaml`, `sbom.yaml`, `template-deps.yaml`, security scans (CodeQL, semgrep, scorecard, gitleaks, license audit, `actions-audit.yaml`, `security-alerts.yml`), `protected-files.yaml` | I11 |
