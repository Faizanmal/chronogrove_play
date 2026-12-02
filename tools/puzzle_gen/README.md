# CHRONOGROVE — Procedural Puzzle Intelligence (`tools/puzzle_gen`)

Offline deterministic puzzle generation, OR-Tools CP-SAT structural pre-filtering, hybrid authoritative solver (backed by `tools/sim-gateway.ts`), Pareto multi-objective optimization, strategic diversity & difficulty intelligence, progressive hint generation, quality gates, and daily content scheduling.

## Quick Start (PowerShell)

```powershell
# Run CLI commands via isolated venv:
tools\puzzle_gen\.venv\Scripts\python.exe tools\puzzle_gen\cli.py generate --family drought --seed 42
tools\puzzle_gen\.venv\Scripts\python.exe tools\puzzle_gen\cli.py solve --puzzle shared-fixtures\puzzles\01-the-parched-terrace.json
tools\puzzle_gen\.venv\Scripts\python.exe tools\puzzle_gen\cli.py analyze --puzzle shared-fixtures\puzzles\01-the-parched-terrace.json
tools\puzzle_gen\.venv\Scripts\python.exe tools\puzzle_gen\cli.py build-catalogue --target 100
tools\puzzle_gen\.venv\Scripts\python.exe tools\puzzle_gen\cli.py build-calendar --days 30
tools\puzzle_gen\.venv\Scripts\python.exe tools\puzzle_gen\cli.py audit
```

## Testing

```powershell
tools\puzzle_gen\.venv\Scripts\pytest.exe tools\puzzle_gen\tests -v
```
