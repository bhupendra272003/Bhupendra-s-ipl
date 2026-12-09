# M89 — Fix Unity PlayMode test discovery

## Finding from M87
The Unity runner started and completed, but its NUnit XML reported `testcasecount="0"`, `total="0"`, and no test suites containing cases. The workflow correctly failed the zero-discovery gate. The source tests and their assembly definition were located under repository-root `Tests/PlayMode`, outside Unity's imported `Assets` tree.

## Change
- Copies the complete PlayMode test source set and its assembly definition into `Assets/Tests/PlayMode`, where Unity imports test assemblies.
- Leaves the original root-level files intact to avoid deleting or rewriting existing project history.
- Adds a dedicated workflow that parses NUnit XML structurally, rejects zero discovery, and rejects failed cases.
- Uploads diagnostics even when the validation fails.

## Scope
No gameplay implementation, scene, Android workflow, or `main` branch is changed. A successful CI run is still required before claiming these regressions execute or pass.
