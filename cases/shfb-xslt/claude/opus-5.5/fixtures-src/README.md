# Synthetic fixture sources

`gen.py` (with helpers in `refl.py`) writes each fixture's input file and `params.json` under `../fixtures/`. Each fixture targets the RULES.md rules listed in its `params.json`.

The expected outputs come from the original stylesheets, run by the throwaway oracle:

```
python3 fixtures-src/gen.py fixtures
cd migration && dotnet run --project tools/XsltOracle -- fixture ../fixtures/*
```

The oracle uses `XslCompiledTransform` on .NET 10 with the culture fixed to en-US. It has not been checked against .NET Framework 4.7.2: see RULES.md, tags [netfx].
